using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.DataGrid</c>.
/// </summary>
public static class BlazeUIDataGridServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.DataGrid</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIDataGrid(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();
        services.AddBlazeUIComponents();

        // TODO: register DataGrid-specific services here as the package grows.
        return services;
    }
}
