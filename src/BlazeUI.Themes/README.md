# BlazeUI.Themes

> Design-token theme engine. Built-in Light, Dark, AMOLED and High-Contrast themes, all expressed as CSS variables selected via a `data-blaze-theme` attribute.

Part of the [BlazeUI](../../README.md) ecosystem.

Every color and metric is a CSS variable, so a custom theme is simply your own `[data-blaze-theme="..."]` token block - there is no separate custom-theme API today.

## Install

```bash
dotnet add package BlazeUI.Themes
```

## Register

```csharp
builder.Services.AddBlazeUIThemes();
```
