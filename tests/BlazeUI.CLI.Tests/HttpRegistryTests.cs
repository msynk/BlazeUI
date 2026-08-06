using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

[Collection(CliSerialGroup.Name)]
public sealed class HttpRegistryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-http-" + Guid.NewGuid().ToString("N"));
    private readonly string? _savedRegistryEnv = Environment.GetEnvironmentVariable("BLAZE_REGISTRY");
    private readonly TestServer _server = new();

    private const string RegistryJson =
        """
        {
          "version": "1.0.0",
          "items": [
            { "name": "widget", "title": "Widget", "description": "A remote component", "type": "component",
              "registryDependencies": [], "files": [
                { "source": "files/Widget.razor", "target": "Components/BlazeUI/Widget.razor" },
                { "source": "files/Widget.razor.css", "target": "Components/BlazeUI/Widget.razor.css" }
              ] }
          ]
        }
        """;

    public HttpRegistryTests()
    {
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", null);
        Directory.CreateDirectory(_root);
        _server.Files["registry.json"] = RegistryJson;
        _server.Files["files/Widget.razor"] = "<div>widget v1</div>";
        _server.Files["files/Widget.razor.css"] = ".widget { color: red; }";
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", _savedRegistryEnv);
        _server.Dispose();
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup of the temp directory.
        }
    }

    private string RegistryUrl => _server.BaseUrl + "registry.json";

    [Fact]
    public void Download_ParsesTheRemoteRegistry_AndFetchesFilesRelativeToIt()
    {
        var source = HttpRegistrySource.Download(new Uri(RegistryUrl));

        Assert.Equal("1.0.0", source.Registry.Version);
        Assert.Equal("<div>widget v1</div>", source.ReadFile("files/Widget.razor"));
        Assert.Null(source.ReadFile("files/DoesNotExist.razor"));
    }

    [Fact]
    public void Add_ThenUpgrade_RoundTripsAgainstAnHttpRegistry()
    {
        var project = Path.Combine(_root, "proj");
        Directory.CreateDirectory(project);
        var target = Path.Combine(project, "Components", "BlazeUI", "Widget.razor");

        // add: vendors both files (plus the imports file) from the server.
        var exitCode = CommandRouter.Run(["add", "widget", "--to", project, "--registry", RegistryUrl]);

        Assert.Equal(0, exitCode);
        Assert.Equal("<div>widget v1</div>", File.ReadAllText(target));
        Assert.Equal(".widget { color: red; }",
            File.ReadAllText(Path.Combine(project, "Components", "BlazeUI", "Widget.razor.css")));
        Assert.True(File.Exists(Path.Combine(project, "Components", "BlazeUI", "_Imports.razor")));

        // upstream moves on...
        _server.Files["files/Widget.razor"] = "<div>widget v2</div>";

        // ...and upgrade re-syncs the outdated file.
        exitCode = CommandRouter.Run(["upgrade", "--to", project, "--registry", RegistryUrl, "--apply"]);

        Assert.Equal(0, exitCode);
        Assert.Equal("<div>widget v2</div>", File.ReadAllText(target));
    }

    [Fact]
    public void Add_UnreachableRegistryUrl_FailsWithAnError()
    {
        // A routable-but-closed port: connection refused -> registry error, exit 1.
        var exitCode = CommandRouter.Run(
            ["add", "widget", "--to", _root, "--registry", "http://127.0.0.1:1/registry.json"]);

        Assert.Equal(1, exitCode);
    }

    // Runs a command capturing both stdout and stderr.
    private static (int ExitCode, string Out, string Error) Capture(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var outWriter = new StringWriter();
        using var errWriter = new StringWriter();
        Console.SetOut(outWriter);
        Console.SetError(errWriter);
        try
        {
            var exitCode = CommandRouter.Run(args);
            return (exitCode, outWriter.ToString(), errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    [Fact]
    public void Add_TokenizedRegistryUrl_PreservesQueryStringOnFileRequests()
    {
        // The registry requires ?token= on every file request; the query on the
        // registry URL must be reattached to each file fetch (finding #15).
        _server.RequiredToken = "s3cret";
        var project = Path.Combine(_root, "tok");
        Directory.CreateDirectory(project);
        var registryUrl = _server.BaseUrl + "registry.json?token=s3cret";

        var exitCode = CommandRouter.Run(["add", "widget", "--to", project, "--registry", registryUrl]);

        Assert.Equal(0, exitCode);
        Assert.Equal("<div>widget v1</div>",
            File.ReadAllText(Path.Combine(project, "Components", "BlazeUI", "Widget.razor")));
    }

    [Fact]
    public void Add_MissingFile_ReportsMissingSource_DistinctFromFetchFailure()
    {
        // A genuine 404 on a file is a missing source (not a transport failure).
        _server.Files.TryRemove("files/Widget.razor.css", out _); // now 404
        var project = Path.Combine(_root, "miss");
        Directory.CreateDirectory(project);

        var (exitCode, output, error) = Capture(
            "add", "widget", "--to", project, "--registry", RegistryUrl);

        Assert.Equal(1, exitCode);
        Assert.Contains("MissingSource", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Registry fetch error", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Add_ServerError_ReportsFetchFailure_NotMissingSource()
    {
        // A 5xx (like a timeout) is a fetch failure, reported distinctly from 404.
        _server.StatusOverrides["files/Widget.razor"] = 500;
        var project = Path.Combine(_root, "err");
        Directory.CreateDirectory(project);

        var (exitCode, _, error) = Capture(
            "add", "widget", "--to", project, "--registry", RegistryUrl);

        Assert.Equal(1, exitCode);
        Assert.Contains("Registry fetch error", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Add_OffBaseSource_IsRejected()
    {
        // A registry whose item points its source at an absolute off-host URL must
        // be refused - only files under the registry base URL may be fetched (#14).
        _server.Files["evil-registry.json"] =
            """
            {
              "version": "1.0.0",
              "items": [
                { "name": "evil", "title": "Evil", "description": "off-base", "type": "component",
                  "registryDependencies": [], "files": [
                    { "source": "http://169.254.169.254/latest/meta-data", "target": "Components/BlazeUI/Evil.razor" }
                  ] }
              ]
            }
            """;
        var project = Path.Combine(_root, "offbase");
        Directory.CreateDirectory(project);

        var (exitCode, _, error) = Capture(
            "add", "evil", "--to", project, "--registry", _server.BaseUrl + "evil-registry.json");

        Assert.Equal(1, exitCode);
        Assert.Contains("off-base", error, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(Path.Combine(project, "Components", "BlazeUI", "Evil.razor")));
    }

    /// <summary>A tiny in-process HTTP file server on an ephemeral loopback port.</summary>
    private sealed class TestServer : IDisposable
    {
        private readonly HttpListener _listener = new();

        public ConcurrentDictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

        // Paths that should answer with a specific status instead of their content.
        public ConcurrentDictionary<string, int> StatusOverrides { get; } = new(StringComparer.Ordinal);

        // When set, file requests (not registry.json) must carry ?token=<this>.
        public string? RequiredToken { get; set; }

        public string BaseUrl { get; }

        public TestServer()
        {
            BaseUrl = $"http://127.0.0.1:{FreePort()}/";
            _listener.Prefixes.Add(BaseUrl);
            _listener.Start();
            _ = Task.Run(ServeAsync);
        }

        public void Dispose()
        {
            try
            {
                _listener.Stop();
                _listener.Close();
            }
            catch (ObjectDisposedException)
            {
                // Already shut down.
            }
        }

        private static int FreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private async Task ServeAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (HttpListenerException)
                {
                    return; // listener stopped
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                var path = context.Request.Url!.AbsolutePath.TrimStart('/');

                if (StatusOverrides.TryGetValue(path, out var overrideStatus))
                {
                    context.Response.StatusCode = overrideStatus;
                    context.Response.Close();
                    continue;
                }

                // Registry file requests (everything but the index) must carry the
                // required token when one is configured - models a tokenized registry.
                if (RequiredToken is not null && path != "registry.json")
                {
                    var token = context.Request.QueryString["token"];
                    if (token != RequiredToken)
                    {
                        context.Response.StatusCode = 401;
                        context.Response.Close();
                        continue;
                    }
                }

                if (Files.TryGetValue(path, out var content))
                {
                    var bytes = Encoding.UTF8.GetBytes(content);
                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "text/plain; charset=utf-8";
                    await context.Response.OutputStream.WriteAsync(bytes);
                }
                else
                {
                    context.Response.StatusCode = 404;
                }

                context.Response.Close();
            }
        }
    }
}
