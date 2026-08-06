# Security Policy

## Reporting a vulnerability

Please report suspected vulnerabilities privately via a GitHub security advisory
on the repository rather than opening a public issue. We aim to acknowledge
reports promptly and will coordinate a fix and disclosure timeline with you.

## Security model notes

### CLI vendoring is path-traversal safe

The `blaze` CLI installs component source described by a registry JSON whose
`target` (destination) and, for HTTP registries, `source` fields are **untrusted
input**. A malicious or compromised registry could otherwise write files outside
the user's project (arbitrary file write → potential code execution).

Every path that turns a registry-supplied `target`/`source` (or a manifest-stored
path) into a real filesystem path is routed through
`src/BlazeUI.CLI/Registry/SafePath.cs`, which:

- rejects absolute, drive-qualified, and UNC paths;
- rejects any `..` component that escapes the project root;
- confines all writes and deletes to the target directory.

An unsafe path aborts the whole operation — no partial writes. The same guard
applies to `blaze new`, `add`, `upgrade`, `remove`, `diff`, the install manifest,
and the `BlazeUI.Mcp` `add_component` tool (which is dry-run by default).

### HTTP registries

`HttpRegistrySource` only fetches files under the registry's base URL: absolute,
scheme-relative (`//host`), and `../`-escaping `source` values are rejected.
Downloads are size-capped and time-limited.

Regression tests for these guarantees live in
`tests/BlazeUI.CLI.Tests/PathTraversalSecurityTests.cs` and the HTTP registry
tests — keep them green.
