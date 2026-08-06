namespace BlazeUI.Icons;

/// <summary>
/// The canonical names of the built-in BlazeUI icons. Names are stable,
/// kebab-case and match the Lucide naming scheme so tooling and LLMs can
/// reference them reliably. Every name here has a matching entry in
/// <see cref="IconLibrary"/> (a test enforces they stay in sync).
/// </summary>
public static class IconNames
{
    // Status / feedback
    public const string AlertCircle = "alert-circle";
    public const string AlertTriangle = "alert-triangle";
    public const string CheckCircle = "check-circle";
    public const string HelpCircle = "help-circle";
    public const string Info = "info";
    public const string XCircle = "x-circle";

    // Primitives
    public const string Check = "check";
    public const string X = "x";
    public const string Plus = "plus";
    public const string PlusCircle = "plus-circle";
    public const string Minus = "minus";
    public const string MinusCircle = "minus-circle";

    // Chevrons
    public const string ChevronDown = "chevron-down";
    public const string ChevronUp = "chevron-up";
    public const string ChevronLeft = "chevron-left";
    public const string ChevronRight = "chevron-right";

    // Arrows
    public const string ArrowLeft = "arrow-left";
    public const string ArrowRight = "arrow-right";
    public const string ArrowUp = "arrow-up";
    public const string ArrowDown = "arrow-down";

    // Actions
    public const string Copy = "copy";
    public const string Download = "download";
    public const string Edit = "edit";
    public const string ExternalLink = "external-link";
    public const string Filter = "filter";
    public const string Link = "link";
    public const string LogOut = "log-out";
    public const string Refresh = "refresh";
    public const string Save = "save";
    public const string Search = "search";
    public const string Trash = "trash";
    public const string Upload = "upload";

    // Objects / content
    public const string Calendar = "calendar";
    public const string Clock = "clock";
    public const string File = "file";
    public const string Folder = "folder";
    public const string Home = "home";
    public const string Image = "image";
    public const string Mail = "mail";
    public const string MessageSquare = "message-square";
    public const string Phone = "phone";
    public const string Settings = "settings";

    // Toggles / visibility / security
    public const string Eye = "eye";
    public const string EyeOff = "eye-off";
    public const string Lock = "lock";
    public const string Unlock = "unlock";

    // People
    public const string User = "user";
    public const string Users = "users";

    // Menus
    public const string Menu = "menu";
    public const string MoreHorizontal = "more-horizontal";
    public const string MoreVertical = "more-vertical";

    // Symbols
    public const string Bell = "bell";
    public const string Heart = "heart";
    public const string Star = "star";
    public const string Sun = "sun";
    public const string Moon = "moon";
}
