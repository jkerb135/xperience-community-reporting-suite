using System.Globalization;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Results;

namespace XperienceCommunity.Reporting.Admin.Dashboard;

/// <summary>The current day in the server's time zone.</summary>
/// <param name="Today">The day as yyyy-MM-dd.</param>
/// <param name="SecondsLeft">How many seconds it still lasts, rounded up.</param>
internal sealed record ServerDay(string Today, int SecondsLeft)
{
    /// <summary>Reads the clock.</summary>
    /// <param name="timeProvider">Gives the time and the server's time zone.</param>
    /// <returns>The day.</returns>
    public static ServerDay Now(TimeProvider timeProvider)
    {
        var now = timeProvider.GetLocalNow();

        // The UTC offset of the next midnight, because a day on which the clocks change isn't 24 hours long.
        var midnight = now.Date.AddDays(1).WithOffset(timeProvider.LocalTimeZone)!.Value;
        return new ServerDay(DateOnly.FromDateTime(now.Date).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (int)Math.Ceiling((midnight - now).TotalSeconds));
    }
}

/// <summary>What the dashboard template needs to draw the page.</summary>
internal sealed class DashboardClientProperties : TemplateClientProperties
{
    /// <summary>Gets or sets the dashboard's ID; keys the page's remembered range and filters.</summary>
    public int DashboardId { get; set; }

    /// <summary>Gets or sets the dashboard's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the number of days the dashboard opens with.</summary>
    public int DefaultRangeDays { get; set; }

    /// <summary>Gets or sets the longest range a user may pick, in days.</summary>
    public int MaxRangeDays { get; set; }

    /// <summary>Gets or sets the current day on the server; no range may end later.</summary>
    public ServerDay Day { get; set; } = new(string.Empty, 0);

    /// <summary>Gets or sets whether the user may edit the dashboard.</summary>
    public bool CanUpdate { get; set; }

    /// <summary>Gets or sets whether the user can export the tiles they see.</summary>
    public bool CanExport { get; set; }

    /// <summary>Gets or sets the tiles in reading order.</summary>
    public IReadOnlyList<DashboardTile> Tiles { get; set; } = [];

    /// <summary>Gets or sets the filters any tile the user sees reads, in the order the bar shows them.</summary>
    public IReadOnlyList<DashboardFilter> Filters { get; set; } = [];

    /// <summary>Gets or sets how many filters the dashboard has, whether a tile uses them or not; 0 for a user who can't edit it.</summary>
    public int FilterCount { get; set; }

    /// <summary>Gets or sets the views the user can choose, in their order.</summary>
    public IReadOnlyList<DashboardView> Views { get; set; } = [];

    /// <summary>Gets or sets the ID of the view shown; 0 for the whole dashboard.</summary>
    public int ViewId { get; set; }

    /// <summary>Gets or sets the whole dashboard as the user can choose it; null when they can only see views.</summary>
    public DashboardView? Whole { get; set; }

    /// <summary>Gets or sets whether the user can choose who can see the dashboard and its views.</summary>
    public bool CanManageAccess { get; set; }

    /// <summary>Gets or sets the dashboard with the user's unsaved changes; null when they have none.</summary>
    public TileListResult? Draft { get; set; }
}

