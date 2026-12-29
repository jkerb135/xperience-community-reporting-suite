import { forwardRef, useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent, type MouseEvent, type Ref } from "react";
import { createPortal } from "react-dom";
import { Trans } from "react-i18next";
import { useLocation, useNavigate } from "react-router-dom";
import { RoutingContentPlaceholder, usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, Callout, CalloutPlacementType, CalloutType, Dialog, Icon, MenuItem, NotificationBarAlert, NotificationBarWarning, Select, SplitButton, SplitButtonDisabledState } from "@kentico/xperience-admin-components";
import { GridLayout, noCompactor, useContainerWidth, type Layout, type LayoutItem } from "react-grid-layout";
import { AppliedFilters } from "./AppliedFilters.tsx";
import { FilterBar } from "./FilterBar.tsx";
import { ItemMenu } from "./ItemMenu.tsx";
import type { Spot } from "./links.ts";
import { canceledText, closeRows, COLUMNS, fitAround, keyAction, movedText, place, readingOrder, resizedText, sameLayout, step, type Area, type Place } from "./layout.ts";
import { missingFilters } from "./managedFilters.ts";
import { FiltersPanel } from "./FiltersPanel.tsx";
import { ManageFiltersPanel } from "./ManageFiltersPanel.tsx";
import { MissingAccess } from "./MissingAccess.tsx";
import { PickerDialog } from "./PickerDialog.tsx";
import { notLoaded, PRINT_WIDTH, printHeader, printOrder, printReady } from "./print.ts";
import { choicesFor, droppedOnOpen, ignoredFilters, presetState, rangeText, readSelected, readState, rollOver, selectLinked, stateKey, valuesInUse, withSelected, type FilterValues, type ViewState } from "./range.ts";
import { RecordsPanel, type RecordsRequest } from "./RecordsPanel.tsx";
import { PRINT_STYLES, STYLES } from "./styles.ts";
import { Tile, type TileLoad } from "./Tile.tsx";
import type { TileChoice, TileLink } from "./TileBody.tsx";
import { ViewFiltersPanel } from "./ViewFiltersPanel.tsx";
import { rulesInUse } from "./viewFilters.ts";
import { ViewPanel, type ViewStart } from "./ViewPanel.tsx";
import { culture, keyOf, text } from "./texts.ts";
import { appliedFilters } from "./choices.ts";
import type { ChangeResult, DashboardProperties, DashboardTile, DashboardView, ExportTileResult, FilterValueList, LoadTileResult, ManagedFilterList, PickerItem, ReportResult, SaveDraftResult, SaveViewResult, ServerDay, TileList, ViewFilterList, ViewFilters } from "./types.ts";

/** Below this canvas width the tiles stack in one column and can't be moved or resized. */
const NARROW = 900;
const ROW_HEIGHT = 80;
const GAP = 16;
const HINT_ID = "rp-keyboard-hint";
/** The largest box shown over free space while the pointer is there: a data source's default tile size. */
const FREE_BOX = { w: 4, h: 3, minW: 1, minH: 1 };

/**
 * A tile's place on the grid, with the minimum size of its data source or widget.
 * @param tile The tile.
 * @returns The place.
 */
const placeOf = (tile: DashboardTile): Place => ({ id: tile.id, x: tile.x, y: tile.y, w: tile.width, h: tile.height, minW: tile.minWidth, minH: tile.minHeight });

/**
 * What the LoadTile and ExportTile commands read: the tile, the view it is on, the range, and only the filters the tile reads. The server checks
 * each value again.
 * @param tile The tile.
 * @param viewId The view; 0 for the whole dashboard.
 * @param state The chosen range and filters.
 * @returns The command's arguments.
 */
const requestOf = (tile: DashboardTile, viewId: number, state: ViewState) => ({
  tileId: tile.id,
  viewId,
  from: state.from,
  to: state.to,
  filters: Object.fromEntries(tile.filters.filter((id) => state.filters[id]).map((id) => [id, state.filters[id]])),
});

/**
 * Whether a tile shows only some of its rows because of the user's permissions.
 * @param load The tile's load.
 * @returns True once such rows are loaded.
 */
const leavesOutRows = (load: TileLoad | undefined) => load?.status === "done" && load.answer.isFiltered;

/**
 * Tells whether a loaded tile leaves out the site's test traffic.
 * @param load The tile's load.
 */
const leavesOutTestTraffic = (load: TileLoad | undefined) => load?.status === "done" && load.answer.leavesOutTestTraffic;

/**
 * Has the browser save text as a file.
 * @param name The file's name.
 * @param content The file's text.
 */
