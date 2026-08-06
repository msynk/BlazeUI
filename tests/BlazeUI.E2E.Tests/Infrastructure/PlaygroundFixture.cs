using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace BlazeUI.E2E.Tests.Infrastructure;

/// <summary>
/// Boots the BlazeUI Playground app (<c>dotnet run</c>) as a child process on a
/// dynamically chosen local port and tears the whole process tree down after
/// the test run. Startup failures are captured in <see cref="StartupError"/>
/// instead of thrown, so tests can self-skip and a plain <c>dotnet test</c>
/// never breaks.
/// </summary>
public sealed class PlaygroundFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(90);

    private Process? _process;
    private readonly List<string> _output = [];
    private EventHandler? _processExitHandler;

    /// <summary>Root URL the Playground listens on, e.g. <c>http://127.0.0.1:53421</c>.</summary>
    public string BaseUrl { get; } = FormattableString.Invariant($"http://127.0.0.1:{GetFreePort()}");

    /// <summary>Why the Playground could not be started, or <see langword="null"/> when it is up.</summary>
    public string? StartupError { get; private set; }

    // An ephemeral port chosen by the OS: binding to port 0 and releasing the
    // listener avoids collisions with parallel test runs or a stale Playground
    // left over from an aborted run (which a fixed port could not).
    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    public async Task InitializeAsync()
    {
        try
        {
            var repoRoot = FindRepoRoot();
            var projectPath = Path.Combine(repoRoot, "playground", "BlazeUI.Playground");
            var configuration = AppContext.BaseDirectory.Contains(
                $"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                ? "Release"
                : "Debug";

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = repoRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add("run");
            startInfo.ArgumentList.Add("--project");
            startInfo.ArgumentList.Add(projectPath);
            startInfo.ArgumentList.Add("-c");
            startInfo.ArgumentList.Add(configuration);
            startInfo.ArgumentList.Add("--urls");
            startInfo.ArgumentList.Add(BaseUrl);
            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            startInfo.Environment["DOTNET_NOLOGO"] = "1";

            _process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Process.Start returned null for `dotnet run`.");

            // Best-effort orphan mitigation: if the test host exits without
            // running fixture disposal (crash, Ctrl+C), still try to take the
            // child process tree down with it.
            _processExitHandler = (_, _) => KillProcessTree();
            AppDomain.CurrentDomain.ProcessExit += _processExitHandler;

            _process.OutputDataReceived += (_, e) => Capture(e.Data);
            _process.ErrorDataReceived += (_, e) => Capture(e.Data);
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            await WaitUntilUpAsync();
        }
        catch (Exception ex)
        {
            StartupError = FormatStartupError(ex.Message);
            KillProcessTree();
        }
    }

    public Task DisposeAsync()
    {
        try
        {
            KillProcessTree();
        }
        finally
        {
            if (_processExitHandler is not null)
            {
                AppDomain.CurrentDomain.ProcessExit -= _processExitHandler;
                _processExitHandler = null;
            }
        }

        return Task.CompletedTask;
    }

    private void Capture(string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (_output)
        {
            if (_output.Count < 400)
            {
                _output.Add(line);
            }
        }
    }

    private async Task WaitUntilUpAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow + StartupTimeout;
        Exception? last = null;

        while (DateTime.UtcNow < deadline)
        {
            // Readiness ownership check: if our child died before ever serving
            // HTTP, fail immediately with its exit code (the captured output is
            // appended by FormatStartupError). With a dynamic port nothing else
            // can be listening on our URL, so a successful response is ours.
            if (_process is null || _process.HasExited)
            {
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"The Playground process exited early with code {_process?.ExitCode}."));
            }

            try
            {
                using var response = await client.GetAsync(new Uri(BaseUrl + "/"));
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException ex)
            {
                last = ex;
            }
            catch (TaskCanceledException ex)
            {
                last = ex;
            }

            await Task.Delay(500);
        }

        throw new TimeoutException(
            FormattableString.Invariant($"The Playground did not respond on {BaseUrl} within {StartupTimeout.TotalSeconds:0}s.")
            + (last is null ? string.Empty : $" Last error: {last.Message}"));
    }

    private string FormatStartupError(string message)
    {
        string tail;
        lock (_output)
        {
            tail = string.Join(Environment.NewLine, _output.TakeLast(15));
        }

        return string.Create(CultureInfo.InvariantCulture,
            $"Playground startup failed: {message}{(tail.Length == 0 ? string.Empty : Environment.NewLine + "--- app output ---" + Environment.NewLine + tail)}");
    }

    private void KillProcessTree()
    {
        try
        {
            if (_process is not null && !_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                _process.WaitForExit(10_000);
            }
        }
        catch (InvalidOperationException)
        {
            // Already exited between the check and the kill.
        }
        finally
        {
            _process?.Dispose();
            _process = null;
        }
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "BlazeUI.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate the repo root (BlazeUI.slnx) walking up from '{AppContext.BaseDirectory}'.");
    }
}
