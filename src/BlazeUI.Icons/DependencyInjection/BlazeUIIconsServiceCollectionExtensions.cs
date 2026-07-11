using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Icons</c>.
/// </summary>
public static class BlazeUIIconsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Icons</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIIcons(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();

        // TODO: register Icons-specific services here as the package grows.
        return services;
    }
}
