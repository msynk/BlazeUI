using BlazeUI.Playground.Components;

var builder = WebApplication.CreateBuilder(args);

// Razor Components with interactive server rendering.
builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

// One call wires up the entire BlazeUI stack (Core, Themes, Icons, Motion, Components).
builder.Services.AddBlazeUI(options => options.DefaultTheme = BlazeUI.Core.Theming.ThemeMode.System);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
