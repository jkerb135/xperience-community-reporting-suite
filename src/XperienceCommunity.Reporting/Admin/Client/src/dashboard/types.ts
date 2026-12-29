import type { FilterValues } from "./range.ts";

/** The period each point of a chart over time stands for. */
export type Grain = "Day" | "Week" | "Month";

/** How a value shows: a number, a fraction as a percentage, seconds as a duration, an amount in a currency, or text. */
export interface ReportFormat {
  readonly kind: "Number" | "Percent" | "Duration" | "Currency" | "Text";
  readonly currencyCode?: string | null;
}

/** A tile's view as the dashboard needs it for footnotes; null for widgets and unreadable views. */
export interface TileView {
  readonly kind: "Number" | "Line" | "Bar" | "Column" | "Donut" | "Map" | "Table" | "Rows";
  readonly grain: Grain;
  readonly topN: number;
  readonly other: boolean;
  readonly groupBy: string | null;
}

/** A tile on the dashboard: its place in grid cells, its minimum size and what it reads. */
export interface DashboardTile {
  readonly id: number;
  readonly title: string;
  /** Plain text shown under the title; null for none. */
  readonly description: string | null;
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
  readonly minWidth: number;
  readonly minHeight: number;
  /** Identifiers of the dashboard filters that reach the tile: it reads them and doesn't ignore them or use values of its own. */
  readonly filters: readonly string[];
  /** The filters the tile always uses the same values of, with what it says about each. */
  readonly fixedFilters: readonly { readonly identifier: string; readonly text: string }[];
  readonly filteredByDate: boolean;
  /** Whether it shows the same whatever the range and filters are, so it doesn't name those it ignores. */
  readonly isStatic: boolean;
  /** The data source's or widget's display name; null when it's no longer registered. */
  readonly componentName: string | null;
  readonly view: TileView | null;
  /** Changes with the tile's settings and with the view's rules for its filters; the tile then loads again. */
  readonly version: string;
  /** The user may not see it: only edit mode shows it, as a box without data. The server sends such a tile only to editors. */
  readonly isHidden: boolean;
}

/** A dashboard filter with its choices; "All" is added by the bar. */
export interface DashboardFilter {
  readonly identifier: string;
  readonly displayName: string;
  readonly options: readonly FilterOption[];
  /** What the view shown does with it; null when it is open. */
  readonly rule: {
    readonly isLocked: boolean;
    readonly values: readonly FilterOption[];
    /** The dashboard opens with the values, not the view, so they are the same on every view without a rule for the filter. */
    readonly isOfDashboard: boolean;
  } | null;
  /** The dashboard opens with values of it, also when the view shown has a rule of its own. */
  readonly hasDashboardValues: boolean;
  /** Nobody can filter the dashboard by it, so only a lock has an effect; only listed where the rules of a view are set, or under a lock. */
  readonly isHidden: boolean;
  /** The dashboard doesn't have it, so only selecting a chart item sets it; it comes without choices. */
  readonly byItemOnly: boolean;
}

/** A filter a dashboard has or can have. */
export interface ManagedFilter {
  readonly identifier: string;
  readonly displayName: string;
  /** The tiles whose data changes with it. */
  readonly usedBy: readonly { readonly id: number; readonly title: string }[];
}

/** The ListFilters command's answer: the dashboard's filters with the user's changes. */
export interface ManagedFilterList {
  /** Every filter it has or can have; those that tiles use come first. */
  readonly filters: readonly ManagedFilter[];
  /** The identifiers of those it has, in their order. */
  readonly chosen: readonly string[];
  /** Whether selecting any chart item filters the dashboard. */
  readonly byAnyItem: boolean;
  readonly tileCount: number;
  /** The values the dashboard opens with, by filter identifier; a filter without any opens at "All". */
  readonly values: FilterValues;
}

/** The ListFilterValues command's answer. */
export interface FilterValueList {
  /** The filter with its choices; null when the dashboard can't have it. */
  readonly filter: DashboardFilter | null;
}

