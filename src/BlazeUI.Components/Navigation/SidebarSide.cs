namespace BlazeUI.Components;

/// <summary>
/// Which edge a <see cref="Sidebar"/> sits on. Logical (RTL-aware): under
/// <c>direction: rtl</c> <see cref="Start"/> resolves to the right edge and
/// <see cref="End"/> to the left.
/// </summary>
public enum SidebarSide
{
    /// <summary>The inline-start edge (left in LTR, right in RTL). The default.</summary>
    Start,

    /// <summary>The inline-end edge (right in LTR, left in RTL).</summary>
    End,
}
