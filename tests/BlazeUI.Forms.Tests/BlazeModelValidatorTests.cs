using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeModelValidatorTests
{
    private sealed class Model
    {
        public string? Name { get; set; }

        public string? Email { get; set; }
    }

    private static IRenderedComponent<BlazeModelValidator> Render(
        BunitContext ctx,
        EditContext editContext,
        Func<object, string?, CancellationToken, Task<IReadOnlyList<BlazeModelValidator.Failure>>> validator,
        string? ruleSet = null)
        => ctx.Render<BlazeModelValidator>(ps => ps
            .AddCascadingValue(editContext)
            .Add(v => v.Validator, validator)
            .Add(v => v.RuleSet, ruleSet));

    [Fact]
    public async Task ValidateAsync_AppliesAllFailures_AndReturnsInvalid()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = Render(ctx, editContext, (_, _, _) => Task.FromResult<IReadOnlyList<BlazeModelValidator.Failure>>(
        [
            new("Name", "Name is required"),
            new("Email", "Email is required"),
        ]));

        var valid = await cut.InvokeAsync(() => cut.Instance.ValidateAsync());

        Assert.False(valid);
        Assert.Contains("Name is required", editContext.GetValidationMessages(editContext.Field("Name")));
        Assert.Contains("Email is required", editContext.GetValidationMessages(editContext.Field("Email")));
    }

    [Fact]
    public async Task ValidateAsync_WithNoFailures_ReturnsValid()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = Render(ctx, editContext,
            (_, _, _) => Task.FromResult<IReadOnlyList<BlazeModelValidator.Failure>>([]));

        var valid = await cut.InvokeAsync(() => cut.Instance.ValidateAsync());

        Assert.True(valid);
    }

    [Fact]
    public async Task AsyncValidation_SubmitAlone_DoesNotApplyMessages_ButAwaitingValidateAsyncDoes()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var gate = new TaskCompletionSource<IReadOnlyList<BlazeModelValidator.Failure>>();

        var cut = Render(ctx, editContext, (_, _, _) => gate.Task);

        // EditContext.Validate() (the EditForm submit path) is SYNCHRONOUS and
        // cannot await a truly async validator, so right after "submit" the async
        // messages are NOT yet present. This is the fundamental Blazor limitation
        // the component documents.
        await ctx.Renderer.Dispatcher.InvokeAsync(() => editContext.Validate());
        Assert.Empty(editContext.GetValidationMessages(editContext.Field("Name")));

        // The honest pattern: consumers AWAIT the explicit async API to gate
        // submission. Once awaited (and the validator resolves), the messages apply.
        var validate = cut.InvokeAsync(() => cut.Instance.ValidateAsync());
        await cut.InvokeAsync(() => gate.SetResult(
        [
            new("Name", "Required"),
        ]));
        await validate;

        Assert.Contains("Required", editContext.GetValidationMessages(editContext.Field("Name")));
    }

    [Fact]
    public async Task RapidFieldValidations_SupersedePriorRun_NoStaleOrDuplicateMessages()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var first = new TaskCompletionSource<IReadOnlyList<BlazeModelValidator.Failure>>();
        var second = new TaskCompletionSource<IReadOnlyList<BlazeModelValidator.Failure>>();
        var calls = 0;

        var cut = Render(ctx, editContext, (_, _, _) =>
        {
            calls++;
            return calls == 1 ? first.Task : second.Task;
        });

        var field = editContext.Field("Name");

        // Two rapid field validations: the second supersedes (cancels) the first.
        var run1 = cut.InvokeAsync(() => cut.Instance.ValidateFieldAsync(field));
        var run2 = cut.InvokeAsync(() => cut.Instance.ValidateFieldAsync(field));

        // The stale first run resolves LATE with an error; it must be discarded so
        // it cannot clobber the store. The current run resolves valid.
        await cut.InvokeAsync(() => first.SetResult([new("Name", "stale")]));
        await cut.InvokeAsync(() => second.SetResult([]));
        await run1;
        await run2;

        // No stale "stale" message and no duplicates survive.
        Assert.Empty(editContext.GetValidationMessages(field));
    }

    [Fact]
    public async Task FieldChanged_AppliesOnlyThatFieldsMessages()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = Render(ctx, editContext, (_, _, _) => Task.FromResult<IReadOnlyList<BlazeModelValidator.Failure>>(
        [
            new("Name", "Name bad"),
            new("Email", "Email bad"),
        ]));

        await cut.InvokeAsync(() => cut.Instance.ValidateFieldAsync(editContext.Field("Name")));

        Assert.Contains("Name bad", editContext.GetValidationMessages(editContext.Field("Name")));
        // The Email failure must NOT be applied by a single-field validation.
        Assert.Empty(editContext.GetValidationMessages(editContext.Field("Email")));
    }

    [Fact]
    public async Task RuleSet_IsPassedThrough_ToTheDelegate()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        string? captured = "unset";

        var cut = Render(ctx, editContext, (_, ruleSet, _) =>
        {
            captured = ruleSet;
            return Task.FromResult<IReadOnlyList<BlazeModelValidator.Failure>>([]);
        }, ruleSet: "StepA");

        await cut.InvokeAsync(() => cut.Instance.ValidateAsync());
        Assert.Equal("StepA", captured); // falls back to the RuleSet parameter

        await cut.InvokeAsync(() => cut.Instance.ValidateAsync("StepB"));
        Assert.Equal("StepB", captured); // explicit argument wins
    }
}
