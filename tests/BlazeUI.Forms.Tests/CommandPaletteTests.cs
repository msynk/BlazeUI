using BlazeUI.Components;
using BlazeUI.Core;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Integration tests: the CommandPalette reuses Dialog's portal machinery and
// registers a global hotkey through the Core interop module.
public sealed class CommandPaletteTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // The palette activates a focus trap and registers a hotkey after render;
        // loose mode lets the module import and those calls no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IReadOnlyList<CommandItem> SampleItems(Action? onNewFile = null) =>
    [
        new("New file", () => { onNewFile?.Invoke(); return Task.CompletedTask; }, Group: "Create", Keywords: ["add"]),
        new("Search files", () => Task.CompletedTask, Group: "Navigate"),
        new("Open settings", () => Task.CompletedTask, Group: "Navigate", Keywords: ["preferences"]),
    ];

    [Fact]
    public void Open_RendersComboboxAndListbox_WithOptions()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Items, SampleItems()));

        var panel = host.WaitForElement("[role=dialog]");
        Assert.Equal("true", panel.GetAttribute("aria-modal"));

        var input = host.Find("input[role=combobox]");
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.Equal("list", input.GetAttribute("aria-autocomplete"));

        var listbox = host.Find("[role=listbox]");
        Assert.Equal(input.GetAttribute("aria-controls"), listbox.GetAttribute("id"));

        Assert.Equal(3, host.FindAll("[role=option]").Count);
        // The two groups are exposed with their labels.
        Assert.Equal(2, host.FindAll("[role=group]").Count);
    }

    [Fact]
    public void Typing_FiltersOptions()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Items, SampleItems()));

        host.WaitForElement("input[role=combobox]").Input("settings");

        host.WaitForAssertion(() =>
        {
            var options = host.FindAll("[role=option]");
            Assert.Single(options);
            Assert.Contains("Open settings", options[0].TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Typing_MatchesKeywords()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Items, SampleItems()));

        // "preferences" only appears in Open settings' keywords, not its label.
        host.WaitForElement("input[role=combobox]").Input("preferences");

        host.WaitForAssertion(() =>
        {
            var options = host.FindAll("[role=option]");
            Assert.Single(options);
            Assert.Contains("Open settings", options[0].TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ArrowDown_MovesActiveDescendant()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Items, SampleItems()));

        var input = host.WaitForElement("input[role=combobox]");
        var options = host.FindAll("[role=option]");
        // Active option starts on the first item.
        Assert.Equal(options[0].GetAttribute("id"), input.GetAttribute("aria-activedescendant"));

        input.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        host.WaitForAssertion(() =>
        {
            var refreshed = host.Find("input[role=combobox]");
            var opts = host.FindAll("[role=option]");
            Assert.Equal(opts[1].GetAttribute("id"), refreshed.GetAttribute("aria-activedescendant"));
            Assert.Equal("true", opts[1].GetAttribute("aria-selected"));
        });
    }

    [Fact]
    public void Enter_RunsActiveActionAndCloses()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;
        var ran = false;

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(c => c.Items, SampleItems(onNewFile: () => ran = true)));

        host.WaitForElement("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.True(ran);
        Assert.False(open);
    }

    [Fact]
    public void OptionClick_RunsActionAndCloses()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;
        var ran = false;

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(c => c.Items, SampleItems(onNewFile: () => ran = true)));

        host.WaitForElement("[role=option]").Click();

        Assert.True(ran);
        Assert.False(open);
    }

    [Fact]
    public void Escape_RequestsClose()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(c => c.Items, SampleItems()));

        host.WaitForElement("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.False(open);
    }

    [Fact]
    public void NoMatch_ShowsEmptyText()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.EmptyText, "Nothing here")
            .Add(c => c.Items, SampleItems()));

        host.WaitForElement("input[role=combobox]").Input("zzzzz");

        host.WaitForAssertion(() =>
        {
            Assert.Empty(host.FindAll("[role=option]"));
            Assert.Contains("Nothing here", host.Find(".blaze-cmdk__empty").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void EnableHotKey_RegistersHotkeyViaJs()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.EnableHotKey, true)
            .Add(c => c.Items, SampleItems()));

        module.VerifyInvoke("registerHotkey");
    }

    [Fact]
    public void DisableHotKey_DoesNotRegister()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.EnableHotKey, false)
            .Add(c => c.Items, SampleItems()));

        Assert.DoesNotContain(module.Invocations, i => i.Identifier == "registerHotkey");
    }

    [Fact]
    public void ChangingHotKey_ReRegistersTheHotkey()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        ctx.Render<OverlayHost>();

        var cut = ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.HotKey, "k")
            .Add(c => c.EnableHotKey, true)
            .Add(c => c.Items, SampleItems()));

        var initial = module.Invocations.Count(i => i.Identifier == "registerHotkey");
        Assert.True(initial >= 1);

        // Changing the hotkey after first render must re-register, not stay on "k".
        cut.Render(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.HotKey, "p")
            .Add(c => c.EnableHotKey, true)
            .Add(c => c.Items, SampleItems()));

        cut.WaitForAssertion(() =>
            Assert.True(module.Invocations.Count(i => i.Identifier == "registerHotkey") > initial));
    }

    [Fact]
    public void EnablingHotKeyAfterFirstRender_Registers()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        ctx.Render<OverlayHost>();

        var cut = ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.EnableHotKey, false)
            .Add(c => c.Items, SampleItems()));

        Assert.DoesNotContain(module.Invocations, i => i.Identifier == "registerHotkey");

        cut.Render(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.EnableHotKey, true)
            .Add(c => c.Items, SampleItems()));

        cut.WaitForAssertion(() =>
            Assert.Contains(module.Invocations, i => i.Identifier == "registerHotkey"));
    }

    [Fact]
    public void Dispose_UnregistersTheHotkey_AndDoesNotThrow()
    {
        var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        // A non-zero handle so DisposeAsync's unregister path (guarded by id != 0) runs.
        module.Setup<long>("registerHotkey", _ => true).SetResult(7);
        ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.EnableHotKey, true)
            .Add(c => c.Items, SampleItems()));

        module.VerifyInvoke("registerHotkey");

        // Disposing the context tears the components down; that must release the
        // document-level hotkey listener (no leaked handler / DotNetObjectReference)
        // and must not throw.
        ctx.Dispose();

        Assert.Contains(module.Invocations, i => i.Identifier == "unregisterHotkey");
    }

    [Fact]
    public void ArrowDown_ScrollsActiveOptionIntoView()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Items, SampleItems()));

        host.WaitForElement("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        host.WaitForAssertion(() =>
            Assert.Contains(ctx.JSInterop.Invocations, i => i.Identifier == "scrollOptionIntoView"));
    }

    [Fact]
    public void CommandThatThrows_StillClosesThePalette_AndReleasesTheTrap()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        // Uncontrolled (no OpenChanged): the palette manages its own visibility, so
        // closing means the overlay/dialog is torn down.
        ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Items, new List<CommandItem>
            {
                new("Boom", () => throw new InvalidOperationException("boom")),
            }));

        var option = host.WaitForElement("[role=option]");

        // The action throws, but the palette must still close (finally cleanup).
        Assert.ThrowsAny<InvalidOperationException>(() => option.Click());

        Assert.Empty(host.FindAll("[role=dialog]"));
    }
}