/** One value of a filter. */
export interface FilterOption {
  readonly value: string;
  readonly label: string;
}

/** What a view does with a filter that isn't open: opens with values, shows only them, doesn't have the filter, or opens with all values although the dashboard opens with some. */
export type ViewFilterMode = "Preset" | "Locked" | "Excluded" | "All";

/** A view's rules by filter identifier. A filter without one is open; only one the view leaves out, or opens with all values, has none here. */
export type ViewFilters = Readonly<Record<string, { readonly mode: ViewFilterMode; readonly values: readonly string[] }>>;

/** The ListViewFilters command's answer: a view's rules with the user's changes. */
export interface ViewFilterList {
  /** The filters it can have rules for. */
  readonly filters: readonly DashboardFilter[];
  /** The identifiers of those the dashboard has. */
  readonly ofDashboard: readonly string[];
  readonly rules: ViewFilters;
}

/** The current day on the server. */
export interface ServerDay {
  /** The day, "yyyy-MM-dd". */
  readonly today: string;
  /** How many seconds it lasts from when the server answered. */
  readonly secondsLeft: number;
}

/** What the server passes to the Dashboard template. */
export interface DashboardProperties {
  readonly dashboardId: number;
  readonly name: string;
  readonly defaultRangeDays: number;
  readonly maxRangeDays: number;
  /** Today on the server, and how long it lasts. */
  readonly day: ServerDay;
  readonly canUpdate: boolean;
  /** Whether the user can export the tiles they see. */
  readonly canExport: boolean;
  readonly tiles: readonly DashboardTile[];
  readonly filters: readonly DashboardFilter[];
  /** The views the user can choose, in their order. */
  readonly views: readonly DashboardView[];
  /** The view shown; 0 for the whole dashboard. */
  readonly viewId: number;
  /** The whole dashboard as the user can choose it; null when they can only see views. */
  readonly whole: DashboardView | null;
  /** How many filters the dashboard has, whether a tile uses them or not; 0 for a user who can't edit it. */
  readonly filterCount: number;
  /** Whether the user can choose who can see the dashboard and its views. */
  readonly canManageAccess: boolean;
  /** The dashboard with the user's unsaved changes; null when they have none. */
  readonly draft: TileList | null;
}

/** The dashboard as stored now, saved or with the user's unsaved changes. */
export interface TileList {
  readonly tiles: readonly DashboardTile[];
  readonly filters: readonly DashboardFilter[];
  /** When the user last made a change that isn't saved, as an ISO date; null without unsaved changes. */
  readonly draftSince: string | null;
  /** The views the user can choose, in their order. */
  readonly views: readonly DashboardView[];
  /** The view shown; 0 for the whole dashboard. */
  readonly viewId: number;
  /** The whole dashboard as the user can choose it; null when they can only see views. */
  readonly whole: DashboardView | null;
  /** How many filters the dashboard has, whether a tile uses them or not; 0 for a user who can't edit it. */
  readonly filterCount: number;
}

/** A selection of the dashboard's tiles in an arrangement of its own, or the whole dashboard. */
export interface DashboardView {
  /** 0 for the whole dashboard; negative for a view that isn't saved yet. */
  readonly id: number;
  readonly name: string;
  /** Null for the whole dashboard, and for a user who can't edit it. */
  readonly tileIds: readonly number[] | null;
  /** Whether only the roles and users can see it; null, as they are, for a user who can't choose people. */
  readonly isRestricted: boolean | null;
  readonly roleIds: readonly number[] | null;
  readonly userIds: readonly number[] | null;
  /** Whether anyone but administrators can see it. */
  readonly hasPeople: boolean;
  /** Null for the whole dashboard, and for a user who can't edit it. */
  readonly filters: ViewFilters | null;
}

