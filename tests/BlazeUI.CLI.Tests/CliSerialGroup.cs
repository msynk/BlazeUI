using Xunit;

namespace BlazeUI.Cli.Tests;

/// <summary>
/// Groups CLI tests that touch process-global state - the
/// <c>BLAZE_REGISTRY</c> environment variable and <see cref="Console.Out"/> -
/// into a single non-parallel collection so they never interleave and the suite
/// stays deterministic under xunit's default parallel runner (findings #20/#21).
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class CliSerialGroup
{
    /// <summary>The collection name shared by every serialized CLI test class.</summary>
    public const string Name = "cli-serial";
}
