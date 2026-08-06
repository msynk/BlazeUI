# BlazeUI MCP Server

A [Model Context Protocol](https://modelcontextprotocol.io) **stdio** server that lets
AI assistants (Claude Desktop / Claude Code, Cursor, GitHub Copilot, …) discover,
inspect and install [BlazeUI](../../README.md) components.

It is a thin layer over the pieces that already power BlazeUI's tooling:

- **`BlazeUI.CodeGen`** — the machine-readable component catalog (`ComponentCatalog`).
- **`BlazeUI.CLI`** — the vendoring engine: the registry sources (`IRegistrySource`),
  `DependencyResolver`, `ComponentInstaller` and the path-traversal-safe `SafePath`.

No catalog or registry logic is duplicated; the server just exposes it as MCP tools.

## Built with

The official **ModelContextProtocol** C# SDK
([modelcontextprotocol/csharp-sdk](https://github.com/modelcontextprotocol/csharp-sdk)),
version **1.4.1** (net10.0). Wired with `Microsoft.Extensions.Hosting`:
`AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly()`. Tools are
`[McpServerTool]` methods on a `[McpServerToolType]`. Logs go to **stderr only** —
stdout is the JSON-RPC 2.0 MCP channel and stays clean.

## Tools

| Tool | Description |
|------|-------------|
| `list_components` | All catalog components (name, title, category, description). Optional `category` filter. |
| `search_components` | Keyword substring search over names, descriptions and parameters. |
| `get_component` | Full metadata for one component: parameters, example, category, and its registry file list. |
| `get_component_source` | The actual source code of every file a component vendors (via `IRegistrySource`). |
| `get_examples` | Usage example(s) for a component from the catalog. |
| `add_component` | Resolves the dependency graph and reports the install plan. **`dryRun` defaults to `true`** — pass `dryRun=false` to actually write. Every target is `SafePath`-validated, so nothing is written outside `targetDirectory`. |
| `get_theme_tokens` | The design tokens (`--blaze-*` CSS custom properties) with purpose, plus the theme modes (light / dark / amoled / high-contrast / system). |
| `list_blocks` | The block-type registry items (StatCard, PageHeader). |
| `get_accessibility_notes` | Accessibility / keyboard guidance for a component (WAI-ARIA + curated keyboard notes). |

Every tool returns JSON.

## Running it

From the repository root:

```bash
dotnet run --project src/BlazeUI.Mcp
```

Or publish a self-contained build and run the executable directly:

```bash
dotnet publish src/BlazeUI.Mcp -c Release -o ./mcp-out
./mcp-out/blazeui-mcp        # blazeui-mcp.exe on Windows
```

### Registry resolution

The server finds the component registry exactly like the `blaze` CLI does:

1. the `BLAZE_REGISTRY` environment variable (a path or `http(s)` URL), then
2. walk-up discovery of `registry/registry.json` from the current directory, then
3. the registry **embedded** in the CLI assembly (so it works outside the repo too).

Run it from within the BlazeUI repo to serve live source, or anywhere to serve the
embedded snapshot.

## Client configuration

### Claude Code / `.mcp.json`

Add a `.mcp.json` at your project root (or use `claude mcp add`):

```json
{
  "mcpServers": {
    "blazeui": {
      "command": "dotnet",
      "args": ["run", "--project", "src/BlazeUI.Mcp"]
    }
  }
}
```

### Claude Desktop / `claude_desktop_config.json`

```json
{
  "mcpServers": {
    "blazeui": {
      "command": "dotnet",
      "args": ["run", "--project", "C:/dev/github/msynk/BlazeUI/src/BlazeUI.Mcp"]
    }
  }
}
```

Or point at a published executable:

```json
{
  "mcpServers": {
    "blazeui": {
      "command": "C:/dev/github/msynk/BlazeUI/mcp-out/blazeui-mcp.exe",
      "env": { "BLAZE_REGISTRY": "C:/dev/github/msynk/BlazeUI/registry/registry.json" }
    }
  }
}
```

The same `command`/`args` shape works for Cursor (`.cursor/mcp.json`) and other
MCP-capable clients.

## Tests

`tests/BlazeUI.Mcp.Tests` drives the tool handlers directly (no live transport):

```bash
dotnet test tests/BlazeUI.Mcp.Tests
```
