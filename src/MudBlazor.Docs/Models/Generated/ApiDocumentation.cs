// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.Docs.Models;

/// <summary>
/// Represents a set of XML documentation for MudBlazor types.
/// </summary>
public static partial class ApiDocumentation
{
    /// <summary>
    /// The generated documentation for events.
    /// </summary>
    /// <remarks>
    /// Reading this builds the members of every type, because it can be enumerated.
    /// Prefer the lookups below, which build only the type that declares the member being looked for.
    /// </remarks>
    public static Dictionary<string, DocumentedEvent> Events
    {
        get
        {
            ApiDocumentationMembers.EnsureAll();
            return ApiDocumentationMembers.EventsInternal;
        }
    }

    /// <summary>
    /// The generated documentation for fields.
    /// </summary>
    /// <remarks>
    /// Reading this builds the members of every type, because it can be enumerated.
    /// Prefer the lookups below, which build only the type that declares the member being looked for.
    /// </remarks>
    public static Dictionary<string, DocumentedField> Fields
    {
        get
        {
            ApiDocumentationMembers.EnsureAll();
            return ApiDocumentationMembers.FieldsInternal;
        }
    }

    /// <summary>
    /// The generated documentation for types.
    /// </summary>
    public static Dictionary<string, DocumentedType> Types { get; private set; } = [];

    /// <summary>
    /// The generated documentation for properties.
    /// </summary>
    /// <remarks>
    /// Reading this builds the members of every type, because it can be enumerated.
    /// Prefer the lookups below, which build only the type that declares the member being looked for.
    /// </remarks>
    public static Dictionary<string, DocumentedProperty> Properties
    {
        get
        {
            ApiDocumentationMembers.EnsureAll();
            return ApiDocumentationMembers.PropertiesInternal;
        }
    }

    /// <summary>
    /// The generated documentation for methods.
    /// </summary>
    /// <remarks>
    /// Reading this builds the members of every type, because it can be enumerated.
    /// Prefer the lookups below, which build only the type that declares the member being looked for.
    /// </remarks>
    public static Dictionary<string, DocumentedMethod> Methods
    {
        get
        {
            ApiDocumentationMembers.EnsureAll();
            return ApiDocumentationMembers.MethodsInternal;
        }
    }

