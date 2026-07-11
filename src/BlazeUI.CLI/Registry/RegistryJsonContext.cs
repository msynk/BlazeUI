using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazeUI.Cli.Registry;

// Source-generated (reflection-free) JSON so the CLI stays trim- and AOT-clean.
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(ComponentRegistry))]
internal sealed partial class RegistryJsonContext : JsonSerializerContext;