/// <summary>A tile as the dashboard template draws it, without its data.</summary>
/// <param name="Id">The tile's ID.</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The plain text shown under the title; null for none.</param>
/// <param name="X">The first column, from 0.</param>
/// <param name="Y">The first row, from 0.</param>
/// <param name="Width">The width in columns.</param>
/// <param name="Height">The height in rows.</param>
/// <param name="MinWidth">The smallest width in columns.</param>
/// <param name="MinHeight">The smallest height in rows.</param>
/// <param name="Filters">The identifiers of the filters that reach it: those it reads, less those it ignores or has fixed values for.</param>
/// <param name="FixedFilters">What it says about each filter it has fixed values for; empty for a hidden tile.</param>
/// <param name="FilteredByDate">False for a data source without a time dimension, which ignores the range.</param>
/// <param name="IsStatic">Whether it shows the same whatever the range and filters are.</param>
/// <param name="ComponentName">The display name of its data source or widget; null when that is no longer registered.</param>
/// <param name="View">What its footnotes say about its view; null for a widget or a tile not configured.</param>
/// <param name="Version">Changes with the tile's settings, and with the view's rules for the filters it reads: then its data has to load again.</param>
/// <param name="IsHidden">True for a tile only the user's edit mode shows, because they may not see its data.</param>
internal sealed record DashboardTile(int Id, string Title, string? Description, int X, int Y, int Width, int Height, int MinWidth, int MinHeight,
    IReadOnlyList<string> Filters, IReadOnlyList<DashboardFixedFilter> FixedFilters, bool FilteredByDate, bool IsStatic, string? ComponentName, DashboardTileView? View, string Version, bool IsHidden);

/// <summary>A filter a tile always uses the same values of.</summary>
/// <param name="Identifier">The filter's identifier.</param>
/// <param name="Text">What the tile says about it, with the values the user may see.</param>
internal sealed record DashboardFixedFilter(string Identifier, string Text);

/// <summary>The parts of a tile's view its footnotes mention.</summary>
/// <param name="Kind">The view: Number, Line, Bar, Column, Donut, Map, Table or Rows.</param>
/// <param name="Grain">The time grain: Day, Week or Month.</param>
/// <param name="TopN">The most groups or rows shown.</param>
/// <param name="Other">Whether the rest of the groups are folded into "Other".</param>
/// <param name="GroupBy">The display name of the field a Bar, Column, Donut or Map groups by; null otherwise.</param>
internal sealed record DashboardTileView(string Kind, string Grain, int TopN, bool Other, string? GroupBy);

/// <summary>A filter of the bar with its choices.</summary>
/// <param name="Identifier">The filter's identifier.</param>
/// <param name="DisplayName">Its label.</param>
/// <param name="Options">Its choices, without "All".</param>
/// <param name="Rule">What the view shown, or the dashboard, sets for it; null when it opens at "All".</param>
/// <param name="IsHidden">Whether nobody can filter the dashboard by it, so that only a lock has an effect.</param>
/// <param name="ByItemOnly">Whether the dashboard doesn't have it, so that only selecting a chart item sets it; it then comes without choices.</param>
/// <param name="HasDashboardValues">Whether the dashboard opens with values of it, also when the view shown has a rule of its own.</param>
internal sealed record DashboardFilter(string Identifier, string DisplayName, IReadOnlyList<ReportFilterOption> Options, DashboardFilterRule? Rule = null, bool IsHidden = false,
    bool ByItemOnly = false, bool HasDashboardValues = false);

/// <summary>What the view shown, or the dashboard, sets for a filter.</summary>
/// <param name="IsLocked">True when nobody can choose other values in the view; false when it only opens with these.</param>
/// <param name="Values">The values the user may see, with their labels; empty when they may see none.</param>
/// <param name="IsOfDashboard">Whether the dashboard opens with the values, so they are the same on every view without a rule for the filter.</param>
internal sealed record DashboardFilterRule(bool IsLocked, IReadOnlyList<ReportFilterOption> Values, bool IsOfDashboard);

/// <summary>A view's rule for a filter, as the panel changes it.</summary>
internal sealed class ViewFilterArguments
{
    /// <summary>Gets or sets what the view does with the filter: the name of a <see cref="Loading.ViewFilterMode"/>.</summary>
    public string? Mode { get; set; }

    /// <summary>Gets or sets the filter's values; none when the view leaves it out or opens with all of them.</summary>
    public List<string> Values { get; set; } = [];
}

