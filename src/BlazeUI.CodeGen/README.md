# BlazeUI.CodeGen

> Machine-readable component metadata: a curated `ComponentCatalog` that tooling and LLM-driven code generation can consume as JSON.

Part of the [BlazeUI](../../README.md) ecosystem.

This package is a plain library - it exposes no services and requires no DI registration.

## Install

```bash
dotnet add package BlazeUI.CodeGen
```

## Use

```csharp
using BlazeUI.CodeGen;

string json = ComponentCatalog.ToJson();
```
