using System.Text.Json.Serialization;

namespace BlazeUI.Mcp;

// Source-generated (reflection-free) JSON so tool results serialize trim/AOT
// clean and match the catalog's camelCase convention.
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(IReadOnlyList<ComponentSummary>))]
[JsonSerializable(typeof(ComponentDetail))]
[JsonSerializable(typeof(ComponentSourceResult))]
[JsonSerializable(typeof(ExamplesResult))]
[JsonSerializable(typeof(InstallPlanResult))]
[JsonSerializable(typeof(ThemeTokensResult))]
[JsonSerializable(typeof(AccessibilityResult))]
[JsonSerializable(typeof(ToolError))]
internal sealed partial class McpJsonContext : JsonSerializerContext;