    /// <summary>
    /// Gets an event, field, method, or property by its name.
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static DocumentedMember GetMember(string name)
    {
        // Is this an external member?
        if (!name.StartsWith("MudBlazor", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        // Is this an icon?  (We don't document those, but we show them as icons)
        if (name.StartsWith("MudBlazor.Icons", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        // An exact key match needs only the type that declares the member, so every kind is tried by key first.
        // Going through GetProperty first instead would build every type as soon as the name turned out to be a method, which is what most cross-references are.
        var match = ApiDocumentationMembers.Member(name);
        if (match != null)
        {
            return match;
        }

        // No key matched, so fall back to the searches by name, which need every type built.
        DocumentedMember result = GetProperty(name);
        result ??= GetField(name);
        result ??= GetEvent(name);
        result ??= GetMethod(name);
        return result;
    }

    /// <summary>
    /// Gets a documented type by its name.
    /// </summary>
    /// <param name="name">The name of the type to find.</param>
    public static DocumentedType GetType(string name)
    {
        // Anything to do?
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        // Is this an external member?
        if (name.Equals("System", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Microsoft", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // First, try an exact match
        if (Types.TryGetValue(name, out var match))
        {
            return match;
        }

        // Next, try with the MudBlazor namespace
        if (Types.TryGetValue("MudBlazor." + name, out match))
        {
            return match;
        }

        // Look for a component with a generic
        if (Types.TryGetValue("MudBlazor." + name + "`1", out match))
        {
            return match;
        }

        // Look for a component with two generics
        if (Types.TryGetValue("MudBlazor." + name + "`2", out match))
        {
            return match;
        }

        // Look for legacy links like "api/bar"
        if (LegacyToModernTypeNames.TryGetValue(name.ToLowerInvariant(), out var newTypeName) && Types.TryGetValue(newTypeName, out match))
        {
            return match;
        }

        // Try to match just on the name
        var looseMatch = Types.FirstOrDefault(type =>
            // Look for a match on just the name
            type.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
            // Look for a match on the name with a generic
            || type.Value.Name.Equals(name + "`1", StringComparison.OrdinalIgnoreCase)
            // Look for a match on the name with two generics
            || type.Value.Name.Equals(name + "`2", StringComparison.OrdinalIgnoreCase)
            // .. or the friendly name
            || type.Value.NameFriendly.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
        if (looseMatch != null)
        {
            return looseMatch;
        }

        // Nothing found        
        return null;
    }

    /// <summary>
    /// Yields documented types whose friendly name matches the given text.
    /// </summary>
    /// <param name="text"></param>
    public static IEnumerable<DocumentedType> FindTypesByFriendlyName(string text)
    {
        return Types.Where(type => type.Value.NameFriendly.Contains(text))
            .Select(pair => pair.Value);
    }

    /// <summary>
    /// Gets a documented property by its name.
    /// </summary>
    /// <param name="name">The name of the property to find.</param>
    public static DocumentedProperty GetProperty(string name)
    {
        // Anything to do?
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }
        // A member's key starts with the key of the type that declares it, so an exact match only needs that one type to be built.
        var match = ApiDocumentationMembers.Property(name) ?? ApiDocumentationMembers.Property("MudBlazor." + name);
        if (match != null)
        {
            return match;
        }
        // Nothing matched by key.  Fall back to a search by name, which needs every type built.
        var byName = Properties.SingleOrDefault(member => member.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return byName.Value;
    }

    /// <summary>
    /// Gets a documented property by its name.
    /// </summary>
    /// <param name="name">The name of the field to find.</param>
    public static DocumentedField GetField(string name)
    {
        // Anything to do?
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }
        // A member's key starts with the key of the type that declares it, so an exact match only needs that one type to be built.
        var match = ApiDocumentationMembers.Field(name) ?? ApiDocumentationMembers.Field("MudBlazor." + name);
        if (match != null)
        {
            return match;
        }
        // Nothing matched by key.  Fall back to a search by name, which needs every type built.
        var byName = Fields.SingleOrDefault(member => member.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return byName.Value;
    }

    /// <summary>
    /// Gets a documented method by its name.
    /// </summary>
    /// <param name="name">The name of the method to find.</param>
    public static DocumentedMethod GetMethod(string name)
    {
        // Anything to do?
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }
        // A member's key starts with the key of the type that declares it, so an exact match only needs that one type to be built.
        var match = ApiDocumentationMembers.Method(name) ?? ApiDocumentationMembers.Method("MudBlazor." + name);
        if (match != null)
        {
            return match;
        }
        // Nothing matched by key.  Fall back to a search by name, which needs every type built.
        var byName = Methods.SingleOrDefault(member => member.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return byName.Value;
    }

    /// <summary>
    /// Gets a documented event by its name.
    /// </summary>
    /// <param name="name">The name of the event to find.</param>
    public static DocumentedEvent GetEvent(string name)
    {
        // Anything to do?
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }
        // A member's key starts with the key of the type that declares it, so an exact match only needs that one type to be built.
        var match = ApiDocumentationMembers.Event(name) ?? ApiDocumentationMembers.Event("MudBlazor." + name);
        if (match != null)
        {
            return match;
        }
        // Nothing matched by key.  Fall back to a search by name, which needs every type built.
        var byName = Events.SingleOrDefault(member => member.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return byName.Value;
    }

    /// <summary>
    /// A dictionary that maps legacy api links to the new format.
    /// </summary>
    /// <remarks>
    /// This can be removed once it is decided that users are no longer using legacy API links.
    /// </remarks>
    private static readonly Dictionary<string, string> LegacyToModernTypeNames = new()
    {
        { "alert", "MudBlazor.MudAlert" },
        { "appbar", "MudBlazor.MudAppBar" },
        { "avatar", "MudBlazor.MudAvatar" },
        { "avatargroup", "MudBlazor.MudAvatarGroup" },
        { "autocomplete", "MudBlazor.MudAutocomplete`1" },
        { "badge", "MudBlazor.MudBadge" },
        { "bar", "MudBlazor.Charts.Bar`1" },
        { "barchart", "MudBlazor.Charts.Bar`1" },
        { "breadcrumbs", "MudBlazor.MudBreadcrumbs" },
        { "breakpointprovider", "MudBlazor.MudBreakpointProvider" },
        { "button", "MudBlazor.MudButton" },
        { "buttonfab", "MudBlazor.MudFab" },
        { "buttongroup", "MudBlazor.MudButtonGroup" },
        { "card", "MudBlazor.MudCard" },
        { "cardactions", "MudBlazor.MudCardActions" },
        { "cardcontent", "MudBlazor.MudCardContent" },
        { "cardheader", "MudBlazor.MudCardHeader" },
        { "cardmedia", "MudBlazor.MudCardMedia" },
        { "carousel", "MudBlazor.MudCarousel`1" },
        { "carouselitem", "MudBlazor.MudCarouselItem" },
        { "checkbox", "MudBlazor.MudCheckBox`1" },
        { "chips", "MudBlazor.MudChip`1" },
        { "chipset", "MudBlazor.MudChipSet`1" },
        { "collapse", "MudBlazor.MudCollapse" },
        { "colorpicker", "MudBlazor.MudColorPicker" },
        { "container", "MudBlazor.MudContainer" },
        { "datagrid", "MudBlazor.MudDataGrid`1" },
        { "datepicker", "MudBlazor.MudDatePicker" },
        { "daterangepicker", "MudBlazor.MudDateRangePicker" },
        { "dialog", "MudBlazor.MudDialog" },
        { "dialoginstance", "MudBlazor.MudDialogContainer" },
        { "dialogprovider", "MudBlazor.MudDialogProvider" },
        { "divider", "MudBlazor.MudDivider" },
        { "donut", "MudBlazor.Charts.Donut`1" },
        { "donutchart", "MudBlazor.Charts.Donut`1" },
        { "drawer", "MudBlazor.MudDrawer" },
        { "drawercontainer", "MudBlazor.MudDrawerContainer" },
        { "drawerheader", "MudBlazor.MudDrawerHeader" },
        { "dynamictabs", "MudBlazor.MudDynamicTabs" },
        { "element", "MudBlazor.MudElement" },
        { "expansionpanel", "MudBlazor.MudExpansionPanel" },
        { "expansionpanels", "MudBlazor.MudExpansionPanels" },
        { "field", "MudBlazor.MudField" },
        { "fileuploader", "MudBlazor.MudFileUpload`1" },
        { "focustrap", "MudBlazor.MudFocusTrap" },
        { "form", "MudBlazor.MudForm" },
        { "grid", "MudBlazor.MudGrid" },
        { "hidden", "MudBlazor.MudHidden" },
        { "highlighter", "MudBlazor.MudHighlighter" },
        { "iconbutton", "MudBlazor.MudIconButton" },
        { "icons", "MudBlazor.MudIcon" },
        { "input", "MudBlazor.MudInput`1" },
        { "inputcontrol", "MudBlazor.MudInputControl" },
        { "inputlabel", "MudBlazor.MudInputLabel" },
        { "item", "MudBlazor.MudItem" },
        { "legend", "MudBlazor.Charts.Legend`1" },
        { "line", "MudBlazor.Charts.Line`1" },
        { "linechart", "MudBlazor.Charts.Line`1" },
        { "link", "MudBlazor.MudLink" },
        { "list", "MudBlazor.MudList`1" },
        { "listitem", "MudBlazor.MudListItem`1" },
        { "listsubheader", "MudBlazor.MudListSubheader" },
        { "maincontent", "MudBlazor.MudMainContent" },
        { "menu", "MudBlazor.MudMenu" },
        { "menuitem", "MudBlazor.MudMenuItem" },
        { "messagebox", "MudBlazor.MudMessageBox" },
        { "navgroup", "MudBlazor.MudNavGroup" },
        { "navigationbar", "MudBlazor.MudNavigationBar" },
        { "navigationbaritem", "MudBlazor.MudNavigationBarItem" },
        { "navlink", "MudBlazor.MudNavLink" },
        { "navmenu", "MudBlazor.MudNavMenu" },
        { "numericfield", "MudBlazor.MudNumericField`1" },
        { "overlay", "MudBlazor.MudOverlay" },
        { "pagecontentnavigation", "MudBlazor.MudPageContentNavigation" },
        { "pagination", "MudBlazor.MudPagination" },
        { "paper", "MudBlazor.MudPaper" },
        { "pie", "MudBlazor.Charts.Pie`1" },
        { "piechart", "MudBlazor.Charts.Pie`1" },
        { "popover", "MudBlazor.MudPopover" },
        { "progress", "MudBlazor.MudProgressLinear" },
        { "radio", "MudBlazor.MudRadio`1" },
        { "radiogroup", "MudBlazor.MudRadioGroup`1" },
        { "rangeinput", "MudBlazor.MudRangeInput`1" },
        { "rating", "MudBlazor.MudRating" },
        { "ratingitem", "MudBlazor.MudRatingItem" },
        { "rtlprovider", "MudBlazor.MudRTLProvider" },
        { "scrolltotop", "MudBlazor.MudScrollToTop" },
        { "select", "MudBlazor.MudSelect`1" },
        { "selectitem", "MudBlazor.MudSelectItem`1" },
        { "simpletable", "MudBlazor.MudSimpleTable" },
        { "skeleton", "MudBlazor.MudSkeleton" },
        { "slider", "MudBlazor.MudSlider`1" },
        { "snackbar", "MudBlazor.MudSnackbarProvider" },
        { "snackbarelement", "MudBlazor.MudSnackbarElement" },
        { "sparkline", "MudBlazor.Charts.Line`1" },
        { "stackedbar", "MudBlazor.Charts.StackedBar`1" },
        { "swipearea", "MudBlazor.MudSwipeArea" },
        { "switch", "MudBlazor.MudSwitch`1" },
        { "table", "MudBlazor.MudTable`1" },
        { "tablegrouprow", "MudBlazor.MudTableGroupRow`1" },
        { "tablepager", "MudBlazor.MudTablePager" },
        { "tablesortlabel", "MudBlazor.MudTableSortLabel`1" },
        { "tabs", "MudBlazor.MudTabs" },
        { "td", "MudBlazor.MudTd" },
        { "textfield", "MudBlazor.MudTextField`1" },
        { "tfootrow", "MudBlazor.MudTFootRow" },
        { "th", "MudBlazor.MudTh" },
        { "theadrow", "MudBlazor.MudTHeadRow" },
        { "timeline", "MudBlazor.MudTimeline" },
        { "timelineitem", "MudBlazor.MudTimelineItem" },
        { "timepicker", "MudBlazor.MudTimePicker" },
        { "timeseries", "MudBlazor.Charts.TimeSeries`1" },
        { "toggleiconbutton", "MudBlazor.MudToggleIconButton" },
        { "toolbar", "MudBlazor.MudToolBar" },
        { "tooltip", "MudBlazor.MudTooltip" },
        { "tr", "MudBlazor.MudTr" },
        { "treeview", "MudBlazor.MudTreeView`1" },
        { "treeviewitem", "MudBlazor.MudTreeViewItem`1" },
        { "treeviewitemtogglebutton", "MudBlazor.MudTreeViewItemToggleButton" },
        { "typography", "MudBlazor.Typography" },
    };
}
