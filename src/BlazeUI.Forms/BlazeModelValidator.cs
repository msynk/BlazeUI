using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazeUI.Forms;

/// <summary>
/// A validator component that adapts any external validation engine (for example
/// FluentValidation) to an <see cref="EditContext"/> without the Forms library
/// taking a dependency on it. Consumers supply a delegate that validates the
/// model — optionally scoped to a named rule set, so a wizard can validate one
/// step at a time — and returns <c>(field, message)</c> pairs. The delegate is
/// wired to full-model validation on submit and to single-field validation on
/// change.
/// </summary>
public sealed class BlazeModelValidator : ComponentBase, IDisposable
{
    /// <summary>The result type returned by a <see cref="Validator"/> delegate.</summary>
    public sealed record Failure(string Field, string Message);

    [CascadingParameter] private EditContext? CurrentEditContext { get; set; }

    /// <summary>
    /// Validates the model against an optional rule set and returns the failures.
    /// The arguments are the model instance, the rule set name (or <see langword="null"/>)
    /// and a cancellation token. Keeps the Forms library free of any concrete
    /// validation dependency.
    /// </summary>
    [Parameter, EditorRequired]
    public Func<object, string?, CancellationToken, Task<IReadOnlyList<Failure>>> Validator { get; set; } = default!;

    /// <summary>
    /// The rule set passed to <see cref="Validator"/> (e.g. a wizard step's name).
    /// Null validates the whole model.
    /// </summary>
    [Parameter] public string? RuleSet { get; set; }

    private EditContext? _subscribed;
    private ValidationMessageStore? _store;

    // The in-flight validation run (model or field). A new run cancels the prior
    // one so a superseded run cannot clobber the shared message store or leave
    // stale/duplicated messages; each run releases its own source in its finally.
    private CancellationTokenSource? _running;
    private bool _disposed;

    protected override void OnParametersSet()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException(
                $"{nameof(BlazeModelValidator)} requires a cascading {nameof(EditContext)} (place it inside an EditForm).");
        }

        if (!ReferenceEquals(_subscribed, CurrentEditContext))
        {
            Unsubscribe();
            _subscribed = CurrentEditContext;
            _store = new ValidationMessageStore(CurrentEditContext);
            CurrentEditContext.OnValidationRequested += OnValidationRequested;
            CurrentEditContext.OnFieldChanged += OnFieldChanged;
        }
    }

    // EditContext.Validate() reads the message store SYNCHRONOUSLY right after
    // raising this event, so a truly async validator cannot have applied its
    // messages in time - this handler kicks off the run but cannot gate submit.
    // Consumers that need async model validation to block submission MUST await
    // the public ValidateAsync (see its docs and the wizard's OnStepChanging).
    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs e)
        => _ = ObserveAsync(ValidateAsync());

    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
        => _ = ObserveAsync(ValidateFieldAsync(e.FieldIdentifier));

    // Wrap a fire-and-forget validation so a faulting validator never surfaces as
    // an unobserved task exception; supersession cancellations are expected.
    private static async Task ObserveAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer run - expected, nothing to observe.
        }
        catch (Exception)
        {
            // The validator itself faulted; swallow so the background task is not
            // left unobserved. An awaited ValidateAsync still surfaces the error.
        }
    }

    /// <summary>
    /// Runs full-model validation for the given rule set (defaults to
    /// <see cref="RuleSet"/>), replaces all messages and returns whether the
    /// model is valid. Named to line up with .NET 11's native
    /// <c>EditContext.ValidateAsync</c> so this stays a thin shim.
    /// </summary>
    /// <remarks>
    /// This is the awaitable entry point for async model validation. Because
    /// <see cref="EditContext.Validate"/> (and therefore an <c>EditForm</c>'s
    /// synchronous submit) cannot await, an <c>EditForm</c> submit will NOT wait
    /// for async rules to apply. To gate submission on async validation, await
    /// this method yourself - for example in the form's <c>OnSubmit</c> handler
    /// or a wizard step's <c>OnStepChanging</c>/<c>ValidateAsync</c> - and only
    /// proceed when it returns <see langword="true"/>. A new call supersedes any
    /// validation still in flight.
    /// </remarks>
    public async Task<bool> ValidateAsync(string? ruleSet = null, CancellationToken cancellationToken = default)
    {
        if (_store is null || _subscribed is null)
        {
            return true;
        }

        var (token, cts) = BeginRun(cancellationToken);
        try
        {
            var failures = await Validator(_subscribed.Model, ruleSet ?? RuleSet, token);

            // A newer run superseded us: leave the store to that run.
            if (token.IsCancellationRequested || _disposed)
            {
                return failures.Count == 0;
            }

            _store.Clear();
            foreach (var failure in failures)
            {
                _store.Add(_subscribed.Field(failure.Field), failure.Message);
            }

            _subscribed.NotifyValidationStateChanged();
            return failures.Count == 0;
        }
        finally
        {
            EndRun(cts);
        }
    }

    /// <summary>
    /// Runs validation and applies only the messages for <paramref name="field"/>,
    /// leaving other fields' messages untouched. A new call supersedes any
    /// validation still in flight, so rapid field changes cannot leave stale or
    /// duplicated messages.
    /// </summary>
    public async Task ValidateFieldAsync(FieldIdentifier field, CancellationToken cancellationToken = default)
    {
        if (_store is null || _subscribed is null)
        {
            return;
        }

        var (token, cts) = BeginRun(cancellationToken);
        try
        {
            var failures = await Validator(_subscribed.Model, RuleSet, token);

            // Superseded by a newer run: do not touch this field's messages.
            if (token.IsCancellationRequested || _disposed)
            {
                return;
            }

            _store.Clear(field);
            foreach (var failure in failures)
            {
                if (string.Equals(failure.Field, field.FieldName, StringComparison.Ordinal))
                {
                    _store.Add(field, failure.Message);
                }
            }

            _subscribed.NotifyValidationStateChanged();
        }
        finally
        {
            EndRun(cts);
        }
    }

    // Cancels the prior in-flight run (without disposing it - that run owns its
    // own disposal) and installs a fresh source, linked to any external token.
    private (CancellationToken Token, CancellationTokenSource Cts) BeginRun(CancellationToken external)
    {
        _running?.Cancel();
        var cts = external.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(external)
            : new CancellationTokenSource();
        _running = cts;
        return (cts.Token, cts);
    }

    private void EndRun(CancellationTokenSource cts)
    {
        if (ReferenceEquals(_running, cts))
        {
            _running = null;
        }

        cts.Dispose();
    }

    private void Unsubscribe()
    {
        if (_subscribed is not null)
        {
            _subscribed.OnValidationRequested -= OnValidationRequested;
            _subscribed.OnFieldChanged -= OnFieldChanged;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        Unsubscribe();
        _running?.Cancel();
        _running?.Dispose();
        _running = null;
    }
}
