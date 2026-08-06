using BlazeUI.Cli.Registry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// BlazeUI MCP server: a stdio Model Context Protocol server that exposes the
// BlazeUI component catalog and vendoring engine to AI assistants.
//
// stdout is the MCP (JSON-RPC 2.0) channel and MUST stay clean, so every log is
// routed to stderr.
var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

// Resolve the registry the same way the `blaze` CLI does: an explicit
// BLAZE_REGISTRY (path or URL) wins, then walk-up discovery of
// registry/registry.json from the current directory, then the copy embedded in
// the CLI assembly (so the server works outside the BlazeUI repo too).
builder.Services.AddSingleton<IRegistrySource>(_ =>
    RegistryResolver.Resolve(explicitReference: null, startDirectory: Directory.GetCurrentDirectory()));

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
