using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Blocks</c>.
/// </summary>
public static class BlazeUIBlocksServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Blocks</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIBlocks(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUIComponents();
        services.AddBlazeUIForms();
        services.AddBlazeUICharts();
        services.AddBlazeUIDataGrid();

        // TODO: register Blocks-specific services here as the package grows.
        return services;
    }
}
