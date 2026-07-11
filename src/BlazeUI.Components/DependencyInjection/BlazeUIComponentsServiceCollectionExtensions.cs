using BlazeUI.Components;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Components</c>.
/// </summary>
public static class BlazeUIComponentsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Components</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIComponents(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();
        services.AddBlazeUIThemes();
        services.AddBlazeUIIcons();
        services.AddBlazeUIMotion();

        services.TryAddScoped<IToastService, ToastService>();

        return services;
    }
}
