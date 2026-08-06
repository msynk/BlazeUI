# BlazeUI.Components

> Production-ready, accessible UI components composed from BlazeUI.Core primitives. WCAG-minded, token-driven, each with scoped CSS.

Part of the [BlazeUI](../../README.md) ecosystem.

Includes Button, Badge, Card, Input, Textarea, FormField, Checkbox, Switch, Radio/RadioGroup, Select, Dialog, Toast, Tabs, Accordion, Alert, Progress, Skeleton, Spinner, Avatar, Kbd, Separator and Breadcrumb.

## Install

```bash
dotnet add package BlazeUI.Components
```

## Register

```csharp
// Recommended umbrella entry point (wires Core + Components):
builder.Services.AddBlazeUI();

// Or granular:
builder.Services.AddBlazeUIComponents();
```
