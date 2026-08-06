namespace BlazeUI.E2E.Tests.Infrastructure;

/// <summary>
/// Single xunit collection for all E2E tests: one Playground app process and
/// one chromium instance are shared, and tests run sequentially against them.
/// </summary>
[CollectionDefinition(Name)]
public class E2ECollectionDefinition : ICollectionFixture<PlaygroundFixture>, ICollectionFixture<PlaywrightFixture>
{
    public const string Name = "BlazeUI E2E";
}
