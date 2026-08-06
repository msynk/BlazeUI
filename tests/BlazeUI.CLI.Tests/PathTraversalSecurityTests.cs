using BlazeUI.Cli;
using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

/// <summary>
/// Regression tests for the P0 path-traversal fixes (findings #11/#12/#13): a
/// hostile registry must never make <c>blaze</c> write to - or delete from - a
/// path outside the project, whether the malicious <c>target</c> is a parent
/// escape ("../../evil"), a rooted path ("/etc/passwd") or a drive-qualified
/// path ("C:/tmp/evil.txt"). Every guarded verb (add / upgrade / remove / new)
/// must abort with a non-zero exit and touch nothing outside the project.
/// </summary>
[Collection(CliSerialGroup.Name)]
public sealed class PathTraversalSecurityTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-sec-" + Guid.NewGuid().ToString("N"));
    private readonly string _registryDir;
    private readonly string _sourceDir;
    private readonly string _project;
    private readonly string? _savedRegistryEnv;

    public PathTraversalSecurityTests()
    {
        _savedRegistryEnv = Environment.GetEnvironmentVariable("BLAZE_REGISTRY");
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", null);

        _registryDir = Path.Combine(_root, "registry");
        _sourceDir = Path.Combine(_registryDir, "files");
        // A project nested two levels deep so "../../evil" still lands inside _root
        // (which the test cleans up), never in the shared temp directory.
        _project = Path.Combine(_root, "app", "src");
        Directory.CreateDirectory(_sourceDir);
        Directory.CreateDirectory(_project);
        File.WriteAllText(Path.Combine(_sourceDir, "W.razor"), "<div>payload</div>");
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", _savedRegistryEnv);
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    // The registry paths under test. "C:/tmp/evil.txt" is rejected on every OS.
    public static TheoryData<string> MaliciousTargets => new()
    {
        "../../evil.txt",
        "..\\..\\evil.txt",
        "/etc/passwd",
        "C:/tmp/evil.txt",
    };

    private string WriteRegistry(string maliciousTarget)
    {
        var path = Path.Combine(_registryDir, "registry.json");
        var escaped = maliciousTarget.Replace("\\", "\\\\", StringComparison.Ordinal);
        File.WriteAllText(path,
            $$"""
            {
              "version": "1.0.0",
              "items": [
                { "name": "widget", "title": "Widget", "description": "d", "type": "component",
                  "registryDependencies": [], "files": [
                    { "source": "files/W.razor", "target": "{{escaped}}" }
                  ] }
              ]
            }
            """);
        return path;
    }

    [Theory]
    [MemberData(nameof(MaliciousTargets))]
    public void Add_RejectsUnsafeTarget_AndWritesNothingOutsideProject(string maliciousTarget)
    {
        var registry = WriteRegistry(maliciousTarget);

        var exitCode = CommandRouter.Run(["add", "widget", "--to", _project, "--registry", registry, "--force"]);

        Assert.Equal(1, exitCode);
        // The parent-escape variants would have landed here had the guard failed.
        Assert.False(File.Exists(Path.Combine(_root, "app", "evil.txt")));
        Assert.False(File.Exists(Path.Combine(_root, "evil.txt")));
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "evil.txt")));
    }

    [Fact]
    public void Add_UnsafeTarget_DirectSanitizerThrows()
    {
        // The shared sanitizer is the single choke point every verb relies on.
        Assert.Throws<UnsafeRegistryPathException>(() => SafePath.ResolveWithin(_project, "../../evil.txt", "widget"));
        Assert.Throws<UnsafeRegistryPathException>(() => SafePath.ResolveWithin(_project, "/etc/passwd", "widget"));
        Assert.Throws<UnsafeRegistryPathException>(() => SafePath.ResolveWithin(_project, "C:/tmp/evil.txt", "widget"));
        Assert.Throws<UnsafeRegistryPathException>(() => SafePath.ResolveWithin(_project, "..\\..\\evil", "widget"));

        // A legitimate nested target resolves fine and stays inside the project.
        var ok = SafePath.ResolveWithin(_project, "Components/BlazeUI/Button.razor");
        Assert.StartsWith(Path.GetFullPath(_project), ok, StringComparison.Ordinal);
    }

    [Fact]
    public void Add_AbortsWholeInstall_NoPartialWrites_WhenAnyTargetIsUnsafe()
    {
        // Two files: one perfectly safe, one escaping. The whole install must abort
        // before writing even the safe file.
        var path = Path.Combine(_registryDir, "registry.json");
        File.WriteAllText(path,
            """
            {
              "version": "1.0.0",
              "items": [
                { "name": "widget", "title": "Widget", "description": "d", "type": "component",
                  "registryDependencies": [], "files": [
                    { "source": "files/W.razor", "target": "Components/BlazeUI/Safe.razor" },
                    { "source": "files/W.razor", "target": "../../evil.txt" }
                  ] }
              ]
            }
            """);

        var exitCode = CommandRouter.Run(["add", "widget", "--to", _project, "--registry", path, "--force"]);

        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(Path.Combine(_project, "Components", "BlazeUI", "Safe.razor")));
        Assert.False(File.Exists(Path.Combine(_root, "evil.txt")));
    }

    [Theory]
    [MemberData(nameof(MaliciousTargets))]
    public void Upgrade_RejectsUnsafeTarget_AndWritesNothingOutsideProject(string maliciousTarget)
    {
        // Make the item "installed" via a safe file that exists, then add an unsafe
        // target the upgrade would try to (re)write.
        var installed = Path.Combine(_project, "Components", "BlazeUI", "W.razor");
        Directory.CreateDirectory(Path.GetDirectoryName(installed)!);
        File.WriteAllText(installed, "<div>old</div>");

        var escaped = maliciousTarget.Replace("\\", "\\\\", StringComparison.Ordinal);
        var path = Path.Combine(_registryDir, "registry.json");
        File.WriteAllText(path,
            $$"""
            {
              "version": "1.0.0",
              "items": [
                { "name": "widget", "title": "Widget", "description": "d", "type": "component",
                  "registryDependencies": [], "files": [
                    { "source": "files/W.razor", "target": "Components/BlazeUI/W.razor" },
                    { "source": "files/W.razor", "target": "{{escaped}}" }
                  ] }
              ]
            }
            """);

        var exitCode = CommandRouter.Run(["upgrade", "--to", _project, "--registry", path, "--apply"]);

        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(Path.Combine(_root, "app", "evil.txt")));
        Assert.False(File.Exists(Path.Combine(_root, "evil.txt")));
    }

    [Fact]
    public void Remove_RejectsUnsafeTarget_AndDeletesNothingOutsideProject()
    {
        // A sentinel that lives outside the project but inside _root; a broken guard
        // would let "remove" delete it.
        var sentinel = Path.Combine(_root, "app", "evil.txt");
        File.WriteAllText(sentinel, "precious");

        var path = Path.Combine(_registryDir, "registry.json");
        File.WriteAllText(path,
            """
            {
              "version": "1.0.0",
              "items": [
                { "name": "widget", "title": "Widget", "description": "d", "type": "component",
                  "registryDependencies": [], "files": [
                    { "source": "files/W.razor", "target": "../evil.txt" }
                  ] }
              ]
            }
            """);

        var exitCode = CommandRouter.Run(["remove", "widget", "--to", _project, "--registry", path, "--force"]);

        Assert.Equal(1, exitCode);
        Assert.True(File.Exists(sentinel), "remove must not delete files outside the project directory");
    }

    [Fact]
    public void New_RejectsUnsafeTarget_InAVendoredStarterComponent()
    {
        // `blaze new` vendors a fixed set of starter components; a hostile registry
        // for one of them ("button") must not escape the new project directory.
        var path = Path.Combine(_registryDir, "registry.json");
        File.WriteAllText(path, StarterRegistryWithUnsafeButton());
        var appDir = Path.Combine(_root, "newapp");

        var exitCode = CommandRouter.Run(["new", "MyApp", "--to", appDir, "--registry", path, "--force"]);

        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(Path.Combine(_root, "evil.txt")));
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "evil.txt")));
    }

    private static string StarterRegistryWithUnsafeButton()
    {
        // button carries the malicious target; the rest are benign so dependency
        // resolution for the starter set still succeeds up to the abort.
        string Item(string name, string target) =>
            $$"""
            { "name": "{{name}}", "title": "{{name}}", "description": "d", "type": "component",
              "registryDependencies": [], "files": [ { "source": "files/W.razor", "target": "{{target}}" } ] }
            """;

        return "{ \"version\": \"1.0.0\", \"items\": ["
            + Item("button", "../../evil.txt") + ","
            + Item("card", "Components/BlazeUI/Card.razor") + ","
            + Item("badge", "Components/BlazeUI/Badge.razor") + ","
            + Item("input", "Components/BlazeUI/Input.razor") + ","
            + Item("theme", "wwwroot/tokens.css")
            + "] }";
    }
}