/// <summary>The filters a view can have rules for, and those it has, as an editor is changing them.</summary>
/// <param name="Filters">The filters any tile of the dashboard reads or the view has a rule for, also those the dashboard doesn't have.</param>
/// <param name="OfDashboard">The identifiers of those the dashboard has.</param>
/// <param name="Rules">The view's rules by identifier; a filter without one is open.</param>
internal sealed record ViewFilterList(IReadOnlyList<DashboardFilter> Filters, IReadOnlyList<string> OfDashboard, IReadOnlyDictionary<string, ViewFilterArguments> Rules);

/// <summary>The filters of a dashboard as an editor is changing them.</summary>
/// <param name="Filters">Every filter it has or can have.</param>
/// <param name="Chosen">The identifiers of those it has, in their order.</param>
/// <param name="ByAnyItem">Whether selecting any chart item filters the dashboard.</param>
/// <param name="TileCount">How many tiles the dashboard has.</param>
/// <param name="Values">The values the dashboard opens with, by the identifier of a filter it has.</param>
internal sealed record ManagedFilterList(IReadOnlyList<ManagedFilter> Filters, IReadOnlyList<string> Chosen, bool ByAnyItem, int TileCount,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Values);

/// <summary>A filter a dashboard has or can have.</summary>
/// <param name="Identifier">The filter's identifier.</param>
/// <param name="DisplayName">Its name.</param>
/// <param name="UsedBy">The tiles whose data changes with it.</param>
internal sealed record ManagedFilter(string Identifier, string DisplayName, IReadOnlyList<ManagedFilterTile> UsedBy);

/// <summary>A tile that uses a filter.</summary>
/// <param name="Id">The tile's ID; negative for one that isn't saved yet.</param>
/// <param name="Title">Its title.</param>
internal sealed record ManagedFilterTile(int Id, string Title);

/// <summary>The filters an editor chose for a dashboard.</summary>
internal sealed class SaveFiltersArguments
{
    /// <summary>Gets or sets the identifiers of the filters, in their order.</summary>
    public string[] Filters { get; set; } = [];

    /// <summary>Gets or sets whether selecting any chart item filters the dashboard.</summary>
    public bool ByAnyItem { get; set; }

    /// <summary>Gets or sets the values the dashboard opens with, by filter identifier; a filter without values opens at "All". Null keeps those there are.</summary>
    public Dictionary<string, string[]>? Values { get; set; }
}

/// <summary>A filter with the values the dashboard can open with.</summary>
/// <param name="Filter">The filter; null when the dashboard can't have it.</param>
internal sealed record FilterValueList(DashboardFilter? Filter);

/// <summary>Names a filter.</summary>
internal sealed class FilterArguments
{
    /// <summary>Gets or sets the filter's identifier.</summary>
    public string Filter { get; set; } = string.Empty;
}

/// <summary>A ready-made tile, data source or widget the picker offers.</summary>
/// <param name="Identifier">Its identifier.</param>
/// <param name="Name">Its name for the site's contact model.</param>
/// <param name="Description">Its description, or null.</param>
/// <param name="Icon">Its Kentico icon name, or null.</param>
/// <param name="Group">The heading of a ready-made tile; null for a data source or widget.</param>
/// <param name="IsWidget">True for a custom widget; false for a data source or ready-made tile.</param>
/// <param name="Width">The default width of its tiles, in columns.</param>
/// <param name="Height">The default height of its tiles, in rows.</param>
/// <param name="MinWidth">The least columns a tile of it may span.</param>
/// <param name="MinHeight">The least rows a tile of it may span.</param>
internal sealed record PickerItem(string Identifier, string Name, string? Description, string? Icon, string? Group, bool IsWidget, int Width, int Height, int MinWidth, int MinHeight);

/// <summary>What the user may add.</summary>
/// <param name="Items">The ready-made tiles in their own order, then the widgets and the data sources, each by name.</param>
internal sealed record PickerResult(IReadOnlyList<PickerItem> Items);

