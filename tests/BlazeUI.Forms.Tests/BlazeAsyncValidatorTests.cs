using System.Collections;
using System.Linq.Expressions;
using System.Net.Http;
using System.Reflection;
using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeAsyncValidatorTests
{
    // The private per-field CancellationTokenSource map, so a test can prove a
    // completed/faulted run leaves no source behind (no leak).
    private static IDictionary RunningSources(BlazeAsyncValidator validator)
        => (IDictionary)typeof(BlazeAsyncValidator)
            .GetField("_running", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(validator)!;

    private sealed class Model
    {
        public string? Username { get; set; }
    }

    // A BlazeInputText bound to model.Username, so real field-change events flow
    // through the EditContext into the async validator.
    private static RenderFragment UsernameInput(object receiver, Model model) => builder =>
    {
        builder.OpenComponent<BlazeInputText>(0);
        builder.AddComponentParameter(1, nameof(BlazeInputText.Value), model.Username);
        builder.AddComponentParameter(2, "ValueExpression", (Expression<Func<string?>>)(() => model.Username));
        builder.AddComponentParameter(3, "ValueChanged",
            EventCallback.Factory.Create<string?>(receiver, v => model.Username = v));
        builder.CloseComponent();
    };

    private static IRenderedComponent<BlazeAsyncValidator> RenderValidator(
        BunitContext ctx,
        EditContext editContext,
        Model model,
        Func<FieldIdentifier, CancellationToken, Task<IEnumerable<string>>> validator,
        int delay = 0)
        => ctx.Render<BlazeAsyncValidator>(ps => ps
            .AddCascadingValue(editContext)
            .Add(v => v.ValidationDelay, delay)
            .Add(v => v.Validator, validator)
            .Add(v => v.ChildContent, UsernameInput(ctx, model)));

    [Fact]
    public void Debounce_CoalescesRapidChanges_IntoASingleValidation()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var calls = 0;

        var cut = RenderValidator(ctx, editContext, model,
            (_, _) => { Interlocked.Increment(ref calls); return Task.FromResult<IEnumerable<string>>([]); },
            delay: 40);

        // Two changes well within the debounce window: the first is superseded.
        cut.Find("input").Input("a");
        cut.Find("input").Input("ab");

        cut.WaitForAssertion(() => Assert.Equal(1, calls), TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task PendingState_IsTrueWhileRunning_ThenFalse()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var gate = new TaskCompletionSource<IEnumerable<string>>();

        var cut = RenderValidator(ctx, editContext, model, (_, _) => gate.Task);

        cut.Find("input").Input("bob");

        var field = editContext.Field(nameof(Model.Username));
        Assert.True(cut.Instance.IsValidating(field));
        Assert.True(cut.Instance.IsValidationPending);

        await cut.InvokeAsync(() => gate.SetResult([]));

        cut.WaitForAssertion(() =>
        {
            Assert.False(cut.Instance.IsValidating(field));
            Assert.False(cut.Instance.IsValidationPending);
        });
    }

    [Fact]
    public async Task Messages_ArePushedToEditContext_AndSetAriaInvalid()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var gate = new TaskCompletionSource<IEnumerable<string>>();

        var cut = RenderValidator(ctx, editContext, model, (_, _) => gate.Task);

        cut.Find("input").Input("taken");
        await cut.InvokeAsync(() => gate.SetResult(["Username is taken"]));

        var field = editContext.Field(nameof(Model.Username));
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Username is taken", editContext.GetValidationMessages(field));
            Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        });
    }

    [Fact]
    public async Task SupersededValidation_IsCancelled_NoStaleErrorRemains()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var first = new TaskCompletionSource<IEnumerable<string>>();
        var second = new TaskCompletionSource<IEnumerable<string>>();
        var call = 0;

        var cut = RenderValidator(ctx, editContext, model, (_, ct) =>
        {
            call++;
            return call == 1 ? first.Task : second.Task;
        });

        cut.Find("input").Input("a");  // starts validation #1
        cut.Find("input").Input("ab"); // supersedes #1, starts validation #2

        // Now let the stale first validation resolve with an error: it must be
        // discarded because its token was cancelled.
        await cut.InvokeAsync(() => first.SetResult(["stale error"]));
        await cut.InvokeAsync(() => second.SetResult([])); // current one is valid

        var field = editContext.Field(nameof(Model.Username));
        cut.WaitForAssertion(() =>
        {
            Assert.Empty(editContext.GetValidationMessages(field));
            Assert.False(cut.Instance.IsValidating(field));
        });
    }

    [Fact]
    public async Task ValidatorThrowingNonCancellation_ClearsValidatingState_AndReleasesCts()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var gate = new TaskCompletionSource<IEnumerable<string>>();
        var calls = 0;

        var cut = RenderValidator(ctx, editContext, model, (_, _) =>
        {
            calls++;
            return calls == 1 ? gate.Task : Task.FromResult<IEnumerable<string>>([]);
        });

        var field = editContext.Field(nameof(Model.Username));
        cut.Find("input").Input("bob");
        Assert.True(cut.Instance.IsValidating(field));

        // The validator faults with a NON-cancellation error (e.g. a network call).
        await cut.InvokeAsync(() => gate.SetException(new HttpRequestException("boom")));

        // The field must not be left stuck "validating", and its CTS must be
        // disposed and removed (no leak) - the spinner clears and submit unlocks.
        cut.WaitForAssertion(() =>
        {
            Assert.False(cut.Instance.IsValidating(field));
            Assert.False(cut.Instance.IsValidationPending);
            Assert.Empty(RunningSources(cut.Instance));
        });

        // No stale error was left behind, and a subsequent valid change works.
        Assert.Empty(editContext.GetValidationMessages(field));
        cut.Find("input").Input("bobby");
        cut.WaitForAssertion(() =>
        {
            Assert.False(cut.Instance.IsValidating(field));
            Assert.Empty(editContext.GetValidationMessages(field));
        });
    }

    [Fact]
    public async Task ValidatorThrowsOwnOce_WhileTokenNotCancelled_ClearsValidatingState()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var gate = new TaskCompletionSource<IEnumerable<string>>();
        var calls = 0;

        var cut = RenderValidator(ctx, editContext, model, (_, _) =>
        {
            calls++;
            return calls == 1 ? gate.Task : Task.FromResult<IEnumerable<string>>([]);
        });

        var field = editContext.Field(nameof(Model.Username));
        cut.Find("input").Input("bob");
        Assert.True(cut.Instance.IsValidating(field));

        // The validator throws OperationCanceledException for its OWN reasons while
        // our token is NOT cancelled (there was no superseding change). It must NOT
        // be misclassified as superseded and left stuck.
        await cut.InvokeAsync(() => gate.SetException(new OperationCanceledException()));

        cut.WaitForAssertion(() =>
        {
            Assert.False(cut.Instance.IsValidating(field));
            Assert.False(cut.Instance.IsValidationPending);
            Assert.Empty(RunningSources(cut.Instance));
        });
    }

    [Fact]
    public async Task ValidateAsyncShim_RunsImmediately_WithoutDebounce()
    {
        using var ctx = new BunitContext();
        var model = new Model { Username = "x" };
        var editContext = new EditContext(model);

        var cut = RenderValidator(ctx, editContext, model,
            (_, _) => Task.FromResult<IEnumerable<string>>(["nope"]),
            delay: 5000); // long debounce that the shim must bypass

        var field = editContext.Field(nameof(Model.Username));
        await cut.InvokeAsync(() => cut.Instance.ValidateAsync(field));

        Assert.Contains("nope", editContext.GetValidationMessages(field));
    }
}