const download = (name: string, content: string) => {
  const url = URL.createObjectURL(new Blob([content], { type: "text/csv;charset=utf-8" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  link.click();
  URL.revokeObjectURL(url);
};

/** The month and day of an ISO date. */
const dayOf = (date: string) => new Date(date).toLocaleDateString(culture(), { month: "long", day: "numeric" });

/** The places of a layout as the SaveLayout command reads them. */
const placesOf = (layout: readonly Place[]) => layout.map((tile) => ({ tileId: tile.id, x: tile.x, y: tile.y, width: tile.w, height: tile.h }));

/**
 * The part of the admin that scrolls the dashboard.
 * @returns The scrolling element around the page; null when nothing scrolls.
 */
const scroller = () => {
  let element = document.querySelector<HTMLElement>(".rp-page")?.parentElement ?? null;
  while (element && !/auto|scroll/.test(getComputedStyle(element).overflowY)) {
    element = element.parentElement;
  }
  return element;
};

/**
 * Focuses a tile, or a button in it, without scrolling. Waits until the page's dialog is closed, which would take the focus back, and
 * the grid has drawn the tile.
 * @param find Finds the element.
 */
const focusInPlace = (find: () => HTMLElement | null) => {
  const attempt = (tries: number) => {
    const target = document.querySelector("[role=dialog]") ? null : find();
    if (target) {
      target.focus({ preventScroll: true });
    } else if (tries > 0) {
      requestAnimationFrame(() => attempt(tries - 1));
    }
  };
  // One frame later, so a dialog closing now is gone and has put the focus back first. 120 tries are about two seconds.
  requestAnimationFrame(() => attempt(120));
};

/**
 * The outermost element around the page that still defines the admin's color tokens. The print layout goes in it, so its charts and
 * swatches keep their colors.
 * @returns The element; the body when the page isn't found.
 */
const themeRoot = () => {
  let element = document.querySelector<HTMLElement>(".rp-page");
  while (element?.parentElement && getComputedStyle(element.parentElement).getPropertyValue("--color-text-low-emphasis")) {
    element = element.parentElement;
  }
  return element ?? document.body;
};

/** Finds the box of a tile, which is what the keyboard moves. */
const tileBox = (id: number | string) => document.getElementById(`rp-tile-box-${id}`);

/** The edges and corners a tile can be resized from with the pointer. */
const RESIZE_HANDLES = ["n", "e", "s", "w", "ne", "se", "sw", "nw"] as const;

/** A pointer-only resize grip on one edge or corner; the keyboard resizes the focused tile with Shift + arrow keys instead. */
const ResizeHandle = forwardRef<HTMLSpanElement, { readonly axis: string; readonly [prop: string]: unknown }>((props, ref) => {
  const { axis, ...rest } = props;
  // react-grid-layout adds its class and pointer handlers; only the bottom-right corner shows a visible grip.
  return (
    <span {...rest} ref={ref} aria-hidden="true" className={`${String(rest.className ?? "")} rp-rhandle rp-rh-${axis}`}>
      {axis === "se" && <Icon name="xp-resize" />}
    </span>
  );
});

/**
 * The Dashboard page: the filter bar and the tile grid. Edit mode adds the Page Builder-style bars, moving and resizing by mouse and
 * keyboard, Add tile and Remove, with Save, whose menu has New view and Revert to published, in Kentico's header; tile properties open in Kentico's side panel. Every change goes to the user's own draft on the server
 * until Save. Range and filters live in sessionStorage per dashboard.
 */
export const DashboardTemplate = (props: DashboardProperties) => {
  const { executeCommand } = usePageCommandProvider();
  const navigate = useNavigate();
  const location = useLocation();
  // The dashboard's own path; the properties panel is a child page at <path>/<tile ID>.
  const basePath = useMemo(() => {
    const marker = `/list/${props.dashboardId}/dashboard`;
    const at = location.pathname.indexOf(marker);
    return at < 0 ? location.pathname : location.pathname.slice(0, at + marker.length);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [props.dashboardId]);

  // Kentico mounts the template again when the properties panel closes, so edit mode and the panel's opener are kept per dashboard in sessionStorage.
  const editKey = `${stateKey(props.dashboardId)}:editing`;
  const openerKey = `${stateKey(props.dashboardId)}:opener`;
  const viewKey = `${stateKey(props.dashboardId)}:view`;
  const [editing, setEditingState] = useState(() => props.canUpdate && sessionStorage.getItem(editKey) === "1");
  const editingRef = useRef(editing);
  const [initial] = useState(() => (editing && props.draft) || props);
  const [draftSince, setDraftSinceState] = useState<string | null>(props.draft?.draftSince ?? null);
  const draftRef = useRef(draftSince);
  const [views, setViews] = useState<readonly DashboardView[]>(initial.views);
  const [whole, setWhole] = useState(initial.whole);
  // The view of the dashboard on the page, 0 for the whole dashboard; remembered for the browser tab.
  const [dashboardView, setDashboardViewState] = useState(() => {
    const remembered = Number(sessionStorage.getItem(viewKey) ?? NaN);
    return (remembered === 0 && initial.whole !== null) || initial.views.some((item) => item.id === remembered) ? remembered : initial.viewId;
  });
  const dashboardViewRef = useRef(dashboardView);
  // The page opens with the tiles of the view the user starts on; those of another one are read first.
  const [ready, setReady] = useState(dashboardView === initial.viewId);
  // The view in the side panel: null for a new one, undefined for no panel.
  const [viewPanel, setViewPanel] = useState<DashboardView | null | undefined>(undefined);
  const [viewStart, setViewStart] = useState<ViewStart | null>(null);
  const [saveMenu, setSaveMenu] = useState(false);
  const [filterCount, setFilterCount] = useState(initial.filterCount);
  const [managing, setManaging] = useState(false);
  // The working copy of the values in use while the panel that chooses them is open.
  const [choosing, setChoosing] = useState<FilterValues | undefined>(undefined);
  // The filters the dashboard could get for a tile, offered where its button is; null while closed.
  const [filterMenu, setFilterMenu] = useState<{ tile: DashboardTile; at: Spot; list: ManagedFilterList } | null>(null);
  // The last chart item selected per filter, whose name the server doesn't send for a filter that only items set; kept in the tab like the choices.
  const selectedKey = `${stateKey(props.dashboardId)}:selected`;
  const [savedItems] = useState(() => readSelected(sessionStorage.getItem(selectedKey)));
  const selectedItems = useRef(savedItems);
  const [filters, setFilters] = useState(() => withSelected(initial.filters, savedItems));
  const [tiles, setTiles] = useState<readonly DashboardTile[]>(initial.tiles);
  const [layout, setLayout] = useState<readonly Place[]>(() => initial.tiles.map(placeOf));
  const saved = useRef<readonly Place[]>(layout);
  const saving = useRef<Promise<void>>(Promise.resolve());
  const refusals = useRef(0);
  const [gridVersion, setGridVersion] = useState(0);
  const [today, setToday] = useState(props.day.today);
  const todayRef = useRef(today);
  const [view, setView] = useState<ViewState>(() =>
    readState(sessionStorage.getItem(stateKey(props.dashboardId)), today, props.maxRangeDays,
      Object.fromEntries(filters.map((filter) => [filter.identifier, [...filter.options, ...filter.rule?.values ?? []].map((option) => option.value)])))
    ?? presetState(props.defaultRangeDays, today));
  const viewRef = useRef(view);
  const [loads, setLoads] = useState<Readonly<Record<number, TileLoad>>>({});
  const requests = useRef<Record<number, AbortController>>({});
  const [announcement, setAnnouncement] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  const [active, setActive] = useState<{ id: number; size: string | null } | null>(null);
  const keyboardStart = useRef<{ id: number; layout: readonly Place[] } | null>(null);
  const [picker, setPicker] = useState<{ items: readonly PickerItem[] | null; error: string | null; busy: boolean } | null>(null);
  // The free space under the pointer; it stays while the picker it opened is up.
  const [free, setFree] = useState<Area | null>(null);
  const [removing, setRemoving] = useState<{ tile: DashboardTile; busy: boolean; error: string | null } | null>(null);
  // What Save or Cancel asks, or is busy with.
  const [leaving, setLeaving] = useState<{ ask: "discard" | "replace" | null; busy: boolean; error: string | null } | null>(null);
  const propertiesOpen = useRef(false);
  // When the user asked to print; null while the dashboard isn't being printed.
  const [printing, setPrinting] = useState<Date | null>(null);
  // Counts the seconds while waiting to print, so the time limit is checked without a load changing.
  const [, setWaitTick] = useState(0);
  const printButton = useRef<HTMLDivElement>(null);
  // The chart tiles switched to Show as table; kept here so a printout shows them the same way.
  const [asTables, setAsTables] = useState<ReadonlySet<number>>(new Set());

  /** Turns edit mode on or off and remembers it for this dashboard in the browser tab. */
  const setEditing = (on: boolean) => {
    if (on) {
      sessionStorage.setItem(editKey, "1");
    } else {
      sessionStorage.removeItem(editKey);
    }
    editingRef.current = on;
    setEditingState(on);
  };
  /** Remembers when the user last made a change that isn't saved; null for none. */
  const setDraftSince = (since: string | null) => {
    draftRef.current = since;
    setDraftSinceState(since);
  };
  /** Remembers which view the page shows; 0 for the whole dashboard. */
  const setDashboardView = (id: number) => {
    sessionStorage.setItem(viewKey, String(id));
    dashboardViewRef.current = id;
    setDashboardViewState(id);
  };
  const editButton = useRef<HTMLDivElement>(null);
  /** The menu of a chart item that both filters and has records; null while closed. */
  const [menu, setMenu] = useState<{ tile: DashboardTile; choice: TileChoice; at: Spot } | null>(null);
  const [records, setRecords] = useState<RecordsRequest | null>(null);
  /** What the focus returns to when the menu or the records panel closes. */
  const selected = useRef<HTMLElement | null>(null);
  const { width, containerRef, mounted } = useContainerWidth();
  const narrow = mounted && width < NARROW;
  const movable = editing && !narrow;

  /** Loads one tile for a range and filters; a newer load of the same tile makes an older answer stale. */
  const loadTile = useCallback(async (tile: DashboardTile, state: ViewState) => {
    // The server has no data of it for this user.
    if (tile.isHidden) {
      return;
    }
    requests.current[tile.id]?.abort();
    const controller = new AbortController();
    requests.current[tile.id] = controller;
    setLoads((current) => ({ ...current, [tile.id]: { status: "loading" } }));
    let load: TileLoad;
    try {
      const answer = await executeCommand<LoadTileResult, object>("LoadTile", { ...requestOf(tile, dashboardViewRef.current, state), draft: editingRef.current }, undefined, controller);
      load = answer ? { status: "done", answer, result: answer.result ? (JSON.parse(answer.result) as ReportResult) : null } : { status: "failed" };
    } catch {
      load = { status: "failed" };
    }
    if (!controller.signal.aborted) {
      setLoads((current) => ({ ...current, [tile.id]: load }));
    }
  }, [executeCommand]);

  /** Keeps the view state for this tab and reloads the given tiles with it. */
  const applyView = (next: ViewState, reload: readonly DashboardTile[]) => {
    viewRef.current = next;
    setView(next);
    sessionStorage.setItem(stateKey(props.dashboardId), JSON.stringify({ ...next, today: todayRef.current }));
    reload.forEach((tile) => void loadTile(tile, next));
  };

  /**
   * Returns focus to the properties button of the tile whose panel closed. Kentico may mount the page again right after that, so the
   * tile, and how far the page was scrolled, are remembered until the user's next click, key press or scroll.
   */
  const focusOpener = () => {
    const remembered = sessionStorage.getItem(openerKey);
    if (remembered === null) {
      return;
    }
    const [opener] = remembered.split(":");
    const events = ["pointerdown", "keydown", "wheel"];
    const forget = () => {
      sessionStorage.removeItem(openerKey);
      events.forEach((name) => window.removeEventListener(name, forget, true));
    };
    events.forEach((name) => window.addEventListener(name, forget, true));
    focusInPlace(() => document.querySelector<HTMLElement>(`[data-properties="${opener}"]`) ?? tileBox(opener!));
  };

  // Mounted again after the properties panel closed: the page goes back to where it was scrolled, in the update that draws the grid.
  useLayoutEffect(() => {
    const top = sessionStorage.getItem(openerKey)?.split(":")[1];
    if (mounted && ready && top && location.pathname === basePath) {
      scroller()?.scrollTo({ top: Number(top) });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mounted, ready]);

  useEffect(() => {
    if (ready) {
      initial.tiles.forEach((tile) => void loadTile(tile, viewRef.current));
    } else {
      void reloadTiles([]).then((read) => {
        setReady(true);
        if (!read) {
          setProblem(text("dashboard.loadfailed"));
        }
      });
    }
    if (location.pathname === basePath) {
      focusOpener();
    }
    const pending = requests.current;
    return () => Object.values(pending).forEach((controller) => controller.abort());
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  /**
   * Shows the tiles and layout as stored now, with the user's changes in edit mode, and loads the data of tiles that are new or changed.
   * @param loaded The tiles whose data the page has.
   * @param opening Whether another view is being opened: it then starts with its own filter values instead of those chosen before.
   * @returns False when they couldn't be read; the page then stays as it was.
   */
  const reloadTiles = async (loaded = tiles, opening = false): Promise<boolean> => {
    const wanted = dashboardViewRef.current;
    const answer = await executeCommand<TileList, object>("ListTiles", { draft: editingRef.current, viewId: wanted }).catch(() => undefined);
    if (!answer) {
      return false;
    }
    // A new view gets another ID when it is saved, so it is found again by its name.
    const name = views.find((item) => item.id === wanted)?.name;
    const same = answer.viewId === wanted ? undefined : answer.views.find((item) => item.name === name && item.id !== wanted);
    if (same && same.id !== answer.viewId) {
      setViews(answer.views);
      dashboardViewRef.current = same.id;
      return reloadTiles(loaded, opening);
    }
    setDashboardView(answer.viewId);
    setViews(answer.views);
    setWhole(answer.whole);
    const before = new Map(loaded.map((tile) => [tile.id, tile.version]));
    const offered = withSelected(answer.filters, selectedItems.current);
    const reset = new Set(opening ? droppedOnOpen(viewRef.current.filters, offered) : []);
    if (reset.size > 0) {
      applyView({ ...viewRef.current, filters: Object.fromEntries(Object.entries(viewRef.current.filters).filter(([id]) => !reset.has(id))) }, []);
    }
    setTiles(answer.tiles);
    setFilters(offered);
    setFilterCount(answer.filterCount);
    setDraftSince(answer.draftSince);
    saved.current = answer.tiles.map(placeOf);
    setLayout(saved.current);
    setGridVersion((version) => version + 1);
    answer.tiles.filter((tile) => before.get(tile.id) !== tile.version || tile.filters.some((id) => reset.has(id))).forEach((tile) => void loadTile(tile, viewRef.current));
    return true;
  };

  /**
   * Shows another view, or the whole dashboard.
   * @param id The view; 0 for the whole dashboard.
   */
  const openView = async (id: number) => {
    // A move just made belongs to the view shown now.
    await saving.current;
    const previous = dashboardViewRef.current;
    setFree(null);
    dashboardViewRef.current = id;
    if (await reloadTiles(tiles, true)) {
      setProblem(null);
    } else {
      dashboardViewRef.current = previous;
      setProblem(text("views.openfailed"));
    }
  };

  /**
   * Shows what was just added or changed in the side panel; the whole dashboard after a view was deleted.
   * @param id The view's ID; 0 for the whole dashboard.
   * @param said What to tell a screen reader.
   * @param toFilters Whether to open the panel of the view's filters next.
   */
  const viewChanged = async (id: number, said: string, toFilters = false) => {
    setAnnouncement(said);
    setViewPanel(undefined);
    await openView(id);
    // When the view couldn't be opened, the page still shows another one.
    if (toFilters && dashboardViewRef.current === id) {
      setManaging(true);
    }
  };

  /**
   * Opens the panel of a view after a move that is still being saved.
   * @param item The view; null for a new one.
   * @param start What a new view starts with; null for nothing.
   */
  const openViewPanel = async (item: DashboardView | null, start: ViewStart | null = null) => {
    await saving.current;
    setViewStart(start);
    setViewPanel(item);
  };

  /**
   * Opens edit mode, with the changes the user didn't save before when there are any.
   * @returns False when those couldn't be read; the page then stays out of edit mode.
   */
  const startEditing = async (): Promise<boolean> => {
    setEditing(true);
    if (draftSince && !await reloadTiles()) {
      setEditing(false);
      setProblem(text("draft.loadfailed"));
      return false;
    }
    return true;
  };

  /** Reads the filters the dashboard has and can have, after a move that is still being saved. */
  const readFilterList = async () => {
    await saving.current;
    return executeCommand<ManagedFilterList>("ListFilters").catch(() => undefined);
  };

  /**
   * Stores the filters of the dashboard in the user's draft and shows the dashboard with them.
   * @param before The filters it had.
   * @param chosen The identifiers of the filters it gets.
   * @param byAnyItem Whether selecting any chart item filters it.
   * @param values The values it opens with by filter identifier.
   * @returns Why they were refused; null when the draft has them.
   */
  const saveFilterList = async (before: ManagedFilterList, chosen: readonly string[], byAnyItem: boolean, values: FilterValues): Promise<string | null> => {
    const answer = await executeCommand<ChangeResult, object>("SaveFilters", { filters: chosen, byAnyItem, values }).catch(() => undefined);
    if (!answer?.saved) {
      return answer?.message ?? text("managefilters.failed");
    }
    // Nobody could change or clear what was chosen in a filter that is gone, so its values go with it. A filter with other values to open with shows those.
    const cleared = [...before.chosen.filter((id) => !chosen.includes(id)), ...chosen.filter((id) => JSON.stringify(before.values[id] ?? []) !== JSON.stringify(values[id] ?? []))]
      .filter((id) => viewRef.current.filters[id]);
    if (cleared.length > 0) {
      applyView({ ...viewRef.current, filters: Object.fromEntries(Object.entries(viewRef.current.filters).filter(([id]) => !cleared.includes(id))) }, []);
    }
    setAnnouncement(text("managefilters.applied"));
    if (!await reloadTiles(tiles.filter((tile) => !tile.filters.some((id) => cleared.includes(id))))) {
      setProblem(text("dashboard.loadfailed"));
    }
    return null;
  };

  /** Reads the filters the view shown can have rules for and those it has, after a move that is still being saved. */
  const readViewFilters = async () => {
    await saving.current;
    return executeCommand<ViewFilterList, object>("ListViewFilters", { viewId: dashboardViewRef.current }).catch(() => undefined);
  };

  /**
   * Stores what the view shown does with the filters in the user's draft and opens the view with it.
   * @param rules The rules.
   * @returns Why they were refused; null when the draft has them.
   */
  const saveViewFilters = async (rules: ViewFilters): Promise<string | null> => {
    const answer = await executeCommand<SaveViewResult, object>("SaveView", { viewId: dashboardViewRef.current, filters: rules }).catch(() => undefined);
    if (!answer?.viewId) {
      return answer?.message ?? text("managefilters.failed");
    }
    closeFilters();
    await viewChanged(answer.viewId, text("managefilters.applied"));
    return null;
  };

  /** Closes the panel of the filters, in either mode, and returns the focus to its button. */
  const closeFilters = () => {
    setManaging(false);
    setChoosing(undefined);
    focusInPlace(() => document.querySelector<HTMLElement>(".rp-manage button"));
  };

  /**
   * Offers the filters that would change a tile and that the dashboard doesn't have; without any, opens the panel of all filters.
   * @param tile The tile.
   * @param at Where in the window to offer them.
   */
  const offerFilters = async (tile: DashboardTile, at: Spot) => {
    const list = await readFilterList();
    if (!list) {
      setProblem(text("managefilters.loadfailed"));
    } else if (missingFilters(list, tile.id).length === 0) {
      setManaging(true);
    } else {
      setFilterMenu({ tile, at, list });
    }
  };

  /** Puts the focus on a tile's button that offers filters. */
  const focusAddFilter = (tile: DashboardTile) => focusInPlace(() => document.querySelector<HTMLElement>(`[data-add-filter="${tile.id}"]`));

  /** Opens the panel of a new view with the tiles and the filter values the page shows. */
  const saveAsView = async () => {
    const start = {
      tileIds: tiles.filter((tile) => !tile.isHidden).map((tile) => tile.id),
      filters: rulesInUse(inUse, filters, shownView?.filters ?? null),
      startedFrom: dashboardView,
      described: appliedFilters(filters, inUse).map((filter) => `${filter.name}: ${filter.labels.join(", ")}`),
    };
    if (editing || await startEditing()) {
      await openViewPanel(null, start);
    }
  };

  /** Shows the saved dashboard outside edit mode and returns the focus, whose button is gone. */
  const stopEditing = async (said: string) => {
    setLeaving(null);
    setManaging(false);
    setFilterMenu(null);
    setPicker(null);
    setFree(null);
    setProblem(null);
    setEditing(false);
    setAnnouncement(said);
    focusInPlace(() => editButton.current?.querySelector("button") ?? null);
    if (!await reloadTiles()) {
      setProblem(text("dashboard.loadfailed"));
    }
  };

  /** Leaves edit mode at once without changes; asks before it drops any. */
  const cancel = async () => {
    // A move made just before is still on its way to the server and counts as a change.
    await saving.current;
    if (draftRef.current) {
      setLeaving({ ask: "discard", busy: false, error: null });
    } else {
      await stopEditing(text("draft.ended"));
    }
  };

  /** Drops the user's changes. */
  const discard = async () => {
    setLeaving({ ask: "discard", busy: true, error: null });
    // A move still on its way to the server would start a new draft.
    await saving.current;
    const answer = await executeCommand<ChangeResult>("DiscardDraft").catch(() => undefined);
    if (!answer?.saved) {
      setLeaving({ ask: "discard", busy: false, error: text("draft.discardfailed") });
      return;
    }
    await stopEditing(text("draft.discarded"));
  };

  /**
   * Makes the user's changes the dashboard everyone sees.
   * @param replaceOthers Whether to replace what somebody else saved since; false asks first.
   */
  const saveDraft = async (replaceOthers: boolean) => {
    setLeaving({ ask: replaceOthers ? "replace" : null, busy: true, error: null });
    const refusalsBefore = refusals.current;
    await saving.current;
    if (refusals.current !== refusalsBefore) {
      // The last move was refused, and the page says why; saving without it would surprise.
      setLeaving(null);
      return;
    }
    const answer = await executeCommand<SaveDraftResult, object>("SaveDraft", { replaceOthers }).catch(() => undefined);
    if (answer?.saved) {
      await stopEditing(text("draft.saved"));
    } else if (answer?.isConflict) {
      setLeaving({ ask: "replace", busy: false, error: null });
    } else {
      setLeaving(null);
      setProblem(answer?.message ?? text("draft.savefailed"));
    }
  };

  // A page left open past the server's midnight asks for the new day, and a preset that ended yesterday then ends today.
  const startDay = useRef((_: ServerDay) => {});
  startDay.current = (day) => {
    const before = todayRef.current;
    todayRef.current = day.today;
    setToday(day.today);
    const moved = rollOver(viewRef.current, before, day.today);
    if (moved !== viewRef.current) {
      applyView(moved, tiles);
    }
  };
  useEffect(() => {
    let ends = Date.now() + props.day.secondsLeft * 1000;
    let asking = false;
    const check = async () => {
      if (asking || Date.now() < ends) {
        return;
      }
      asking = true;
      const day = await executeCommand<ServerDay>("GetDay").catch(() => undefined);
      asking = false;
      // Without an answer the next check asks again.
      if (day) {
        ends = Date.now() + day.secondsLeft * 1000;
        startDay.current(day);
      }
    };
    // A sleeping computer stops the timer, so a page that is shown again checks at once.
    const onShown = () => void check();
    const timer = setInterval(onShown, 60_000);
    document.addEventListener("visibilitychange", onShown);
    return () => {
      clearInterval(timer);
      document.removeEventListener("visibilitychange", onShown);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Back from the properties panel: re-read the tiles and reload only those whose settings changed, then return focus to the opener.
  useEffect(() => {
    if (location.pathname !== basePath || !propertiesOpen.current) {
      return;
    }
    propertiesOpen.current = false;
    void reloadTiles().then(focusOpener);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [location.pathname]);

  const tileById = useMemo(() => new Map(tiles.map((tile) => [tile.id, tile])), [tiles]);
  const printed = printing ? tiles.filter((tile) => !tile.isHidden) : [];
  const canPrint = printing !== null && printReady(printed, loads, Date.now() - printing.getTime());

  // While printing, the page checks once a second whether the time limit has passed.
  useEffect(() => {
    if (!printing) {
      return;
    }
    const timer = setInterval(() => setWaitTick((tick) => tick + 1), 1000);
    return () => clearInterval(timer);
  }, [printing]);

  // Once every tile has settled, the charts get time to draw at the print width, then the browser's print dialog opens. Closing it
  // returns to the dashboard. The wait covers the amCharts logo, which its free license requires and which shows about three seconds
  // after a chart is drawn.
  useEffect(() => {
    if (!canPrint) {
      return;
    }
    const done = () => {
      setPrinting(null);
      setAnnouncement("");
      focusInPlace(() => printButton.current?.querySelector("button") ?? null);
    };
    const timer = setTimeout(() => {
      window.addEventListener("afterprint", done, { once: true });
      window.print();
    }, 3500);
    return () => {
      clearTimeout(timer);
      window.removeEventListener("afterprint", done);
    };
  }, [canPrint]);

  /** Lays the dashboard out for paper and prints it once its tiles have loaded. */
  const startPrinting = () => {
    setAnnouncement(text("print.preparing"));
    setPrinting(new Date());
  };

  // Outside edit mode the page looks as it does for everyone with this user's access: without the hidden tiles and the rows they leave empty.
  const isHidden = (item: Place) => tileById.get(item.id)?.isHidden === true;
  const shown = editing ? layout : closeRows(layout.filter((item) => !isHidden(item)), layout.filter(isHidden));

  /** Sends one layout with the one it is based on; on refusal shows the stored tiles, or the last saved layout when they can't be read. */
  const sendLayout = async (next: readonly Place[]) => {
    if (sameLayout(next, saved.current)) {
      return;
    }
    const answer = await executeCommand<ChangeResult, object>("SaveLayout", { viewId: dashboardViewRef.current, previous: placesOf(saved.current), tiles: placesOf(next) }).catch(() => undefined);
    if (answer?.saved) {
      saved.current = next;
      setProblem(null);
      setDraftSince(new Date().toISOString());
      return;
    }
    // Layouts still waiting build on the refused one, so they are dropped.
    refusals.current += 1;
    if (!answer || !await reloadTiles()) {
      setLayout(saved.current);
      setGridVersion((version) => version + 1);
    }
    setProblem(answer?.message ?? text("layout.savefailed"));
  };

  /** Shows a settled layout and saves it after any save still running, so quick changes don't look like another editor's. */
  const saveLayout = (next: readonly Place[]) => {
    setLayout(next);
    const refusalsBefore = refusals.current;
    saving.current = saving.current.then(() => (refusals.current === refusalsBefore ? sendLayout(next) : undefined));
  };

  /** Applies a mouse drop or resize end: the tile keeps its new place and the tiles it covers move down. */
  const settle = (item: LayoutItem | null, resized: boolean) => {
    setActive(null);
    if (!item) {
      return;
    }
    const id = Number(item.i);
    const next = place(layout, id, { x: item.x, y: item.y, w: item.w, h: item.h }) ?? [...layout];
    const moved = next.find((tile) => tile.id === id);
    if (moved && !sameLayout(next, layout)) {
      setAnnouncement((resized ? resizedText : movedText)(tileById.get(id)?.title ?? "", moved));
    }
    // react-grid-layout keeps its own drag position, so the grid redraws from the settled layout.
    setGridVersion((version) => version + 1);
    saveLayout(next);
  };

  /** Arrow keys on a move or resize handle move or resize the tile; Escape puts it back; leaving the handle saves. */
  const onHandleKey = (event: KeyboardEvent, id: number) => {
    const action = keyAction(event.key, event.shiftKey);
    if (!action || !movable) {
      return;
    }
    event.preventDefault();
    const title = tileById.get(id)?.title ?? "";
    if (action.kind === "cancel") {
      if (keyboardStart.current?.id === id) {
        setLayout(keyboardStart.current.layout);
        keyboardStart.current = null;
        setAnnouncement(canceledText(title));
      }
      return;
    }
    const next = step(layout, id, action);
    if (!next) {
      return;
    }
    keyboardStart.current ??= { id, layout };
    setLayout(next);
    const tile = next.find((item) => item.id === id)!;
    setAnnouncement(action.kind === "move" ? movedText(title, tile) : resizedText(title, tile));
  };

  /** Saves an unfinished keyboard change when focus leaves the tile. */
  const onHandleBlur = () => {
    if (keyboardStart.current) {
      keyboardStart.current = null;
      saveLayout(layout);
    }
  };

  /**
   * Opens the Add tile dialog.
   * @param at The free space the tile should go to; null for the first free spot.
   */
  const openPicker = async (at: Area | null = null) => {
    if (!editing) {
      await startEditing();
    }
    setFree(at);
    setPicker({ items: null, error: null, busy: false });
    const answer = await executeCommand<{ items: PickerItem[] }>("ListComponents").catch(() => undefined);
    setPicker((current) => current && (answer ? { ...current, items: answer.items } : { ...current, error: text("picker.loadfailed") }));
  };

  const addTile = async (item: PickerItem) => {
    setPicker((current) => current && { ...current, busy: true, error: null });
    // The server checks the place against the stored layout, so a move that is still being saved goes first.
    await saving.current;
    // Too little room around the chosen space for this tile: the server picks the first free spot.
    const area = free && fitAround(saved.current, free, { w: item.width, h: item.height, minW: item.minWidth, minH: item.minHeight });
    const answer = await executeCommand<{ tile: DashboardTile | null; message: string | null }, object>("AddTile",
      { identifier: item.identifier, readyMade: item.group !== null, place: area && { x: area.x, y: area.y, width: area.w, height: area.h } }).catch(() => undefined);
    if (!answer?.tile) {
      setPicker((current) => current && { ...current, busy: false, error: answer?.message ?? text("picker.failed") });
      return;
    }
    const tile = answer.tile;
    setPicker(null);
    setFree(null);
    setDraftSince(new Date().toISOString());
    // The dashboard can have a filter that only this tile uses, which the page offers from now on.
    if (!await reloadTiles()) {
      setProblem(text("dashboard.loadfailed"));
    }
    setAnnouncement(text("layout.added", { title: tile.title, column: tile.x + 1, row: tile.y + 1 }));
    focusInPlace(() => tileBox(tile.id));
  };

  const removeTile = async () => {
    if (!removing) {
      return;
    }
    const tile = removing.tile;
    setRemoving({ ...removing, busy: true, error: null });
    // The server changes one draft, so a move that is still being saved goes first.
    await saving.current;
    const answer = dashboardView === 0
      ? await executeCommand<ChangeResult, object>("RemoveTile", { tileId: tile.id }).catch(() => undefined)
      : await executeCommand<SaveViewResult, object>("SaveView", { viewId: dashboardView, tileIds: tiles.filter((item) => item.id !== tile.id).map((item) => item.id) })
        .then((result) => result && { saved: result.viewId !== 0, message: result.message }).catch(() => undefined);
    if (!answer?.saved) {
      setRemoving({ tile, busy: false, error: answer?.message ?? text("remove.failed") });
      return;
    }
    setRemoving(null);
    setDraftSince(new Date().toISOString());
    // The rows a view's tile leaves empty close, a removed tile leaves every view, and a filter that only it used isn't offered any more.
    if (!await reloadTiles()) {
      setProblem(text("dashboard.loadfailed"));
    }
    setAnnouncement(text("remove.done", { title: tile.title }));
    // The opener is gone with the tile, so focus moves to the tile after it, or before the last one; without tiles to Add tile.
    const order = readingOrder(layout);
    const at = order.findIndex((item) => item.id === tile.id);
    const neighbor = order[at + 1] ?? order[at - 1];
    focusInPlace(() => (neighbor ? tileBox(neighbor.id) : document.querySelector<HTMLElement>(".rp-add, .rp-empty button")));
  };

  /** Downloads a tile as a CSV file for the chosen range and filters; the server's message says how many rows, or why not. */
  const exportTile = async (tile: DashboardTile) => {
    const answer = await executeCommand<ExportTileResult, object>("ExportTile", { ...requestOf(tile, dashboardViewRef.current, viewRef.current), draft: editingRef.current, timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone }).catch(() => undefined);
    if (!answer) {
      setProblem(text("tile.exportfailed"));
    } else if (answer.fileName !== null && answer.content !== null) {
      setProblem(null);
      download(answer.fileName, answer.content);
    }
  };

  const openProperties = async (tile: DashboardTile) => {
    await saving.current;
    propertiesOpen.current = true;
    sessionStorage.setItem(openerKey, `${tile.id}:${scroller()?.scrollTop ?? 0}`);
    navigate(`${basePath}/${tile.id}`);
  };

  /**
   * Applies new filter choices and reloads only the tiles that read a filter whose value changed.
   * @param wanted The new values in use per filter identifier; a filter on All is absent.
   */
  const chooseFilters = (wanted: FilterValues) => {
    const chosen = choicesFor(wanted, filters, view.filters);
    const changed = new Set([...Object.keys(chosen), ...Object.keys(view.filters)].filter((id) => JSON.stringify(chosen[id]) !== JSON.stringify(view.filters[id])));
    applyView({ ...view, filters: chosen }, tiles.filter((tile) => tile.filters.some((id) => changed.has(id))));
  };

  const inUse = valuesInUse(view.filters, filters);
  const shownView = views.find((item) => item.id === dashboardView);
  // The panel can't choose values of a filter that only chart items set.
  const listed = filters.filter((filter) => !filter.byItemOnly);
  // The round button counts the filters in use, or in edit mode those the dashboard has or the view does something with.
  const filterNumber = !editing ? listed.filter((filter) => inUse[filter.identifier]).length : shownView ? Object.keys(shownView.filters ?? {}).length : filterCount;
  const filterLabel = !editing ? text("filters.button") : shownView ? text("viewfilters.button") : text("managefilters.button");
  const filterNumberLabel = !editing ? text("filters.button.chosen", { number: filterNumber })
    : shownView ? text("viewfilters.button.chosen", { number: filterNumber }) : text("managefilters.button.chosen", { number: filterNumber });

  /**
   * Gives what selecting a chart item does for a filter: sets it to the item alone, or back to All when only that item is chosen.
   * @param identifier The filter the items stand for.
   * @returns The link; null when the page doesn't offer that filter or the view locks it.
   */
  const linkTo = (identifier: string): TileLink | null => {
    const filter = filters.find((item) => item.identifier === identifier);
    const chosen = inUse[identifier];
    return filter && !filter.rule?.isLocked
      ? {
        name: filter.displayName, current: chosen?.length === 1 ? chosen[0] : undefined,
        select: (value, label) => {
          selectedItems.current = { ...selectedItems.current, [identifier]: { value, label } };
          sessionStorage.setItem(selectedKey, JSON.stringify(selectedItems.current));
          setFilters(withSelected(filters, selectedItems.current));
          chooseFilters(selectLinked(inUse, identifier, value));
        },
      }
      : null;
  };

  /** Opens the panel with the records of something a tile shows. */
  const showRecords = (tile: DashboardTile, { label, recordsKey, from, to }: TileChoice) => {
    const item = label === null || label === tile.title ? tile.title : text("records.title", { title: tile.title, item: label });
    setMenu(null);
    setRecords({
      title: tile.filteredByDate ? `${item}, ${rangeText(from, to)}` : item,
      values: { ...requestOf(tile, dashboardViewRef.current, viewRef.current), from, to, recordsKey },
    });
  };

  /** Does what a selected number or chart item offers; one that filters and has records asks which. */
  const selectItem = (tile: DashboardTile, choice: TileChoice, at: Spot) => {
    const active = document.activeElement;
    // A click on a drawn item focuses nothing, so the focus comes back to its tile.
    selected.current = active instanceof HTMLElement && tileBox(tile.id)?.contains(active) ? active : tileBox(tile.id);
    if (choice.filter && choice.recordsKey) {
      setMenu({ tile, choice, at });
    } else if (choice.filter) {
      choice.filter.link.select(choice.filter.value, choice.filter.label);
    } else {
      showRecords(tile, choice);
    }
  };

  const renderTile = (tile: DashboardTile, forPaper = false) => (
    <Tile
      printing={forPaper}
      // Clicks in edit mode belong to the layout, and paper has nothing to click.
      onSelect={editing || forPaper ? null : (choice, at) => selectItem(tile, choice, at)}
      linkTo={linkTo}
      asTable={asTables.has(tile.id)}
      onAsTable={() => setAsTables((current) => {
        const next = new Set(current);
        if (!next.delete(tile.id)) {
          next.add(tile.id);
        }
        return next;
      })}
      tile={tile}
      load={loads[tile.id]}
      editing={editing}
      movable={movable}
      canUpdate={props.canUpdate}
      canExport={props.canExport}
      inNoView={!tile.isHidden && editing && dashboardView === 0 && views.length > 0 && !views.some((item) => item.tileIds?.includes(tile.id))}
      ignored={tile.isHidden || tile.isStatic ? 0 : ignoredFilters(tile, filters, inUse).length}
      hints={tile.isHidden || tile.isStatic ? [] : [
        ...(leavesOutRows(loads[tile.id]) ? [text("tile.hint.filteredrows")] : []),
        ...(leavesOutTestTraffic(loads[tile.id]) ? [text("tile.hint.testtraffic")] : []),
        ...(tile.filteredByDate ? [] : [text("tile.hint.norange")]),
        ...tile.fixedFilters.map((filter) => filter.text),
        // Named only for filters in use, so the tile says which chosen filter it ignores. A fixed filter has its own line.
        ...ignoredFilters(tile, filters, inUse).filter((filter) => !tile.fixedFilters.some((fixed) => fixed.identifier === filter.identifier))
          .map((filter) => text("tile.hint.nofilter", { filter: filter.displayName })),
      ]}
      from={view.from}
      to={view.to}
      today={today}
      active={active?.id === tile.id}
      sizeTip={active?.id === tile.id ? active.size : null}
      hintId={HINT_ID}
      onRetry={() => void loadTile(tile, viewRef.current)}
      onExport={() => exportTile(tile)}
      onProperties={() => void openProperties(tile)}
      onAddFilter={(at) => void offerFilters(tile, at)}
      onRemove={() => setRemoving({ tile, busy: false, error: null })}
    />
  );

  /** Shows the Add tile box over the free space under the pointer; hides it over a tile and while a tile is dragged or resized. */
  const onGridPointer = (event: MouseEvent<HTMLDivElement>) => {
    const target = event.target as HTMLElement;
    // Over the box itself nothing changes, so it doesn't slide away from the pointer.
    if (!movable || dashboardView !== 0 || picker || target.closest(".rp-free")) {
      return;
    }
    if (event.buttons || target.closest(".react-grid-item")) {
      setFree(null);
      return;
    }
    const grid = event.currentTarget.getBoundingClientRect();
    const cell = {
      x: Math.min(COLUMNS - 1, Math.max(0, Math.floor(((event.clientX - grid.left) / (width + GAP)) * COLUMNS))),
      y: Math.max(0, Math.floor((event.clientY - grid.top) / (ROW_HEIGHT + GAP))),
    };
    setFree(fitAround(layout, cell, FREE_BOX, rows));
  };

  // What the user can choose to see.
  const sheets = whole ? [whole, ...views] : views;
  const rows = Math.max(0, ...shown.map((tile) => tile.y + tile.h)) + (movable ? 2 : 0);
  const gridLayout: Layout = shown.map((tile) => ({ i: String(tile.id), x: tile.x, y: tile.y, w: tile.w, h: tile.h, minW: tile.minW, minH: tile.minH, maxW: COLUMNS }));

  const actions = props.canUpdate && (
    <div className="rp-actions">
      {editing ? (
        <SplitButton label={text("common.save")} color={ButtonColor.Primary} size={ButtonSize.M} inProgress={leaving?.busy}
          disabledState={leaving?.busy ? SplitButtonDisabledState.ALL : SplitButtonDisabledState.NONE} open={saveMenu} onToggle={setSaveMenu} onClick={() => void saveDraft(false)}>
          <MenuItem primaryLabel={text("views.new")} onClick={() => {
            setSaveMenu(false);
            void openViewPanel(null);
          }} />
          {/* Without changes there is nothing to revert, only edit mode to leave. */}
          <MenuItem primaryLabel={draftSince ? text("draft.revert") : text("common.cancel")} onClick={() => {
            setSaveMenu(false);
            void cancel();
          }} />
        </SplitButton>
      ) : (
        <Button label={text("dashboard.edit")} icon="xp-edit" color={ButtonColor.Secondary} onClick={() => void startEditing()} ref={editButton} />
      )}
    </div>
  );
  // The place in Kentico's header where pages have Save and Publish. It isn't documented, so without it the buttons are beside the title,
  // as they are in a narrow window, whose header has no room for them.
  const header = narrow ? null : document.getElementById("applicationHeader");

  // Child pages, such as the tile properties panel, render through the placeholder's routes.
  return (
    <RoutingContentPlaceholder>
    <div className="rp-page">
      <style>{STYLES}</style>
      <div className="rp-head">
        <h1>{props.name}</h1>
        {header ? createPortal(actions, header) : actions}
      </div>
      {!editing && draftSince && (
        <NotificationBarWarning
          actions={
            <span className="rp-bar-actions">
              <Button label={text("common.discard")} size={ButtonSize.S} color={ButtonColor.Secondary} onClick={() => setLeaving({ ask: "discard", busy: false, error: null })} />
              <Button label={text("draft.continue")} size={ButtonSize.S} color={ButtonColor.Secondary} onClick={() => void startEditing()} />
            </span>
          }
        >
          {text("draft.warning", { day: dayOf(draftSince) })}
        </NotificationBarWarning>
      )}
      {props.canUpdate && <MissingAccess tiles={tiles} views={views} whole={whole} draft={editing} />}
      {sheets.length > 1 && (
        <div className="rp-views" role="group" aria-label={text("views.group")}>
          <div className="rp-views-pick">
            <Select label={text("views.pick")} value={String(dashboardView)} onChange={(value) => value && Number(value) !== dashboardView && void openView(Number(value))}>
              {sheets.map((item) => (
                <MenuItem key={item.id} primaryLabel={props.canUpdate && !item.hasPeople ? text("views.adminsonly", { name: item.name }) : item.name}
                  value={String(item.id)} selected={item.id === dashboardView} />
              ))}
            </Select>
          </div>
          {editing && shownView && <Button label={text("views.settings")} icon="xp-cogwheel" color={ButtonColor.Secondary} onClick={() => void openViewPanel(shownView)} />}
        </div>
      )}
      <FilterBar
        state={view}
        today={today}
        maxRangeDays={props.maxRangeDays}
        onRange={(next) => applyView(next, tiles)}
        onPrint={editing ? null : startPrinting}
        printButton={printButton}
      />
      <AppliedFilters filters={filters} inUse={inUse} onFilters={chooseFilters} onSave={props.canUpdate ? () => void saveAsView() : null} />
      {movable && (
        <div id={HINT_ID} className="rp-hint">
          <Icon name="xp-i-circle" /> <Trans i18nKey={keyOf("layout.keyboardhint")} components={{ kbd: <span className="rp-kbd" /> }} />
        </div>
      )}
      {narrow && props.canUpdate && (
        <Callout type={CalloutType.QuickTip} placement={CalloutPlacementType.OnDesk}>
          {text("layout.narrow")}
        </Callout>
      )}
      {problem && <NotificationBarAlert onDismiss={() => setProblem(null)}>{problem}</NotificationBarAlert>}
      <div role="status" aria-live="polite" className="rp-sr">{announcement}</div>
      <div ref={containerRef as never}>
        {!ready ? null : shown.length === 0 ? (
          <div className="rp-empty">
            {/* Someone who can't edit gets the same text for an empty dashboard and for one whose tiles are all hidden. */}
            <strong>{props.canUpdate && tiles.length === 0 && !shownView ? text("dashboard.empty") : text("dashboard.nothing")}</strong>
            {props.canUpdate && tiles.length === 0 && !shownView && (
              <>
                <span className="rp-mut" style={{ maxWidth: 480 }}>{text("dashboard.empty.explanation")}</span>
                <Button label={text("picker.add")} icon="xp-plus" color={ButtonColor.Secondary} onClick={() => void openPicker()} />
              </>
            )}
          </div>
        ) : !mounted ? null : narrow ? (
          <div className="rp-stack">
            {readingOrder(shown).map((item) => tileById.get(item.id) && (
              <div key={item.id} style={{ height: item.h * ROW_HEIGHT + (item.h - 1) * GAP }}>{renderTile(tileById.get(item.id)!)}</div>
            ))}
          </div>
        ) : (
          <div className="rp-grid" style={{ minHeight: rows * (ROW_HEIGHT + GAP) - GAP }}
            onMouseMove={onGridPointer} onMouseLeave={() => !picker && setFree(null)}>
            {movable && (
              <div className="rp-cells" aria-hidden="true" style={{ gridTemplateRows: `repeat(${rows}, ${ROW_HEIGHT}px)` }}>
                {Array.from({ length: rows * COLUMNS }, (_, index) => <div key={index} className="rp-cell" />)}
              </div>
            )}
            <GridLayout
              key={gridVersion}
              width={width}
              layout={gridLayout}
              compactor={noCompactor}
              gridConfig={{ cols: COLUMNS, rowHeight: ROW_HEIGHT, margin: [GAP, GAP], containerPadding: [0, 0] }}
              dragConfig={{ enabled: movable, handle: ".rp-move" }}
              resizeConfig={{ enabled: movable, handles: movable ? [...RESIZE_HANDLES] : [], handleComponent: (axis, ref) => <ResizeHandle axis={axis} ref={ref as Ref<HTMLSpanElement>} /> }}
              onDragStart={(_, item) => item && setActive({ id: Number(item.i), size: null })}
              onDragStop={(_, __, item) => settle(item, false)}
              onResize={(_, __, item) => item && setActive({ id: Number(item.i), size: `${item.w} × ${item.h}` })}
              onResizeStop={(_, __, item) => settle(item, true)}
            >
              {/* The DOM follows the saved layout in reading order (row, then column), as the narrow layout does; it doesn't reorder during a
                  keyboard move, which would take focus off the handle. */}
              {readingOrder(editing ? saved.current : shown).map((item) => tileById.get(item.id) && (
                <div key={String(item.id)} data-title={tileById.get(item.id)!.title}
                  // Arrow keys move and resize only while the tile itself has focus, so they keep working inside its buttons and tables.
                  onKeyDown={(event) => (event.target as HTMLElement).classList.contains("rp-tile") && onHandleKey(event, item.id)}
                  // A keyboard change is saved once focus leaves the tile, not when it moves to one of the tile's own buttons.
                  onBlur={(event) => !event.currentTarget.contains(event.relatedTarget as Node | null) && onHandleBlur()}>
                  {renderTile(tileById.get(item.id)!)}
                </div>
              ))}
            </GridLayout>
            {/* For the pointer only, so it isn't a tab stop; the keyboard has the Add tile button below the tiles. */}
            {movable && !shownView && free && (
              <button type="button" tabIndex={-1} className="rp-free" aria-label={text("picker.addhere")} onClick={() => void openPicker(free)}
                style={{
                  left: (free.x * (width + GAP)) / COLUMNS, width: (free.w * (width + GAP)) / COLUMNS - GAP,
                  top: free.y * (ROW_HEIGHT + GAP), height: free.h * (ROW_HEIGHT + GAP) - GAP,
                }}>
                <Icon name="xp-plus" />{free.w > 1 && <span>{text("picker.add")}</span>}
              </button>
            )}
          </div>
        )}
      </div>
      {editing && shown.length > 0 && (
        <button type="button" className="rp-add" disabled={leaving?.busy} onClick={() => void (shownView ? openViewPanel(shownView) : openPicker())}>
          <Icon name="xp-plus" /> {shownView ? text("views.choosetiles") : text("picker.add")}
        </button>
      )}
      {/* Last on the page, so at its end the button stands below the tiles; before that it stays in view over them. */}
      {ready && (
        <div className="rp-manage">
          <button type="button" disabled={leaving?.busy} title={filterLabel} aria-haspopup="dialog"
            aria-label={filterNumber === 0 ? filterLabel : filterNumberLabel} onClick={() => editing ? setManaging(true) : setChoosing(inUse)}>
            <Icon name="xp-funnel" />
            {filterNumber > 0 && <span aria-hidden="true">{filterNumber}</span>}
          </button>
        </div>
      )}
      {printing && createPortal(
        // The admin sets its font below the element the layout goes in, so the layout takes it from the page.
        <div className="rp-print" aria-busy={!canPrint} style={{ fontFamily: getComputedStyle(document.querySelector(".rp-page")!).fontFamily }}>
          <div style={{ width: PRINT_WIDTH }}>
            <style>{PRINT_STYLES}</style>
            <p className="rp-print-note" aria-hidden="true">{text("print.preparing")}</p>
            <h1>{props.name}</h1>
            <ul className="rp-print-head">
              {printHeader(view, filters, sheets.length > 1 ? (shownView ?? whole)?.name ?? null : null, printing, notLoaded(printed, loads)).map((line) => <li key={line}>{line}</li>)}
            </ul>
            <div className="rp-print-tiles">
              {printOrder(shown).map((item) => {
                const tile = tileById.get(item.id);
                const load = loads[item.id];
                // A table, a chart shown as one, or a text grows to all it holds and may run over pages; every other tile keeps its height and stays on one page.
                const isText = load?.status === "done" && load.result?.shape === "text";
                const long = isText || (load?.status === "done" && (load.result?.shape === "table" || asTables.has(item.id)));
                const height = item.h * ROW_HEIGHT + (item.h - 1) * GAP;
                return tile && (
                  <div key={item.id} className={long ? "rp-long" : undefined}
                    style={{ width: `calc(${item.percent / 100} * (100% + ${GAP}px) - ${GAP}px)`, height: long ? undefined : height, minHeight: isText ? height : undefined }}>
                    {renderTile(tile, true)}
                  </div>
                );
              })}
            </div>
          </div>
        </div>,
        themeRoot(),
      )}
      <PickerDialog
        isOpen={picker !== null}
        items={picker?.items ?? null}
        error={picker?.error ?? null}
        busy={picker?.busy ?? false}
        onAdd={(item) => void addTile(item)}
        // The box in the free space stays until the pointer moves, so the dialog can return focus to it.
        onClose={() => setPicker(null)}
      />
      {menu && (
        <ItemMenu at={menu.at} label={menu.choice.label ?? menu.tile.title}
          onClose={(refocus) => {
            setMenu(null);
            if (refocus) {
              selected.current?.focus({ preventScroll: true });
            }
          }}
          actions={[
            {
              label: menu.choice.filter!.link.current === menu.choice.filter!.value
                ? text("records.unfilter", { filter: menu.choice.filter!.link.name })
                : text("records.filter", { filter: menu.choice.filter!.link.name }),
              run: () => {
                setMenu(null);
                menu.choice.filter!.link.select(menu.choice.filter!.value, menu.choice.filter!.label);
                selected.current?.focus({ preventScroll: true });
              },
            },
            { label: text("records.show"), run: () => showRecords(menu.tile, menu.choice) },
          ]} />
      )}
      {filterMenu && (
        <ItemMenu at={filterMenu.at} label={text("tile.addfilter.label", { title: filterMenu.tile.title })}
          onClose={(refocus) => {
            setFilterMenu(null);
            if (refocus) {
              focusAddFilter(filterMenu.tile);
            }
          }}
          actions={[
            ...missingFilters(filterMenu.list, filterMenu.tile.id).map((filter) => ({
              label: filter.displayName,
              run: () => {
                const { list, tile } = filterMenu;
                setFilterMenu(null);
                void saveFilterList(list, [...list.chosen, filter.identifier], list.byAnyItem, list.values).then((refused) => {
                  setProblem(refused);
                  focusAddFilter(tile);
                });
              },
            })),
            {
              label: text("managefilters.button"),
              run: () => {
                setFilterMenu(null);
                setManaging(true);
              },
            },
          ]} />
      )}
      <FiltersPanel filters={listed} canUpdate={props.canUpdate} draft={editing ? undefined : choosing} onChange={setChoosing}
        onClose={(apply) => {
          if (apply && choosing) {
            chooseFilters(choosing);
          }
          closeFilters();
        }} />
      <ViewFiltersPanel isOpen={managing && shownView !== undefined} name={shownView?.name ?? ""} onLoad={readViewFilters} onApply={saveViewFilters} onClose={closeFilters} />
      <ManageFiltersPanel isOpen={managing && !shownView} onLoad={readFilterList} onClose={closeFilters}
        onLoadValues={(filter) => executeCommand<FilterValueList, object>("ListFilterValues", { filter }).then((answer) => answer?.filter ?? undefined).catch(() => undefined)}
        onApply={async (list, chosen, byAnyItem, values) => {
          const refused = await saveFilterList(list, chosen, byAnyItem, values);
          if (refused === null) {
            closeFilters();
          }
          return refused;
        }} />
      <RecordsPanel request={records} onClose={() => {
        setRecords(null);
        focusInPlace(() => selected.current);
      }} />
      <ViewPanel edited={viewPanel} start={viewStart} views={views} canManageAccess={props.canManageAccess} onClose={() => setViewPanel(undefined)} onChanged={(...changed) => void viewChanged(...changed)} />
      <Dialog
        isOpen={removing !== null}
        headline={text("remove.headline")}
        headerCloseButton={{ tooltipText: text("common.close") }}
        isDismissable={!removing?.busy}
        actionInProgress={removing?.busy}
        onClose={() => setRemoving(null)}
        notificationBar={removing?.error ? <NotificationBarAlert>{removing.error}</NotificationBarAlert> : undefined}
        cancelAction={{ label: text("common.cancel"), onClick: () => setRemoving(null), disabled: removing?.busy }}
        confirmAction={{ label: text("remove.confirm"), destructive: true, inProgress: removing?.busy, onClick: () => void removeTile() }}
      >
        <p style={{ margin: 0 }}>
          {shownView ? text("remove.fromview", { title: removing?.tile.title, view: shownView.name })
            : views.length > 0 ? text("remove.fromviews", { title: removing?.tile.title })
            : text("remove.fromdashboard", { title: removing?.tile.title })}
        </p>
      </Dialog>
      <Dialog
        isOpen={leaving?.ask === "discard"}
        headline={text("draft.discard.headline")}
        headerCloseButton={{ tooltipText: text("common.close") }}
        isDismissable={!leaving?.busy}
        actionInProgress={leaving?.busy}
        onClose={() => setLeaving(null)}
        notificationBar={leaving?.error ? <NotificationBarAlert>{leaving.error}</NotificationBarAlert> : undefined}
        cancelAction={{ label: text("draft.keep"), onClick: () => setLeaving(null), disabled: leaving?.busy }}
        confirmAction={{ label: text("common.discard"), destructive: true, inProgress: leaving?.busy, onClick: () => void discard() }}
      >
        <p style={{ margin: 0 }}>{text("draft.discard.explanation")}</p>
      </Dialog>
      <Dialog
        isOpen={leaving?.ask === "replace"}
        headline={text("draft.conflict.headline")}
        headerCloseButton={{ tooltipText: text("common.close") }}
        isDismissable={!leaving?.busy}
        actionInProgress={leaving?.busy}
        onClose={() => setLeaving(null)}
        cancelAction={{ label: text("draft.conflict.back"), onClick: () => setLeaving(null), disabled: leaving?.busy }}
        confirmAction={{ label: text("draft.conflict.replace"), destructive: true, inProgress: leaving?.busy, onClick: () => void saveDraft(true) }}
      >
        <p style={{ margin: 0 }}>
          {text("draft.conflict.explanation")}
        </p>
      </Dialog>
    </div>
    </RoutingContentPlaceholder>
  );
};
