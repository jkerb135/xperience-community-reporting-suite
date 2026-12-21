import { forwardRef, useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent, type Ref } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { RoutingContentPlaceholder, usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Callout, CalloutPlacementType, CalloutType, Dialog, Icon, NotificationBarAlert } from "@kentico/xperience-admin-components";
import { GridLayout, noCompactor, useContainerWidth, type Layout, type LayoutItem } from "react-grid-layout";
import { FilterBar } from "./FilterBar.tsx";
import { canceledText, COLUMNS, keyAction, movedText, place, readingOrder, resizedText, sameLayout, step, type Place } from "./layout.ts";
import { PickerDialog } from "./PickerDialog.tsx";
import { presetState, readState, stateKey, type ViewState } from "./range.ts";
import { STYLES } from "./styles.ts";
import { Tile, type TileLoad } from "./Tile.tsx";
import type { ChangeResult, DashboardProperties, DashboardTile, LoadTileResult, PickerItem, ReportResult } from "./types.ts";

/** Below this canvas width the tiles stack in one column and can't be moved or resized. */
const NARROW = 996;
const ROW_HEIGHT = 80;
const GAP = 16;
const HINT_ID = "rp-keyboard-hint";

/**
 * A tile's place on the grid, with the minimum size of its data source or widget.
 * @param tile The tile.
 * @returns The place.
 */
const placeOf = (tile: DashboardTile): Place => ({ id: tile.id, x: tile.x, y: tile.y, w: tile.width, h: tile.height, minW: tile.minWidth, minH: tile.minHeight });

/** The resize corner react-grid-layout draws on each tile: a labeled button that also takes Shift+arrow keys. */
const ResizeHandle = forwardRef((props: Record<string, unknown>, ref: Ref<HTMLButtonElement>) => (
  // react-grid-layout adds its class and pointer handlers; the label comes from the grid item's title.
  <button {...props} ref={ref} type="button" className={`${String(props.className ?? "")} rp-rhandle`} aria-describedby={HINT_ID}
    aria-label={`Resize ${String(props["data-title"] ?? "tile")}`}>
    <Icon name="xp-resize" />
  </button>
));

/**
 * The Dashboard page: the filter bar and the tile grid. Edit mode adds the Page Builder-style bars, moving and resizing by mouse and
 * keyboard, Add tile and Remove; tile properties open in Kentico's dialog page. Range and filters live in sessionStorage per dashboard.
 */
