using BlazeUI.Core.Configuration;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The single, friendly registration entry point for a BlazeUI application.
/// Wiring up the whole opinionated stack should never take more than one call.
/// </summary>
public static class BlazeUIServiceCollectionExtensions
{
    /// <summary>
    /// Registers the full BlazeUI component stack (Core, Themes, Icons, Motion and
    /// Components) with optional configuration. This is the recommended entry point.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional callback to customize <see cref="BlazeUIOptions"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUI(
        this IServiceCollection services,
        Action<BlazeUIOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddBlazeUICore(configure);
        services.AddBlazeUIComponents();

        return services;
    }
}