/// <summary>The dashboard as stored now, saved or with the user's unsaved changes.</summary>
/// <param name="Tiles">The tiles in reading order.</param>
/// <param name="Filters">The filters any tile the user sees reads.</param>
/// <param name="DraftSince">When the user last made a change that isn't saved, as a round-trip timestamp; null without unsaved changes.</param>
/// <param name="Views">The views the user can choose, in their order.</param>
/// <param name="ViewId">The ID of the view shown; 0 for the whole dashboard.</param>
/// <param name="Whole">The whole dashboard as the user can choose it; null when they can only see views.</param>
/// <param name="FilterCount">How many filters the dashboard has, whether a tile uses them or not; 0 for a user who can't edit it.</param>
internal sealed record TileListResult(IReadOnlyList<DashboardTile> Tiles, IReadOnlyList<DashboardFilter> Filters, string? DraftSince,
    IReadOnlyList<DashboardView> Views, int ViewId, DashboardView? Whole, int FilterCount);

/// <summary>A view, or the whole dashboard, as the page offers it.</summary>
/// <param name="Id">The view's ID; 0 for the whole dashboard.</param>
/// <param name="Name">Its name.</param>
/// <param name="TileIds">The IDs of its tiles; null for the whole dashboard, and for a user who can't edit it.</param>
/// <param name="IsRestricted">Whether only the roles and users can see it; null for a user who can't choose people.</param>
/// <param name="RoleIds">The IDs of the roles that can see it; null for a user who can't choose people.</param>
/// <param name="UserIds">The IDs of the users who can see it; null for a user who can't choose people.</param>
/// <param name="HasPeople">Whether anyone but administrators can see it.</param>
/// <param name="Filters">Its rules by filter identifier; null for the whole dashboard, and for a user who can't edit it.</param>
internal sealed record DashboardView(int Id, string Name, IReadOnlyList<int>? TileIds, bool? IsRestricted, IReadOnlyList<int>? RoleIds, IReadOnlyList<int>? UserIds, bool HasPeople,
    IReadOnlyDictionary<string, ViewFilterArguments>? Filters);

/// <summary>A role or user who can be chosen to see a dashboard or view.</summary>
/// <param name="Id">The ID.</param>
/// <param name="Name">The name to show.</param>
internal sealed record ViewPerson(int Id, string Name);

/// <summary>Who can be chosen to see a dashboard or view.</summary>
/// <param name="Roles">The roles.</param>
/// <param name="Users">The users.</param>
internal sealed record ViewPeople(IReadOnlyList<ViewPerson> Roles, IReadOnlyList<ViewPerson> Users);

/// <summary>Names a view.</summary>
internal class ViewArguments
{
    /// <summary>Gets or sets the view's ID; 0 for the whole dashboard, or for a new view.</summary>
    public int ViewId { get; set; }
}

/// <summary>Asks to add a view or change one. What is null stays as it is. Who can see it can be chosen only until it is saved.</summary>
internal sealed class SaveViewArguments : ViewArguments
{
    /// <summary>Gets or sets the name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the IDs of the tiles to show.</summary>
    public List<int>? TileIds { get; set; }

    /// <summary>Gets or sets whether only the roles and users can see it, besides administrators.</summary>
    public bool? IsRestricted { get; set; }

    /// <summary>Gets or sets the IDs of the roles that can see it.</summary>
    public List<int>? RoleIds { get; set; }

    /// <summary>Gets or sets the IDs of the users who can see it.</summary>
    public List<int>? UserIds { get; set; }

    /// <summary>Gets or sets its rules by filter identifier; a filter that is missing is open.</summary>
    public Dictionary<string, ViewFilterArguments>? Filters { get; set; }

    /// <summary>Gets or sets the ID of the view a new view takes its rules from, whose values are accepted also when the user isn't offered them; 0 for none.</summary>
    public int StartedFrom { get; set; }

    /// <summary>Gets or sets its place among the views, from 0.</summary>
    public int? Position { get; set; }
}

