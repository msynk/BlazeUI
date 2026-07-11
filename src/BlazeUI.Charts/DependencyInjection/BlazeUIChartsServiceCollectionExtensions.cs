using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Charts</c>.
/// </summary>
public static class BlazeUIChartsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Charts</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUICharts(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();
        services.AddBlazeUIMotion();

        // TODO: register Charts-specific services here as the package grows.
        return services;
    }
}