export const DashboardTemplate = (props: DashboardProperties) => {
  const { executeCommand } = usePageCommandProvider();
  const navigate = useNavigate();
  const location = useLocation();
  // The dashboard's own path; the properties dialog is a child page at <path>/<tile ID>.
  const basePath = useMemo(() => {
    const marker = `/list/${props.dashboardId}`;
    const at = location.pathname.indexOf(marker);
    return at < 0 ? location.pathname : location.pathname.slice(0, at + marker.length);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [props.dashboardId]);

  const [tiles, setTiles] = useState<readonly DashboardTile[]>(props.tiles);
  const [layout, setLayout] = useState<readonly Place[]>(() => props.tiles.map(placeOf));
  const saved = useRef<readonly Place[]>(layout);
  const [gridVersion, setGridVersion] = useState(0);
  const [view, setView] = useState<ViewState>(() =>
    readState(sessionStorage.getItem(stateKey(props.dashboardId)), props.today, props.maxRangeDays,
      Object.fromEntries(props.filters.map((filter) => [filter.identifier, filter.options.map((option) => option.value)])))
    ?? presetState(props.defaultRangeDays, props.today));
  const viewRef = useRef(view);
  const [loads, setLoads] = useState<Readonly<Record<number, TileLoad>>>({});
  const requests = useRef<Record<number, AbortController>>({});
  const [editing, setEditing] = useState(false);
  const [announcement, setAnnouncement] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  const [active, setActive] = useState<{ id: number; size: string | null } | null>(null);
  const keyboardStart = useRef<{ id: number; layout: readonly Place[] } | null>(null);
  const [picker, setPicker] = useState<{ items: readonly PickerItem[] | null; error: string | null; busy: boolean } | null>(null);
  const [removing, setRemoving] = useState<{ tile: DashboardTile; busy: boolean; error: string | null } | null>(null);
  const propertiesOf = useRef<number | null>(null);
  const addButton = useRef<HTMLDivElement>(null);
  const { width, containerRef, mounted } = useContainerWidth();
  const narrow = mounted && width < NARROW;
  const movable = editing && !narrow;

  /** Loads one tile for a range and filters; a newer load of the same tile makes an older answer stale. */
  const loadTile = useCallback(async (tile: DashboardTile, state: ViewState) => {
    requests.current[tile.id]?.abort();
    const controller = new AbortController();
    requests.current[tile.id] = controller;
    setLoads((current) => ({ ...current, [tile.id]: { status: "loading" } }));
    // A tile gets only the filters it reads; the server checks each value again.
    const filters = Object.fromEntries(tile.filters.filter((id) => state.filters[id]).map((id) => [id, state.filters[id]]));
    let load: TileLoad;
    try {
      const answer = await executeCommand<LoadTileResult, object>("LoadTile", { tileId: tile.id, from: state.from, to: state.to, filters }, undefined, controller);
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
    sessionStorage.setItem(stateKey(props.dashboardId), JSON.stringify(next));
    reload.forEach((tile) => void loadTile(tile, next));
  };

  useEffect(() => {
    props.tiles.forEach((tile) => void loadTile(tile, viewRef.current));
    const pending = requests.current;
    return () => Object.values(pending).forEach((controller) => controller.abort());
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Back from the properties dialog: re-read the tiles and reload only those whose settings changed, then return focus to the opener.
  useEffect(() => {
    const tileId = propertiesOf.current;
    if (location.pathname !== basePath || tileId === null) {
      return;
    }
    propertiesOf.current = null;
    void (async () => {
      const answer = await executeCommand<{ tiles: DashboardTile[] }>("ListTiles").catch(() => undefined);
      if (answer) {
        const before = new Map(tiles.map((tile) => [tile.id, tile.lastModified]));
        setTiles(answer.tiles);
        answer.tiles.filter((tile) => before.get(tile.id) !== tile.lastModified).forEach((tile) => void loadTile(tile, viewRef.current));
      }
      (document.querySelector<HTMLElement>(`[data-properties="${tileId}"]`) ?? document.getElementById(`rp-tile-box-${tileId}`))?.focus();
    })();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [location.pathname]);

  const tileById = useMemo(() => new Map(tiles.map((tile) => [tile.id, tile])), [tiles]);

  /** Saves a settled layout; on refusal puts back the last saved one and shows the server's reason. */
  const saveLayout = async (next: readonly Place[]) => {
    setLayout(next);
    if (sameLayout(next, saved.current)) {
      return;
    }
    const answer = await executeCommand<ChangeResult, object>("SaveLayout", { tiles: next.map((tile) => ({ tileId: tile.id, x: tile.x, y: tile.y, width: tile.w, height: tile.h })) })
      .catch(() => undefined);
    if (answer?.saved) {
      saved.current = next;
      setProblem(null);
    } else {
      setLayout(saved.current);
      setGridVersion((version) => version + 1);
      setProblem(answer?.message ?? "The layout couldn't be saved.");
    }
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
    void saveLayout(next);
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

  /** Saves an unfinished keyboard change when focus leaves the tile's handles. */
  const onHandleBlur = () => {
    if (keyboardStart.current) {
      keyboardStart.current = null;
      void saveLayout(layout);
    }
  };

  const openPicker = async () => {
    setEditing(true);
    setPicker({ items: null, error: null, busy: false });
    const answer = await executeCommand<{ items: PickerItem[] }>("ListComponents").catch(() => undefined);
    setPicker((current) => current && (answer ? { ...current, items: answer.items } : { ...current, error: "The list couldn't be loaded." }));
  };

  const addTile = async (identifier: string) => {
    setPicker((current) => current && { ...current, busy: true, error: null });
    const answer = await executeCommand<{ tile: DashboardTile | null; message: string | null }, object>("AddTile", { componentIdentifier: identifier }).catch(() => undefined);
    if (!answer?.tile) {
      setPicker((current) => current && { ...current, busy: false, error: answer?.message ?? "The tile couldn't be added." });
      return;
    }
    const tile = answer.tile;
    setPicker(null);
    setTiles((current) => [...current, tile]);
    setLayout((current) => [...current, placeOf(tile)]);
    saved.current = [...saved.current, placeOf(tile)];
    void loadTile(tile, viewRef.current);
    setAnnouncement(`Added ${tile.title} at column ${tile.x + 1}, row ${tile.y + 1}`);
  };

  const removeTile = async () => {
    if (!removing) {
      return;
    }
    const tile = removing.tile;
    setRemoving({ ...removing, busy: true, error: null });
    const answer = await executeCommand<ChangeResult, object>("RemoveTile", { tileId: tile.id }).catch(() => undefined);
    if (!answer?.saved) {
      setRemoving({ tile, busy: false, error: answer?.message ?? "The tile couldn't be removed." });
      return;
    }
    setRemoving(null);
    setTiles((current) => current.filter((item) => item.id !== tile.id));
    setLayout((current) => current.filter((item) => item.id !== tile.id));
    saved.current = saved.current.filter((item) => item.id !== tile.id);
    setAnnouncement(`Removed ${tile.title}`);
    // The opener is gone with the tile, so focus moves to Add tile.
    addButton.current?.querySelector("button")?.focus();
  };

  const openProperties = (tile: DashboardTile) => {
    propertiesOf.current = tile.id;
    navigate(`${basePath}/${tile.id}`);
  };

  const renderTile = (tile: DashboardTile) => (
    <Tile
      tile={tile}
      load={loads[tile.id]}
      editing={editing}
      movable={movable}
      canUpdate={props.canUpdate}
      hints={[
        ...(tile.filteredByDate ? [] : ["Not filtered by date range"]),
        ...props.filters.filter((filter) => !tile.filters.includes(filter.identifier)).map((filter) => `Not filtered by ${filter.displayName}`),
      ]}
      from={view.from}
      to={view.to}
      today={props.today}
      active={active?.id === tile.id}
      sizeTip={active?.id === tile.id ? active.size : null}
      hintId={HINT_ID}
      onRetry={() => void loadTile(tile, viewRef.current)}
      onProperties={() => openProperties(tile)}
      onRemove={() => setRemoving({ tile, busy: false, error: null })}
    />
  );

  const rows = Math.max(0, ...layout.map((tile) => tile.y + tile.h)) + (movable ? 2 : 0);
  const gridLayout: Layout = layout.map((tile) => ({ i: String(tile.id), x: tile.x, y: tile.y, w: tile.w, h: tile.h, minW: tile.minW, minH: tile.minH, maxW: COLUMNS }));

  // Child pages, such as the tile properties dialog, render through the placeholder's routes.
  return (
    <RoutingContentPlaceholder>
    <div className="rp-page">
      <style>{STYLES}</style>
      <div className="rp-head">
        <h1>{props.name}</h1>
        {props.canUpdate && (editing ? (
          <>
            <Button label="Done" color={ButtonColor.Secondary} onClick={() => setEditing(false)} />
            <Button label="Add tile" icon="xp-plus" color={ButtonColor.Primary} onClick={() => void openPicker()} ref={addButton} />
          </>
        ) : (
          <Button label="Edit dashboard" icon="xp-edit" color={ButtonColor.Secondary} onClick={() => setEditing(true)} />
        ))}
      </div>
      <FilterBar
        state={view}
        today={props.today}
        maxRangeDays={props.maxRangeDays}
        filters={props.filters}
        onRange={(next) => applyView(next, tiles)}
        onFilter={(identifier, value) => {
          const filters = { ...view.filters };
          if (value === null) {
            delete filters[identifier];
          } else {
            filters[identifier] = value;
          }
          applyView({ ...view, filters }, tiles.filter((tile) => tile.filters.includes(identifier)));
        }}
      />
      {movable && (
        <p id={HINT_ID} className="rp-hint">
          <Icon name="xp-i-circle" /> To move a tile with the keyboard, focus its move handle and press the
          <span className="rp-kbd">←</span> <span className="rp-kbd">↑</span> <span className="rp-kbd">→</span> <span className="rp-kbd">↓</span> keys.
          Press <span className="rp-kbd">Shift</span> + arrow keys to resize it. Press <span className="rp-kbd">Esc</span> to undo the keyboard change.
        </p>
      )}
      {narrow && props.canUpdate && (
        <Callout type={CalloutType.QuickTip} placement={CalloutPlacementType.OnDesk}>
          Tiles are shown in one column. To move or resize tiles, use a window at least 996 px wide.
        </Callout>
      )}
      {problem && <NotificationBarAlert onDismiss={() => setProblem(null)}>{problem}</NotificationBarAlert>}
      <div role="status" aria-live="polite" className="rp-sr">{announcement}</div>
      <div ref={containerRef as never}>
        {tiles.length === 0 ? (
          <div className="rp-empty">
            <strong>This dashboard has no tiles yet</strong>
            {props.canUpdate && (
              <>
                <span className="rp-mut" style={{ maxWidth: 480 }}>Add tiles to show data from the data sources you can use.</span>
                <Button label="Add tile" icon="xp-plus" color={ButtonColor.Secondary} onClick={() => void openPicker()} />
              </>
            )}
          </div>
        ) : !mounted ? null : narrow ? (
          <div className="rp-stack">
            {readingOrder(layout).map((item) => tileById.get(item.id) && (
              <div key={item.id} style={{ height: item.h * ROW_HEIGHT + (item.h - 1) * GAP }}>{renderTile(tileById.get(item.id)!)}</div>
            ))}
          </div>
        ) : (
          <div className="rp-grid" style={{ minHeight: rows * (ROW_HEIGHT + GAP) - GAP }}>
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
              resizeConfig={{ enabled: movable, handles: ["se"], handleComponent: (_axis, ref) => <ResizeHandle ref={ref as Ref<HTMLButtonElement>} /> }}
              onDragStart={(_, item) => item && setActive({ id: Number(item.i), size: null })}
              onDragStop={(_, __, item) => settle(item, false)}
              onResize={(_, __, item) => item && setActive({ id: Number(item.i), size: `${item.w} × ${item.h}` })}
              onResizeStop={(_, __, item) => settle(item, true)}
            >
              {/* The DOM follows the saved layout in reading order (row, then column), as the narrow layout does; it doesn't reorder during a
                  keyboard move, which would take focus off the handle. */}
              {readingOrder(saved.current).map((item) => tileById.get(item.id) && (
                <div key={String(item.id)} data-title={tileById.get(item.id)!.title}
                  onKeyDown={(event) => (event.target as HTMLElement).closest(".rp-move, .rp-rhandle") && onHandleKey(event, item.id)}
                  onBlur={(event) => (event.target as HTMLElement).closest(".rp-move, .rp-rhandle") && onHandleBlur()}>
                  {renderTile(tileById.get(item.id)!)}
                </div>
              ))}
            </GridLayout>
          </div>
        )}
      </div>
      <PickerDialog
        isOpen={picker !== null}
        items={picker?.items ?? null}
        error={picker?.error ?? null}
        busy={picker?.busy ?? false}
        onAdd={(identifier) => void addTile(identifier)}
        onClose={() => setPicker(null)}
      />
      <Dialog
        isOpen={removing !== null}
        headline="Remove tile"
        headerCloseButton={{ tooltipText: "Close" }}
        isDismissable={!removing?.busy}
        actionInProgress={removing?.busy}
        onClose={() => setRemoving(null)}
        notificationBar={removing?.error ? <NotificationBarAlert>{removing.error}</NotificationBarAlert> : undefined}
        cancelAction={{ label: "Cancel", onClick: () => setRemoving(null), disabled: removing?.busy }}
        confirmAction={{ label: "Remove", destructive: true, inProgress: removing?.busy, onClick: () => void removeTile() }}
      >
        <p style={{ margin: 0 }}>Remove “{removing?.tile.title}” from this dashboard? Its settings are deleted.</p>
      </Dialog>
    </div>
    </RoutingContentPlaceholder>
  );
};
