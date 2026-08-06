using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeWizardTests
{
    // FocusAsync (roving tabindex) needs JS; loose mode makes it a no-op in tests.
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    // Builds a keyed set of <BlazeStep> children from (title, content) pairs.
    private static RenderFragment Steps(params (string Title, string Content)[] steps) => builder =>
    {
        foreach (var (title, content) in steps)
        {
            builder.OpenComponent<BlazeStep>(0);
            builder.SetKey(title);
            builder.AddComponentParameter(1, nameof(BlazeStep.Title), title);
            builder.AddComponentParameter(2, nameof(BlazeStep.ChildContent),
                (RenderFragment)(b => b.AddContent(0, content)));
            builder.CloseComponent();
        }
    };

    private static string? VisibleContent(IRenderedComponent<BlazeWizard> cut)
        => cut.Find(".blaze-wizard__content").TextContent.Trim();

    private static AngleSharp.Dom.IElement NavButton(IRenderedComponent<BlazeWizard> cut, string label)
        => cut.FindAll(".blaze-wizard__nav button").Single(b => b.GetAttribute("aria-label") == label);

    [Fact]
    public void RegistersSteps_ShowsFirstStepContent()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ChildContent, Steps(("One", "First body"), ("Two", "Second body"), ("Three", "Third body"))));

        Assert.Equal(3, cut.FindAll(".blaze-wizard__step").Count);
        Assert.Equal("First body", VisibleContent(cut));
    }

    [Fact]
    public void Next_AdvancesToNextStep_AndShowsItsContent()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ChildContent, Steps(("One", "First body"), ("Two", "Second body"))));

        NavButton(cut, "Next").Click();

        Assert.Equal("Second body", VisibleContent(cut));
    }

    [Fact]
    public void Indicator_MarksActiveStep_WithAriaCurrentAndState()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"), ("Three", "c"))));

        var steps = cut.FindAll(".blaze-wizard__step");
        Assert.Equal("step", steps[0].GetAttribute("aria-current"));
        Assert.Null(steps[1].GetAttribute("aria-current"));

        NavButton(cut, "Next").Click();

        steps = cut.FindAll(".blaze-wizard__step");
        Assert.Null(steps[0].GetAttribute("aria-current"));
        Assert.Equal("step", steps[1].GetAttribute("aria-current"));
        // The step we left is now complete; the active one is current.
        Assert.Equal("complete", steps[0].GetAttribute("data-state"));
        Assert.Equal("current", steps[1].GetAttribute("data-state"));
    }

    [Fact]
    public void Next_IsBlocked_WhenOnStepChangingCancels()
    {
        using var ctx = CreateContext();
        var changing = 0;
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.OnStepChanging, EventCallback.Factory.Create<WizardStepChangingArgs>(
                this, args => { changing++; args.Cancel = true; }))
            .Add(w => w.ChildContent, Steps(("One", "First body"), ("Two", "Second body"))));

        NavButton(cut, "Next").Click();

        Assert.Equal(1, changing);
        Assert.Equal("First body", VisibleContent(cut)); // stayed put
    }

    [Fact]
    public void Next_IsBlocked_WhenLinearStepValidationFails_AndMarksErrorState()
    {
        using var ctx = CreateContext();
        var valid = false;

        RenderFragment stepsWithValidation = builder =>
        {
            builder.OpenComponent<BlazeStep>(0);
            builder.SetKey("One");
            builder.AddComponentParameter(1, nameof(BlazeStep.Title), "One");
            builder.AddComponentParameter(2, nameof(BlazeStep.ValidateAsync),
                (Func<Task<bool>>)(() => Task.FromResult(valid)));
            builder.AddComponentParameter(3, nameof(BlazeStep.ChildContent),
                (RenderFragment)(b => b.AddContent(0, "First body")));
            builder.CloseComponent();

            builder.OpenComponent<BlazeStep>(4);
            builder.SetKey("Two");
            builder.AddComponentParameter(5, nameof(BlazeStep.Title), "Two");
            builder.AddComponentParameter(6, nameof(BlazeStep.ChildContent),
                (RenderFragment)(b => b.AddContent(0, "Second body")));
            builder.CloseComponent();
        };

        var cut = ctx.Render<BlazeWizard>(ps => ps.Add(w => w.ChildContent, stepsWithValidation));

        NavButton(cut, "Next").Click(); // validation fails -> blocked

        Assert.Equal("First body", VisibleContent(cut));
        Assert.Equal("error", cut.FindAll(".blaze-wizard__step")[0].GetAttribute("data-state"));

        valid = true;
        NavButton(cut, "Next").Click(); // now passes

        Assert.Equal("Second body", VisibleContent(cut));
    }

    [Fact]
    public void Back_IsNeverBlocked_EvenWhenCurrentStepIsInvalid()
    {
        using var ctx = CreateContext();

        RenderFragment steps = builder =>
        {
            builder.OpenComponent<BlazeStep>(0);
            builder.SetKey("One");
            builder.AddComponentParameter(1, nameof(BlazeStep.Title), "One");
            builder.AddComponentParameter(2, nameof(BlazeStep.ChildContent),
                (RenderFragment)(b => b.AddContent(0, "First body")));
            builder.CloseComponent();

            builder.OpenComponent<BlazeStep>(3);
            builder.SetKey("Two");
            builder.AddComponentParameter(4, nameof(BlazeStep.Title), "Two");
            // This step never validates, but Back must not run or be blocked by it.
            builder.AddComponentParameter(5, nameof(BlazeStep.ValidateAsync),
                (Func<Task<bool>>)(() => Task.FromResult(false)));
            builder.AddComponentParameter(6, nameof(BlazeStep.ChildContent),
                (RenderFragment)(b => b.AddContent(0, "Second body")));
            builder.CloseComponent();
        };

        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ActiveIndex, 1)
            .Add(w => w.ChildContent, steps));

        Assert.Equal("Second body", VisibleContent(cut));

        NavButton(cut, "Back").Click();

        Assert.Equal("First body", VisibleContent(cut));
    }

    [Fact]
    public void Finish_OnLastStep_FiresOnCompleted()
    {
        using var ctx = CreateContext();
        var completed = 0;
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ActiveIndex, 1)
            .Add(w => w.OnCompleted, EventCallback.Factory.Create(this, () => completed++))
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"))));

        // On the last step the primary button is Finish, not Next.
        NavButton(cut, "Finish").Click();

        Assert.Equal(1, completed);
    }

    [Fact]
    public void BindActiveIndex_PushesChangeToConsumer()
    {
        using var ctx = CreateContext();
        var active = 0;
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ActiveIndex, active)
            .Add(w => w.ActiveIndexChanged, EventCallback.Factory.Create<int>(this, v => active = v))
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"), ("Three", "c"))));

        NavButton(cut, "Next").Click();

        Assert.Equal(1, active);
    }

    [Fact]
    public void RemovingStep_UnregistersItFromTheIndicator()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"), ("Three", "c"))));

        Assert.Equal(3, cut.FindAll(".blaze-wizard__step").Count);

        cut.Render(ps => ps.Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"))));

        Assert.Equal(2, cut.FindAll(".blaze-wizard__step").Count);
    }

    [Fact]
    public void NonLinear_ArrowKeys_MoveIndicatorFocusWithoutChangingStep()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.Linear, false)
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"), ("Three", "c"))));

        // In non-linear mode every step is clickable, so arrow nav applies.
        cut.Find(".blaze-wizard__steps").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        // Focus anchor moved (tabindex=0 on the second indicator) but the active
        // step/content is unchanged until activation.
        var indicators = cut.FindAll(".blaze-wizard__indicator");
        Assert.Equal("0", indicators[1].GetAttribute("tabindex"));
        Assert.Equal("a", VisibleContent(cut));
    }

    [Fact]
    public void NonLinear_JumpAhead_DoesNotMarkSkippedStepsComplete()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.Linear, false)
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"), ("Three", "c"))));

        // Jump straight from step 0 to step 2 via its indicator (non-linear allows it).
        cut.FindAll(".blaze-wizard__indicator")[2].Click();

        var steps = cut.FindAll(".blaze-wizard__step");
        Assert.Equal("current", steps[2].GetAttribute("data-state"));
        // The step we actually left (0) is genuinely completed...
        Assert.Equal("complete", steps[0].GetAttribute("data-state"));
        // ...but the SKIPPED step (1) was never visited, so it stays upcoming - it
        // must NOT be shown as complete just because it is before the active step.
        Assert.Equal("upcoming", steps[1].GetAttribute("data-state"));
    }

    [Fact]
    public void Linear_ForwardIndicatorStep_IsNotClickable()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<BlazeWizard>(ps => ps
            .Add(w => w.ChildContent, Steps(("One", "a"), ("Two", "b"))));

        var indicators = cut.FindAll(".blaze-wizard__indicator");
        Assert.False(indicators[0].HasAttribute("disabled")); // current, clickable
        Assert.True(indicators[1].HasAttribute("disabled"));  // ahead, not reachable
    }
}
