using BlazeUI.CodeGen;
using Xunit;

namespace BlazeUI.CodeGen.Tests;

/// <summary>
/// Guards the committed, developer/LLM-facing documentation artifacts in the
/// playground's <c>wwwroot</c> against drifting from the <see cref="ComponentCatalog"/>.
///
/// The artifacts are generated, not hand-maintained. To regenerate them after a catalog
/// change, run the tests once with the environment variable <c>BLAZEUI_REGEN_DOCS=1</c>:
///
///   BLAZEUI_REGEN_DOCS=1 dotnet test tests/BlazeUI.CodeGen.Tests
///
/// which rewrites the files in place; a normal test run then asserts they match.
/// </summary>
public sealed class DocsArtifactsTests
{
    private static bool Regen =>
        Environment.GetEnvironmentVariable("BLAZEUI_REGEN_DOCS") == "1";

    private static string WwwRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "playground", "BlazeUI.Playground", "wwwroot");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate playground/BlazeUI.Playground/wwwroot from " + AppContext.BaseDirectory);
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n");

    private static void AssertMatchesCommitted(string relativePath, string expected)
    {
        var path = Path.Combine(WwwRoot(), relativePath);

        if (Regen)
        {
            File.WriteAllText(path, expected);
        }

        Assert.True(File.Exists(path),
            $"Missing generated artifact '{relativePath}'. Regenerate with BLAZEUI_REGEN_DOCS=1 dotnet test.");

        var actual = File.ReadAllText(path);
        Assert.True(Normalize(expected) == Normalize(actual),
            $"'{relativePath}' is out of date with the catalog. "
            + "Regenerate with BLAZEUI_REGEN_DOCS=1 dotnet test.");
    }

    [Fact]
    public void CommittedCatalogJson_MatchesToJson()
        => AssertMatchesCommitted("blazeui-catalog.json", ComponentCatalog.ToJson());

    [Fact]
    public void CommittedLlmsTxt_MatchesGenerator()
        => AssertMatchesCommitted("llms.txt", LlmsCatalog.BuildLlmsTxt());

    [Fact]
    public void CommittedLlmsFullTxt_MatchesGenerator()
        => AssertMatchesCommitted("llms-full.txt", LlmsCatalog.BuildLlmsFullTxt());

    [Fact]
    public void LlmsTxt_MentionsEveryCatalogComponent()
    {
        // The explicit anti-drift guarantee: every component owns its own catalog
        // line. LlmsCatalog emits `- **Name**: description` per component, so we
        // match that whole-token marker rather than a bare substring - otherwise a
        // prefix like "Tab" would satisfy "Tabs", "Card" would satisfy "StatCard",
        // etc., and a dropped line could pass unnoticed.
        var text = LlmsCatalog.BuildLlmsTxt();
        var missing = ComponentCatalog.Components
            .Where(c => !text.Contains($"- **{c.Name}**:", StringComparison.Ordinal))
            .Select(c => c.Name)
            .ToList();

        Assert.True(missing.Count == 0,
            $"Components absent from llms.txt: {string.Join(", ", missing)}");
    }

    [Fact]
    public void LlmsFullTxt_MentionsEveryCatalogComponent()
    {
        // llms-full.txt gives each component a line-anchored `### Name` heading;
        // match that whole heading (trailing newline included) so a prefix name
        // can't stand in for a longer one and a removed heading fails the test.
        var text = LlmsCatalog.BuildLlmsFullTxt();
        var missing = ComponentCatalog.Components
            .Where(c => !text.Contains($"### {c.Name}\n", StringComparison.Ordinal))
            .Select(c => c.Name)
            .ToList();

        Assert.True(missing.Count == 0,
            $"Components absent from llms-full.txt: {string.Join(", ", missing)}");
    }
}