/// <summary>Whether a view was saved.</summary>
/// <param name="ViewId">The view's ID; 0 when refused.</param>
/// <param name="Message">Why it was refused; null when saved.</param>
internal sealed record SaveViewResult(int ViewId, string? Message);

/// <summary>Asks about the dashboard as saved, or as the user is editing it.</summary>
internal class DraftArguments
{
    /// <summary>Gets or sets the view's ID, 0 for the whole dashboard; null for what the user starts on.</summary>
    public int? ViewId { get; set; }

    /// <summary>Gets or sets whether the user's unsaved changes count.</summary>
    public bool Draft { get; set; }
}

/// <summary>Asks to save the user's changes.</summary>
internal sealed class SaveDraftArguments
{
    /// <summary>Gets or sets whether to replace what somebody else saved since the changes began.</summary>
    public bool ReplaceOthers { get; set; }
}

/// <summary>Whether the user's changes were saved.</summary>
/// <param name="Saved">True when saved.</param>
/// <param name="IsConflict">True when they weren't because somebody else saved the dashboard since; the user can choose to replace that.</param>
/// <param name="Message">Why they weren't saved; null when saved.</param>
internal sealed record SaveDraftResult(bool Saved, bool IsConflict, string? Message);

/// <summary>Asks for one tile's data.</summary>
internal class LoadTileArguments : DraftArguments
{
    /// <summary>Gets or sets the tile's ID.</summary>
    public int TileId { get; set; }

    /// <summary>Gets or sets the first day of the range, yyyy-MM-dd.</summary>
    public string? From { get; set; }

    /// <summary>Gets or sets the last day of the range, yyyy-MM-dd.</summary>
    public string? To { get; set; }

    /// <summary>Gets or sets the chosen values by filter identifier; an empty list is "All", and a filter that is missing is as the view sets it.</summary>
    public Dictionary<string, IReadOnlyList<string>> Filters { get; set; } = [];
}

/// <summary>Asks for one tile's data as a file.</summary>
internal sealed class ExportTileArguments : LoadTileArguments
{
    /// <summary>Gets or sets the IANA identifier of the browser's time zone, for example "Europe/Prague"; without a known one, times are in the server's.</summary>
    public string? TimeZone { get; set; }
}

/// <summary>What a tile shows: its state and, when loaded, its data.</summary>
/// <param name="State">The tile state's name.</param>
/// <param name="Message">A message for the state, or null.</param>
/// <param name="ComponentIdentifier">The identifier of a data source or widget no longer registered, for editors only; otherwise null.</param>
/// <param name="Result">The loaded result as JSON with a "shape" discriminator; null unless loaded.</param>
/// <param name="IsFiltered">Whether the rows of a Rows tile leave out those the person may not see.</param>
/// <param name="LeavesOutTestTraffic">Whether the numbers leave out the site's test traffic.</param>
internal sealed record LoadTileResult(string State, string? Message, string? ComponentIdentifier, string? Result, bool IsFiltered = false, bool LeavesOutTestTraffic = false);

/// <summary>Asks for the records behind something a tile shows.</summary>
internal sealed class ListRecordsArguments : LoadTileArguments
{
    /// <summary>Gets or sets the key the tile's result has for the number, bar, slice, country or line. For a point of a line, the range is the point's period.</summary>
    public string RecordsKey { get; set; } = string.Empty;
}

/// <summary>The records behind something a tile shows.</summary>
/// <param name="Message">Why there are none to show; null when there are.</param>
/// <param name="Result">The records as a table's JSON; null when there are none to show.</param>
/// <param name="HasMore">Whether there are more than the table holds.</param>
/// <param name="IsFiltered">Whether some may be left out because the person may not see them, also when there are none to show.</param>
/// <param name="VisibleCount">How many the person may see, also those past the end of the table; null when nothing is left out or they couldn't be counted.</param>
/// <param name="HiddenCount">How many the person may not see; null like <paramref name="VisibleCount"/>.</param>
internal sealed record ListRecordsResult(string? Message, string? Result, bool HasMore, bool IsFiltered = false, int? VisibleCount = null, int? HiddenCount = null);

