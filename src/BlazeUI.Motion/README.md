# BlazeUI.Motion

> Declarative CSS enter animations for Blazor: fade, slide (up/down/left/right) and scale, honoring `prefers-reduced-motion`.

Part of the [BlazeUI](../../README.md) ecosystem.

Wrap any content in `<Motion Animate="MotionAnimation.FadeIn">…</Motion>`.

Roadmap: spring physics, stagger, layout and shared-element transitions.

## Install

```bash
dotnet add package BlazeUI.Motion
```

## Register

```csharp
builder.Services.AddBlazeUIMotion();
```
