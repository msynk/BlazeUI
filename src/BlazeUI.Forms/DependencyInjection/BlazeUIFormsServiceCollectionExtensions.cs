using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Forms</c>.
/// </summary>
public static class BlazeUIFormsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Forms</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIForms(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();
        services.AddBlazeUIComponents();

        // TODO: register Forms-specific services here as the package grows.
        return services;
    }
}
