using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Themes</c>.
/// </summary>
public static class BlazeUIThemesServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>BlazeUI.Themes</c> services and its BlazeUI dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUIThemes(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore();

        // TODO: register Themes-specific services here as the package grows.
        return services;
    }
}
