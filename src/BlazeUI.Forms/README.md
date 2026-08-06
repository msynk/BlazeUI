# BlazeUI.Forms

> Strongly-typed, `EditContext`-integrated form controls (`BlazeField`, `BlazeInputText`, `BlazeSelect`, `BlazeCheckbox`) that keep labels, hints and validation messages in sync automatically.

Part of the [BlazeUI](../../README.md) ecosystem.

Validation flows through Blazor's standard `EditContext` (e.g. DataAnnotations).

## Advanced building blocks

- **`BlazeWizard` + `BlazeStep`** — multi-step forms with an accessible step
  indicator (`aria-current="step"`, per-step state), `@bind-ActiveIndex`, a
  `Linear` mode that blocks advancing past an invalid step, per-step
  `ValidateAsync`, and an awaited/cancellable `OnStepChanging` guard.
- **`BlazeAsyncValidator`** — additive, debounced async validation layered on top
  of the existing synchronous validation. Per-field *validating* state
  (`IsValidating`, and the `IsValidationPending` shim toward .NET 11's native
  async `EditContext`), cancellation of superseded runs, and messages pushed into
  the `ValidationMessageStore`. Pair with **`BlazeValidatingIndicator`** for a
  spinner while a field validates.
- **`BlazeFieldArray<TItem>`** — dynamic repeating fields over a bound list with
  stable per-row identity (a `Guid` per row, not the index), `MinItems`/`MaxItems`
  gating and `Add`/`Insert`/`RemoveAt`/`Move`/`Swap`.
- **`BlazeModelValidator`** — adapts any external validation engine (e.g.
  FluentValidation) to an `EditContext` through a delegate, with per-step rule
  sets — without the library taking a dependency on that engine.

## Install

```bash
dotnet add package BlazeUI.Forms
```

## Register

```csharp
builder.Services.AddBlazeUIForms();
```
