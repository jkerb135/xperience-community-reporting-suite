import { useState, type ReactNode } from "react";
import { Button, ButtonColor, ButtonSize, Icon, Spinner } from "@kentico/xperience-admin-components";
import { FilterNote, FilterNoteLabel } from "./FilterNote.tsx";
import type { Spot } from "./links.ts";
import { rangeText } from "./range.ts";
import { SolidIcon } from "./SolidIcon.tsx";
import { TileBody, type TileBodyProps } from "./TileBody.tsx";
import { TileDescription } from "./TileDescription.ts";
import { text } from "./texts.ts";
import type { DashboardTile, LoadTileResult, ReportResult } from "./types.ts";

/** Where a tile's load stands: running, failed in transit, or answered by the server. */
export type TileLoad =
  | { readonly status: "loading" }
  | { readonly status: "failed" }
  | { readonly status: "done"; readonly answer: LoadTileResult; readonly result: ReportResult | null };

interface TileProps {
  readonly tile: DashboardTile;
  readonly load: TileLoad | undefined;
  /** Edit mode: the Page Builder-style bar and the resize corner. */
  readonly editing: boolean;
  /** Whether moving and resizing are on: edit mode on a wide enough canvas. */
  readonly movable: boolean;
  readonly canUpdate: boolean;
  readonly canExport: boolean;
  /** Lines such as "Not filtered by X" for the dashboard filters the tile doesn't follow, or always uses the same values of. */
  readonly hints: readonly string[];
  /** How many dashboard filters in use the tile doesn't apply. */
  readonly ignored: number;
  /** Whether no view shows the tile, which only its editors need to know. */
  readonly inNoView: boolean;
  readonly from: string;
  readonly to: string;
  readonly today: string;
  /** Whether the tile is being dragged or resized, which keeps its bar shown. */
  readonly active: boolean;
  /** The size shown while resizing, as "4 × 6". */
  readonly sizeTip: string | null;
  /** The id of the keyboard hint that describes the move handle. */
  readonly hintId: string;
  readonly onRetry: () => void;
  /** Downloads the tile as a CSV file; settles when done or refused. */
  readonly onExport: () => Promise<void>;
  readonly onProperties: () => void;
  /**
   * Offers the filters the dashboard could get for this tile.
   * @param at Where in the window to offer them.
   */
  readonly onAddFilter: (at: Spot) => void;
  readonly onRemove: () => void;
  /** Whether a chart shows its values as a table instead. */
  readonly asTable: boolean;
  /** Switches a chart between its drawing and its table. */
  readonly onAsTable: () => void;
  /** Whether the tile is drawn for paper: no buttons, charts without animation. */
  readonly printing?: boolean;
  readonly linkTo: TileBodyProps["linkTo"];
  readonly onSelect: TileBodyProps["onSelect"];
}

/** The pane of a tile that isn't showing data: an icon, a bold line, an explanation and at most one action. */
const State = ({ icon, tone, title, children, action, role }: { readonly icon?: string; readonly tone?: string; readonly title: string; readonly children?: ReactNode; readonly action?: ReactNode; readonly role?: "alert" | "status" }) => (
  <div className="rp-state" role={role}>
    {icon && <span className={tone} style={{ fontSize: 24 }}><Icon name={icon as never} /></span>}
    <strong>{title}</strong>
    {children && <span>{children}</span>}
    {action}
  </div>
);

