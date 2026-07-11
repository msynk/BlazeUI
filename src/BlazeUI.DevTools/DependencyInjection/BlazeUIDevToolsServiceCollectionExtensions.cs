using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.DevTools</c>.
/// </summary>
public static class BlazeUIDevToolsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.DevTools</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIDevTools(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();

        // TODO: register DevTools-specific services here as the package grows.
        return services;
    }
}