/** Who can be chosen to see the dashboard or a view. */
export interface ViewPeople {
  readonly roles: readonly { readonly id: number; readonly name: string }[];
  readonly users: readonly { readonly id: number; readonly name: string }[];
}

/** The SaveView command's answer. */
export interface SaveViewResult {
  /** 0 when refused. */
  readonly viewId: number;
  readonly message: string | null;
}

/** The SaveDraft command's answer. */
export interface SaveDraftResult {
  readonly saved: boolean;
  /** Somebody else saved the dashboard since the changes began; the user can choose to replace that. */
  readonly isConflict: boolean;
  readonly message: string | null;
}

/** What a number is compared with: what its `previousValue` is. */
export type Comparison = "None" | "PreviousPeriod" | "LastYear" | "Target";

/** How the parts of split bars or columns stand together. */
export type Arrangement = "Clustered" | "Stacked" | "Stacked100";

/** The result of a loaded tile, by shape. */
export type ReportResult =
  | { readonly shape: "kpi"; readonly value: number; readonly previousValue: number | null; readonly comparison: Comparison; readonly format: ReportFormat; readonly lowerIsBetter?: boolean; readonly recordsKey?: string | null }
  | { readonly shape: "series"; readonly series: readonly { readonly name: string; readonly points: readonly { readonly day: string; readonly value: number }[]; readonly filterValue?: string | null; readonly recordsKey?: string | null; readonly isOther?: boolean }[]; readonly format: ReportFormat; readonly grain: Grain; readonly filter?: string | null }
  | {
    readonly shape: "breakdown";
    readonly rows: readonly { readonly label: string; readonly value: number; readonly filterValue?: string | null; readonly recordsKey?: string | null; readonly isOther?: boolean; readonly countryCode?: string | null; readonly day?: string | null }[];
    readonly format: ReportFormat;
    readonly display: "Bar" | "Column" | "Donut" | "Map" | "Funnel";
    /** The period a row with a day stands for. */
    readonly grain: Grain;
    /** What a donut's slices are shares of; null when its values don't add up, and for other charts. */
    readonly total?: number | null;
    readonly filter?: string | null;
  }
  | {
    readonly shape: "grouped";
    readonly categories: readonly { readonly label: string; readonly filterValue?: string | null; readonly day?: string | null; readonly isOther?: boolean }[];
    /** Each has one value per category, null where it has none, and one records key per category. */
    readonly parts: readonly { readonly name: string; readonly values: readonly (number | null)[]; readonly filterValue?: string | null; readonly recordsKeys?: readonly (string | null)[] | null; readonly isOther?: boolean }[];
    readonly format: ReportFormat;
    readonly arrangement: Arrangement;
    readonly display: "Bar" | "Column";
    /** The period a category with a day stands for. */
    readonly grain: Grain;
    /** The filter of the categories. */
    readonly filter?: string | null;
    /** The filter of the parts. */
    readonly partFilter?: string | null;
  }
  | { readonly shape: "table"; readonly columns: readonly { readonly header: string; readonly format: ReportFormat }[]; readonly rows: readonly (readonly Cell[])[] }
  | { readonly shape: "text"; readonly text: string }
  | { readonly shape: "empty"; readonly message: string; readonly dependsOnRange: boolean; readonly hint?: string | null };

/** A cell of a table: text, a number, a moment in UTC, a day without a time ("yyyy-MM-dd"), or null for none. */
export type Cell = string | number | { readonly time: string } | { readonly day: string } | null;

/** The state the server gives a tile load. */
export type TileState = "Loaded" | "NotFound" | "Unregistered" | "NotAvailable" | "InvalidRequest" | "NeedsConfiguration" | "Error";

/** The people who can open the dashboard but miss some access. */
export interface MissingAccessResult {
  /** Those who can't see some of its tiles. */
  readonly hiddenTiles: MissingAccessPeople;
  /** Those who see totals of workspaces or channels they can't view. */
  readonly totals: MissingAccessPeople;
}

