using BlazeUI.Cli;
using Xunit;

namespace BlazeUI.Cli.Tests;

[Collection(CliSerialGroup.Name)]
public sealed class CommandRouterTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-router-" + Guid.NewGuid().ToString("N"));
    private readonly string? _savedRegistryEnv;

    public CommandRouterTests()
    {
        // Isolate discovery from any ambient BLAZE_REGISTRY (finding #20).
        _savedRegistryEnv = Environment.GetEnvironmentVariable("BLAZE_REGISTRY");
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", null);
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", _savedRegistryEnv);
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup of the temp directory.
        }
    }

    private string WriteRegistry()
    {
        var path = Path.Combine(_root, "registry.json");
        File.WriteAllText(path,
            """
            {
              "version": "1.0.0",
              "items": [
                { "name": "zephyr-widget", "title": "Zephyr", "description": "A test-only component", "type": "component",
                  "registryDependencies": [], "files": [ { "source": "s/Zephyr.razor", "target": "t/Zephyr.razor" } ] }
              ]
            }
            """);
        return path;
    }

    private static (int ExitCode, string Output) Run(params string[] args)
    {
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);
        try
        {
            var exitCode = CommandRouter.Run(args);
            return (exitCode, writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public void ListComponents_UsesTheExplicitRegistryPath()
    {
        var registry = WriteRegistry();

        // The explicit --registry must win over upward discovery from the
        // current directory (which, under `dotnet test`, would find the repo
        // registry and list entirely different components).
        var (exitCode, output) = Run("list", "--components", "--registry", registry);

        Assert.Equal(0, exitCode);
        Assert.Contains("zephyr-widget", output, StringComparison.Ordinal);
    }

    [Fact]
    public void ListComponents_WithMissingRegistryPath_Fails()
    {
        var missing = Path.Combine(_root, "nope", "registry.json");

        // A bogus explicit path must fail instead of silently falling back to
        // whatever registry happens to be discoverable from the cwd.
        var (exitCode, _) = Run("list", "--components", "--registry", missing);

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public void List_WithoutComponents_ListsPackages_AndIgnoresRegistry()
    {
        var (exitCode, output) = Run("list");

        Assert.Equal(0, exitCode);
        Assert.Contains("Available BlazeUI packages:", output, StringComparison.Ordinal);
    }
}