/// <summary>A tile's exported file.</summary>
/// <param name="FileName">The file's name; null when the export was refused.</param>
/// <param name="Content">The file's text; null when the export was refused.</param>
internal sealed record ExportTileResult(string? FileName, string? Content);

/// <summary>Asks to replace the dashboard's layout.</summary>
internal sealed class SaveLayoutArguments : ViewArguments
{
    /// <summary>Gets or sets every tile's place.</summary>
    public List<TilePlace> Tiles { get; set; } = [];

    /// <summary>Gets or sets every tile's place before the change, as the client last knew it; the save is refused when it is no longer stored.</summary>
    public List<TilePlace> Previous { get; set; } = [];
}

/// <summary>One tile's place on the grid.</summary>
internal sealed class TilePlace
{
    /// <summary>Gets or sets the tile's ID.</summary>
    public int TileId { get; set; }

    /// <summary>Gets or sets the first column, from 0.</summary>
    public int X { get; set; }

    /// <summary>Gets or sets the first row, from 0.</summary>
    public int Y { get; set; }

    /// <summary>Gets or sets the width in columns.</summary>
    public int Width { get; set; }

    /// <summary>Gets or sets the height in rows.</summary>
    public int Height { get; set; }
}

/// <summary>Asks to add a tile.</summary>
internal sealed class AddTileArguments
{
    /// <summary>Gets or sets the identifier of the data source or widget to add, or of the ready-made tile.</summary>
    public string? Identifier { get; set; }

    /// <summary>Gets or sets whether the identifier names a ready-made tile.</summary>
    public bool ReadyMade { get; set; }

    /// <summary>Gets or sets the place for the new tile, whose tile ID is ignored; null for the first free spot.</summary>
    public TilePlace? Place { get; set; }
}

/// <summary>The added tile, or why it wasn't added.</summary>
/// <param name="Tile">The new tile; null when refused.</param>
/// <param name="Message">Why it was refused; null when added.</param>
internal sealed record AddTileResult(DashboardTile? Tile, string? Message);

/// <summary>Asks to remove a tile.</summary>
internal sealed class RemoveTileArguments
{
    /// <summary>Gets or sets the tile's ID.</summary>
    public int TileId { get; set; }
}

/// <summary>Whether a change was saved.</summary>
/// <param name="Saved">True when saved.</param>
/// <param name="Message">Why it was refused; null when saved.</param>
internal sealed record ChangeResult(bool Saved, string? Message);

/// <summary>The people who can open the dashboard but miss some access: to a tile, or to the data behind the totals they see.</summary>
/// <param name="HiddenTiles">Those who can't see some of its tiles.</param>
/// <param name="Totals">Those who see totals of workspaces or channels they can't view.</param>
internal sealed record MissingAccessResult(MissingAccessPeople HiddenTiles, MissingAccessPeople Totals)
{
    /// <summary>Gets the answer that shows nothing.</summary>
    public static MissingAccessResult None { get; } = new(new(0, null), new(0, null));
}

/// <summary>People who miss the same kind of access.</summary>
/// <param name="UserCount">How many they are.</param>
/// <param name="Users">Who they are, by name; null when the current user may not know.</param>
internal sealed record MissingAccessPeople(int UserCount, IReadOnlyList<MissingAccessUser>? Users);

/// <summary>A user who misses access.</summary>
/// <param name="Name">The user's name.</param>
/// <param name="Tiles">The tiles, in reading order.</param>
internal sealed record MissingAccessUser(string Name, IReadOnlyList<MissingAccessTile> Tiles);

/// <summary>A tile a user misses access to.</summary>
/// <param name="Title">The tile's title.</param>
/// <param name="Missing">The permission without which the tile is hidden from the user; null for a tile they see, whose data they can't view all of.</param>
internal sealed record MissingAccessTile(string Title, string? Missing);
