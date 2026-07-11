using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Motion</c>.
/// </summary>
public static class BlazeUIMotionServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Motion</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIMotion(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();

        // TODO: register Motion-specific services here as the package grows.
        return services;
    }
}
