using System.Linq;
using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render/interaction tests for the standalone Pagination pager.
public sealed class PaginationTests
{
    private static IRenderedComponent<Pagination> Render(
        BunitContext ctx, int page, int totalPages, Action<int>? onChange = null) =>
        ctx.Render<Pagination>(ps =>
        {
            ps.Add(p => p.Page, page).Add(p => p.TotalPages, totalPages);
            if (onChange is not null)
            {
                ps.Add(p => p.PageChanged, EventCallback.Factory.Create<int>(ctx, onChange));
            }
        });

    private static AngleSharp.Dom.IElement PageButton(IRenderedComponent<Pagination> cut, string text)
        => cut.FindAll("button.blaze-pagination__btn")
            .Single(b => b.TextContent.Trim() == text);

    [Fact]
    public void Pagination_RendersNavLandmark_AndList()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, 1, 5);

        var nav = cut.Find("nav.blaze-pagination");
        Assert.Equal("Pagination", nav.GetAttribute("aria-label"));
        Assert.NotNull(cut.Find(".blaze-pagination__list"));
    }

    [Fact]
    public void Pagination_CurrentPage_HasAriaCurrent()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, 3, 5);

        var current = cut.Find("[aria-current=page]");
        Assert.Equal("3", current.TextContent.Trim());
        Assert.Contains("is-current", current.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Pagination_AtFirstPage_DisablesPrevAndFirst()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, 1, 5);

        Assert.True(cut.Find("[aria-label='Previous page']").HasAttribute("disabled"));
        Assert.True(cut.Find("[aria-label='First page']").HasAttribute("disabled"));
        Assert.False(cut.Find("[aria-label='Next page']").HasAttribute("disabled"));
    }

    [Fact]
    public void Pagination_AtLastPage_DisablesNextAndLast()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, 5, 5);

        Assert.True(cut.Find("[aria-label='Next page']").HasAttribute("disabled"));
        Assert.True(cut.Find("[aria-label='Last page']").HasAttribute("disabled"));
        Assert.False(cut.Find("[aria-label='Previous page']").HasAttribute("disabled"));
    }

    [Fact]
    public void Pagination_LargeRange_RendersEllipsis_HiddenFromAt()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, 1, 20);

        var ellipses = cut.FindAll(".blaze-pagination__ellipsis");
        Assert.NotEmpty(ellipses);
        Assert.All(ellipses, e => Assert.Equal("true", e.GetAttribute("aria-hidden")));

        // First and last pages are always present even with a gap.
        Assert.NotNull(PageButton(cut, "1"));
        Assert.NotNull(PageButton(cut, "20"));
    }

    [Fact]
    public void Pagination_ClickingPage_RaisesPageChanged()
    {
        using var ctx = new BunitContext();
        var page = 1;
        var cut = Render(ctx, 1, 10, p => page = p);

        PageButton(cut, "3").Click();
        Assert.Equal(3, page);
    }

    [Fact]
    public void Pagination_Next_MovesForward()
    {
        using var ctx = new BunitContext();
        var page = 2;
        var cut = Render(ctx, 2, 10, p => page = p);

        cut.Find("[aria-label='Next page']").Click();
        Assert.Equal(3, page);
    }

    [Fact]
    public void Pagination_ComputesPageCount_FromTotalItemsAndPageSize()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Pagination>(ps => ps
            .Add(p => p.Page, 1)
            .Add(p => p.TotalItems, 240)
            .Add(p => p.PageSize, 10));

        // 240 / 10 = 24 pages; the last page button must exist.
        Assert.NotNull(PageButton(cut, "24"));
    }

    [Fact]
    public void Pagination_OutOfRangePage_ReconcilesToParent_WithClampedValue()
    {
        using var ctx = new BunitContext();
        int? reconciled = null;
        var cut = Render(ctx, 99, 5, p => reconciled = p);

        // An out-of-range incoming Page is pushed back to the parent clamped to the
        // last valid page, so the displayed page and the bound Page reconcile.
        Assert.Equal(5, reconciled);
    }

    [Fact]
    public void Pagination_InRangePage_DoesNotReconcile()
    {
        using var ctx = new BunitContext();
        var raised = false;
        var cut = Render(ctx, 3, 5, _ => raised = true);

        // A valid page must not trigger a spurious PageChanged (no reconcile loop).
        Assert.False(raised);
    }

    [Fact]
    public void Pagination_HrefBuilderMode_OutOfRangePage_DoesNotRaisePageChanged()
    {
        using var ctx = new BunitContext();
        var raised = false;
        var cut = ctx.Render<Pagination>(ps => ps
            .Add(p => p.Page, 99)
            .Add(p => p.TotalPages, 5)
            .Add(p => p.HrefBuilder, (Func<int, string>)(n => $"?page={n}"))
            .Add(p => p.PageChanged, EventCallback.Factory.Create<int>(ctx, _ => raised = true)));

        // Anchor (HrefBuilder) mode navigates through the URL, so an out-of-range
        // Page must NOT be reconciled via PageChanged - that is the button-mode
        // contract only, and raising it here could loop.
        Assert.False(raised);

        // It renders anchors, not buttons.
        Assert.NotEmpty(cut.FindAll("a.blaze-pagination__btn"));
        Assert.Empty(cut.FindAll("button.blaze-pagination__btn"));
    }

    [Fact]
    public void Pagination_Disabled_DisablesEveryButton()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<Pagination>(ps => ps
            .Add(p => p.Page, 2)
            .Add(p => p.TotalPages, 5)
            .Add(p => p.Disabled, true));

        Assert.All(cut.FindAll("button.blaze-pagination__btn"), b => Assert.True(b.HasAttribute("disabled")));
    }
}