/** People who miss the same kind of access. */
export interface MissingAccessPeople {
  readonly userCount: number;
  /** Who they are and what they miss; null when the current user may not know. */
  readonly users: readonly {
    readonly name: string;
    readonly tiles: readonly { readonly title: string; readonly missing: string | null }[];
  }[] | null;
}

/** The LoadTile command's answer; the result is JSON so its shape survives the admin's serializer. */
export interface LoadTileResult {
  readonly state: TileState;
  readonly message: string | null;
  readonly componentIdentifier: string | null;
  readonly result: string | null;
  /** Whether the rows of a Rows tile leave out those the user may not see. */
  readonly isFiltered: boolean;
  /** Whether the numbers leave out the site's test traffic. */
  readonly leavesOutTestTraffic: boolean;
}

/** The ListRecords command's answer: a table as JSON, or why there is none. */
export interface ListRecordsResult {
  readonly message: string | null;
  readonly result: string | null;
  /** Whether there are more records than the table holds. */
  readonly hasMore: boolean;
  /** Whether some may be left out because the user may not see them. */
  readonly isFiltered: boolean;
  /** How many the user may see, also those past the end of the table; null or missing when none are left out or they couldn't be counted. */
  readonly visibleCount?: number | null;
  /** How many the user may not see; null or missing like visibleCount. */
  readonly hiddenCount?: number | null;
}

/** The ExportTile command's answer; both null when the export was refused. */
export interface ExportTileResult {
  readonly fileName: string | null;
  readonly content: string | null;
}

/** A card of the Add tile dialog. */
export interface PickerItem {
  readonly identifier: string;
  readonly name: string;
  readonly description: string | null;
  readonly icon: string | null;
  /** The heading of a ready-made tile; null for a data source or widget. */
  readonly group: string | null;
  readonly isWidget: boolean;
  /** Its tiles' default and least size, in grid cells. */
  readonly width: number;
  readonly height: number;
  readonly minWidth: number;
  readonly minHeight: number;
}

/** When a dashboard is sent by email, and filtered by what. */
interface SubscriptionChoice {
  /** Daily, Weekly or Monthly. */
  readonly frequency: string;
  /** The day of a weekly email, 0 for Sunday. */
  readonly weekday: number;
  /** The hour on the server, 0 to 23. */
  readonly hour: number;
  /** The chosen values by filter identifier; "All" is left out. */
  readonly filters: Readonly<Record<string, readonly string[]>>;
}

/** What the panel sends to add subscriptions or change one. */
export interface SubscriptionRequest extends SubscriptionChoice {
  /** The IDs of the users who get it. */
  readonly recipients: readonly number[];
  /** Whether subscriptions are added; false changes the one there is. */
  readonly isNew: boolean;
}

/** A subscription of the list. */
export interface SubscriptionRow extends SubscriptionChoice {
  readonly userId: number;
  readonly name: string;
  readonly isMe: boolean;
  /** Who added it; null when they subscribed themselves. */
  readonly addedBy: string | null;
  /** Why they get no email at the moment; null when they do. */
  readonly problem: string | null;
}

/** What the Subscriptions page shows. */
export interface SubscriptionList {
  /** Whether this site sends dashboards by email. */
  readonly isOn: boolean;
  /** Whether the user may manage the subscriptions of others. */
  readonly canManage: boolean;
  /** The signed-in user. */
  readonly userId: number;
  /** Their address; null or empty for none. */
  readonly email: string | null;
  /** The time on the server, as text. */
  readonly serverTime: string;
  /** The subscriptions the user may see, their own first. */
  readonly rows: readonly SubscriptionRow[];
  /** The others who can get this dashboard; none without the permission to manage. */
  readonly people: readonly { readonly userId: number; readonly name: string }[];
  readonly filters: readonly DashboardFilter[];
}

/** The answer of a command that changes the dashboard. */
export interface ChangeResult {
  readonly saved: boolean;
  readonly message: string | null;
}
