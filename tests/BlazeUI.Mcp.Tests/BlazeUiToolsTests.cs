using System.Text.Json;
using BlazeUI.Cli.Registry;
using BlazeUI.CodeGen;
using BlazeUI.Mcp;
using Xunit;

namespace BlazeUI.Mcp.Tests;

/// <summary>
/// Unit tests that drive the MCP tool-handler methods directly (no live MCP
/// transport needed). They run against the repository's real
/// <c>registry/registry.json</c> plus in-memory sources for the safety cases.
/// </summary>
public sealed class BlazeUiToolsTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static BlazeUiTools RepoTools()
    {
        var registryPath = RegistryLoader.Find(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("Could not locate registry/registry.json for the tests.");
        return new BlazeUiTools(new FileSystemRegistrySource(registryPath));
    }

    private static T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, JsonOptions)!;

    [Fact]
    public void ListComponents_ReturnsEveryCatalogComponent()
    {
        var json = RepoTools().ListComponents(null);
        var list = Deserialize<List<ComponentSummary>>(json);

        Assert.Equal(ComponentCatalog.Components.Count, list.Count);
        Assert.Contains(list, c => c.Name == "Button");
        Assert.All(list, c => Assert.False(string.IsNullOrWhiteSpace(c.Description)));
    }

    [Fact]
    public void ListComponents_FiltersByCategory()
    {
        var json = RepoTools().ListComponents("Forms");
        var list = Deserialize<List<ComponentSummary>>(json);

        Assert.NotEmpty(list);
        Assert.All(list, c => Assert.Equal("Forms", c.Category));
        Assert.Contains(list, c => c.Name == "Input");
    }

    [Fact]
    public void SearchComponents_FindsByKeyword()
    {
        var json = RepoTools().SearchComponents("date");
        var list = Deserialize<List<ComponentSummary>>(json);

        Assert.Contains(list, c => c.Name == "DatePicker");
        Assert.Contains(list, c => c.Name == "Calendar");
    }

    [Fact]
    public void SearchComponents_MatchesParameterText()
    {
        // "aria-pressed" only appears in Toggle's parameter/description text.
        var json = RepoTools().SearchComponents("aria-pressed");
        var list = Deserialize<List<ComponentSummary>>(json);

        Assert.Contains(list, c => c.Name == "Toggle");
    }

    [Fact]
    public void GetComponent_ReturnsButtonParametersAndFiles()
    {
        var json = RepoTools().GetComponent("button");
        var detail = Deserialize<ComponentDetail>(json);

        Assert.Equal("Button", detail.Name);
        Assert.Equal("Actions", detail.Category);
        Assert.Contains(detail.Parameters, p => p.Name == "Variant" && p.Type == "ButtonVariant");
        Assert.Contains(detail.Parameters, p => p.Name == "OnClick");
        Assert.Contains(detail.Files, f => f.Target == "Components/BlazeUI/Button.razor");
        Assert.Contains("spinner", detail.RegistryDependencies);
    }

    [Fact]
    public void GetComponent_UnknownName_ReturnsError()
    {
        var json = RepoTools().GetComponent("NotARealComponent");
        var error = Deserialize<ToolError>(json);
        Assert.False(string.IsNullOrWhiteSpace(error.Error));
    }

    [Fact]
    public void GetComponentSource_ReturnsNonEmptyButtonRazorSource()
    {
        var json = RepoTools().GetComponentSource("Button");
        var result = Deserialize<ComponentSourceResult>(json);

        var razor = Assert.Single(result.Files, f => f.Target.EndsWith("Button.razor", StringComparison.Ordinal));
        Assert.False(razor.Missing);
        Assert.False(string.IsNullOrWhiteSpace(razor.Content));
        Assert.Contains("button", razor.Content!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetExamples_ReturnsCatalogExample()
    {
        var json = BlazeUiTools.GetExamples("Dialog");
        var result = Deserialize<ExamplesResult>(json);

        Assert.Equal("Dialog", result.Name);
        Assert.NotEmpty(result.Examples);
        Assert.Contains(result.Examples, e => e.Contains("<Dialog", StringComparison.Ordinal));
    }

    [Fact]
    public void AddComponent_DryRun_ReturnsPlanAndWritesNothing()
    {
        var target = CreateTempDir();
        try
        {
            // dryRun defaults to true.
            var json = RepoTools().AddComponent("button", target, dryRun: true);
            var plan = Deserialize<InstallPlanResult>(json);

            Assert.False(plan.Rejected);
            Assert.True(plan.DryRun);
            Assert.True(plan.WouldWrite > 0);
            // button depends on spinner, ordered first.
            Assert.Equal("spinner", plan.InstallOrder[0]);
            Assert.Contains("button", plan.InstallOrder);
            Assert.Contains(plan.Files, f => f.Target == "Components/BlazeUI/Button.razor");

            // The critical safety assertion: nothing was written to disk.
            Assert.Empty(Directory.GetFileSystemEntries(target));
        }
        finally
        {
            Directory.Delete(target, recursive: true);
        }
    }

    [Fact]
    public void AddComponent_DefaultDryRunIsTrue()
    {
        var target = CreateTempDir();
        try
        {
            // Call without specifying dryRun - it must default to a safe dry run.
            var json = RepoTools().AddComponent("badge", target);
            var plan = Deserialize<InstallPlanResult>(json);

            Assert.True(plan.DryRun);
            Assert.Empty(Directory.GetFileSystemEntries(target));
        }
        finally
        {
            Directory.Delete(target, recursive: true);
        }
    }

    [Fact]
    public void AddComponent_PathTraversalTarget_IsRejectedAndWritesNothing()
    {
        var target = CreateTempDir();
        try
        {
            // A hostile registry item whose file target escapes the project.
            var malicious = new MaliciousRegistrySource();
            var tools = new BlazeUiTools(malicious);

            // Even with dryRun:false, SafePath must abort before anything is written.
            var json = tools.AddComponent("evil", target, dryRun: false);
            var plan = Deserialize<InstallPlanResult>(json);

            Assert.True(plan.Rejected);
            Assert.False(string.IsNullOrWhiteSpace(plan.Message));

            // Nothing inside the target, and nothing escaped to the parent.
            Assert.Empty(Directory.GetFileSystemEntries(target));
            var escaped = Path.Combine(Directory.GetParent(target)!.FullName, "evil.cs");
            Assert.False(File.Exists(escaped), "A path-traversal write escaped the target directory.");
        }
        finally
        {
            Directory.Delete(target, recursive: true);
        }
    }

    [Fact]
    public void GetThemeTokens_ReturnsTokensAndModes()
    {
        var json = RepoTools().GetThemeTokens();
        var result = Deserialize<ThemeTokensResult>(json);

        Assert.NotEmpty(result.Tokens);
        Assert.Contains(result.Tokens, t => t.Name == "--blaze-color-bg");
        Assert.Contains(result.Tokens, t => t.Name == "--blaze-focus-ring");
        Assert.All(result.Tokens, t => Assert.False(string.IsNullOrWhiteSpace(t.Purpose)));
        Assert.Contains(result.Modes, m => m.Contains("dark", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Modes, m => m.Contains("high-contrast", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ListBlocks_ReturnsBlockTypeItems()
    {
        var json = RepoTools().ListBlocks();
        var list = Deserialize<List<ComponentSummary>>(json);

        Assert.NotEmpty(list);
        Assert.All(list, c => Assert.Equal("block", c.Type));
        Assert.Contains(list, c => c.Name == "StatCard");
        Assert.Contains(list, c => c.Name == "PageHeader");
    }

    [Fact]
    public void GetAccessibilityNotes_ReturnsNotesForInteractiveComponent()
    {
        var json = BlazeUiTools.GetAccessibilityNotes("Dialog");
        var result = Deserialize<AccessibilityResult>(json);

        Assert.Equal("Dialog", result.Name);
        Assert.NotEmpty(result.Notes);
        Assert.Contains(result.Notes, n => n.Contains("focus", StringComparison.OrdinalIgnoreCase));
    }

    private static string CreateTempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), "blazeui-mcp-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>A registry source with a single item whose target escapes the project root.</summary>
    private sealed class MaliciousRegistrySource : IRegistrySource
    {
        public ComponentRegistry Registry { get; } = new()
        {
            Version = "0.0.0",
            Items =
            [
                new RegistryItem
                {
                    Name = "evil",
                    Title = "Evil",
                    Description = "Attempts to escape the target directory.",
                    Type = "component",
                    Files = [new RegistryFile { Source = "evil.cs", Target = "../evil.cs" }],
                },
            ],
        };

        public string Origin => "in-memory malicious registry";

        public string? ReadFile(string sourcePath) => "// pwned";
    }
}
