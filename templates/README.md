# BlazeUI.Templates

The `dotnet new` template pack lives at [`src/BlazeUI.Templates`](../src/BlazeUI.Templates) and ships as the **BlazeUI.Templates** NuGet package.

```bash
dotnet new install BlazeUI.Templates
dotnet new blazeapp -n MyApp
```

`dotnet new blazeapp` scaffolds a Blazor Web App pre-wired with `AddBlazeUI()` and `<ThemeProvider>`, referencing the `BlazeUI.Components` package.

> Prefer to *own* your components instead of referencing a package? Use the CLI:
> `blaze new MyApp` scaffolds the same app but copies the component source in.
