using BlazeUI.Core.Aria;
using BlazeUI.Core.Configuration;
using BlazeUI.Core.Dismiss;
using BlazeUI.Core.Focus;
using BlazeUI.Core.Overlays;
using BlazeUI.Core.Positioning;
using BlazeUI.Core.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

// Placed in the DI namespace so a single `using Microsoft.Extensions.DependencyInjection;`
// surfaces every BlazeUI registration extension - the cohesive-ecosystem convention.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registration entry point for <c>BlazeUI.Core</c> primitives.
/// </summary>
public static class BlazeUICoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers the BlazeUI core services (theming, options) into the container.
    /// This is the foundation every other BlazeUI package builds on.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional callback to customize <see cref="BlazeUIOptions"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddBlazeUICore(
        this IServiceCollection services,
        Action<BlazeUIOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new BlazeUIOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(options);
        services.TryAddScoped<IThemeService, ThemeService>();
        services.TryAddScoped<IOverlayService, OverlayService>();
        services.TryAddScoped<IFocusManager, FocusManager>();
        services.TryAddScoped<IAnchoredPositioner, AnchoredPositioner>();
        services.TryAddScoped<IOutsideClickDetector, OutsideClickDetector>();
        services.TryAddScoped<ITriggerAriaManager, TriggerAriaManager>();

        return services;
    }
}