/** A dashboard tile: its heading and actions, filter hints, and its data or the state that stands in for it. */
export const Tile = (props: TileProps) => {
  const { tile, load, editing, canUpdate, asTable } = props;
  const [exporting, setExporting] = useState(false);
  const headingId = `rp-tile-${tile.id}`;
  const descriptionId = `rp-tile-description-${tile.id}`;
  const result = load?.status === "done" ? load.result : null;
  const isChart = result?.shape === "series" || result?.shape === "breakdown" || result?.shape === "grouped";
  const needsConfiguration = load?.status === "done" && load.answer.state === "NeedsConfiguration";

  const body = (): ReactNode => {
    if (tile.isHidden) {
      return <State icon="xp-lock" title={text("tile.hidden")}>{text("tile.hidden.explanation")}</State>;
    }
    if (!load || load.status === "loading") {
      return <State role="status" title={text("tile.loading")}><Spinner /></State>;
    }
    if (load.status === "failed" || load.answer.state === "Error" || load.answer.state === "InvalidRequest") {
      return (
        <State role="alert" icon="xp-exclamation-triangle" tone="rp-bad" title={text("tile.failed")}
          action={<Button label={text("tile.retry")} color={ButtonColor.Tertiary} size={ButtonSize.S} onClick={props.onRetry} />}>
          {text("tile.failed.explanation")}
        </State>
      );
    }
    switch (load.answer.state) {
      case "NotFound":
        // The server doesn't tell a removed tile from one the user has no access to, so neither does the text.
        return (
          <State icon="xp-lock" title={text("tile.missing")}>
            {canUpdate ? text("tile.missing.editor") : text("tile.missing.reader")}
          </State>
        );
      case "NotAvailable":
        return <State icon="xp-ban-sign" title={text("tile.notavailable")} />;
      case "Unregistered":
        return (
          <State icon="xp-chain-broken" title={text("tile.unregistered")}
            action={canUpdate ? <Button label={text("tile.remove")} icon="xp-bin" color={ButtonColor.Tertiary} size={ButtonSize.S} onClick={props.onRemove} /> : undefined}>
            {canUpdate && load.answer.componentIdentifier ? <>{text("tile.identifier")} <span className="rp-code">{load.answer.componentIdentifier}</span></> : undefined}
          </State>
        );
      case "NeedsConfiguration":
        if (!canUpdate) {
          return <State icon="xp-exclamation-triangle" tone="rp-warn" title={text("tile.notconfigured")}>{text("tile.notconfigured.explanation")}</State>;
        }
        return (
          <State icon="xp-exclamation-triangle" tone="rp-warn" title={text("tile.configure")}
            action={<Button label={text("tile.configure.button")} icon="xp-cogwheel" color={ButtonColor.Secondary} size={ButtonSize.S} onClick={props.onProperties} />}>
            {text("tile.configure.explanation")}
          </State>
        );
    }
    if (!result) {
      return <State role="alert" icon="xp-exclamation-triangle" tone="rp-bad" title={text("tile.failed")} />;
    }
    if (result.shape === "empty") {
      return result.dependsOnRange
        ? <State icon="xp-graph" title={result.message.replace(/\.$/, "")}>{result.hint ? `${rangeText(props.from, props.to)}. ${result.hint}` : text("tile.empty", { range: rangeText(props.from, props.to) })}</State>
        : <State icon="xp-graph" title={result.message}>{result.hint}</State>;
    }
    return <TileBody tile={tile} result={result} from={props.from} to={props.to} today={props.today} asTable={asTable} printing={props.printing === true} linkTo={props.linkTo} onSelect={props.onSelect} />;
  };

  const tableToggle = isChart && (
    <button className="rp-ib" type="button" aria-pressed={asTable} aria-label={text("tile.astable.label", { title: tile.title })} title={text("tile.astable")} onClick={props.onAsTable}>
      {editing ? <SolidIcon name="table" /> : <Icon name="xp-table" />}
    </button>
  );
  const exportButton = props.canExport && result && result.shape !== "empty" && result.shape !== "text" && (
    // aria-disabled instead of disabled keeps the focus on the button while the file is made.
    <button className="rp-ib" type="button" aria-label={text("tile.export.label", { title: tile.title })} title={text("tile.export")} aria-disabled={exporting}
      onClick={() => {
        if (!exporting) {
          setExporting(true);
          void props.onExport().finally(() => setExporting(false));
        }
      }}>
      {editing ? <SolidIcon name="export" /> : <Icon name="xp-arrow-down-line" />}
    </button>
  );

  const hasNote = props.hints.length > 0 && !props.printing;

  return (
    <section
      id={`rp-tile-box-${tile.id}`}
      // While tiles can be moved, the tile itself is the keyboard target for moving and resizing.
      tabIndex={props.movable ? 0 : -1}
      aria-describedby={[tile.description && descriptionId, props.movable && props.hintId].filter(Boolean).join(" ") || undefined}
      className={`rp-tile${editing ? " rp-ed" : ""}${props.active ? " rp-active" : ""}${needsConfiguration ? " rp-needs" : ""}`}
      aria-labelledby={headingId}
    >
      {editing && (
        <div className="rp-pbbar">
          {props.movable && (
            // A pointer-only drag grip: keyboard users move the focused tile with the arrow keys.
            <span className="rp-ib rp-move" aria-hidden="true">
              <SolidIcon name="move" />
            </span>
          )}
          {/* A visual copy of the title; the tile's name comes from its h2. */}
          <span className="rp-t" title={tile.title} aria-hidden="true">{tile.title}</span>
          {hasNote && <FilterNote lines={props.hints} ignored={props.ignored} />}
          {tableToggle}
          {!tile.isHidden && (
            <button className="rp-ib" type="button" aria-label={text("tile.properties.label", { title: tile.title })} title={text("tile.properties")} data-properties={tile.id} onClick={props.onProperties}>
              <SolidIcon name="properties" />
            </button>
          )}
          {!tile.isHidden && !tile.isStatic && (
            <button className="rp-ib" type="button" aria-label={text("tile.addfilter.label", { title: tile.title })} title={text("tile.addfilter")} data-add-filter={tile.id}
              onClick={(event) => {
                const box = event.currentTarget.getBoundingClientRect();
                props.onAddFilter({ x: box.left, y: box.bottom + 4 });
              }}>
              <SolidIcon name="filter" />
            </button>
          )}
          {exportButton}
          <button className="rp-ib" type="button" aria-label={text("tile.remove.label", { title: tile.title })} title={text("tile.remove.button")} data-remove={tile.id} onClick={props.onRemove}>
            <SolidIcon name="remove" />
          </button>
        </div>
      )}
      <div className="rp-thead">
        <h2 id={headingId}>{tile.title}</h2>
        {!editing && <div className="rp-tact">{tableToggle}{exportButton}</div>}
        {/* While editing, the bar that covers this row has the button. */}
        {hasNote && (editing ? <span className="rp-note-button" aria-hidden="true"><FilterNoteLabel ignored={props.ignored} /></span> : <FilterNote lines={props.hints} ignored={props.ignored} />)}
      </div>
      {tile.description && <TileDescription id={descriptionId} text={tile.description} />}
      {/* Paper has nothing to point at, so it gets every line. */}
      {[...(props.inNoView ? [text("tile.hint.noview")] : []), ...(props.printing ? props.hints : [])].map((hint) => (
        <div key={hint} className="rp-thint"><Icon name="xp-i-circle" />{hint}</div>
      ))}
      <div className="rp-tbody">{body()}</div>
      {props.sizeTip && <span className="rp-sizetip" aria-hidden="true">{props.sizeTip}</span>}
    </section>
  );
};
