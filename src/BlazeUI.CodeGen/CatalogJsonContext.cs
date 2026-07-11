using System.Text.Json.Serialization;

namespace BlazeUI.CodeGen;

// Source-generated (reflection-free) JSON so the catalog serializes trim/AOT clean.
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ComponentCatalogDocument))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;
