import { useState, type ReactNode } from "react";
import { Button, ButtonColor, ButtonSize, Icon, Spinner } from "@kentico/xperience-admin-components";
import { rangeText } from "./range.ts";
import { SolidIcon } from "./SolidIcon.tsx";
import { TileBody, type TileBodyProps } from "./TileBody.tsx";
import { TileDescription } from "./TileDescription.ts";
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
  /** Lines such as "Not filtered by X" for the dashboard filters the tile doesn't follow. */
  readonly hints: readonly string[];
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
  readonly onRemove: () => void;
  /** Whether a chart shows its values as a table instead. */
  readonly asTable: boolean;
  /** Switches a chart between its drawing and its table. */
  readonly onAsTable: () => void;
  /** Whether the tile is drawn for paper: no buttons, charts without animation. */
  readonly printing?: boolean;
  /** Gives what selecting a chart item does for a filter; null when charts don't link, as in edit mode and on paper. */
  readonly linkTo: TileBodyProps["linkTo"];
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
  const isChart = result?.shape === "series" || result?.shape === "breakdown";
  const needsConfiguration = load?.status === "done" && load.answer.state === "NeedsConfiguration";

  const body = (): ReactNode => {
    if (tile.isHidden) {
      return <State icon="xp-lock" title="Hidden from you">You don't have permission to see this data. The tile shows only to people who have it.</State>;
    }
    if (!load || load.status === "loading") {
      return <State role="status" title="Loading…"><Spinner /></State>;
    }
    if (load.status === "failed" || load.answer.state === "Error" || load.answer.state === "InvalidRequest") {
      return (
        <State role="alert" icon="xp-exclamation-triangle" tone="rp-bad" title="This tile couldn't load"
          action={<Button label="Try again" color={ButtonColor.Tertiary} size={ButtonSize.S} onClick={props.onRetry} />}>
          Try again. If it keeps failing, ask your administrator to check the event log.
        </State>
      );
    }
    switch (load.answer.state) {
      case "NotFound":
        // The server doesn't tell a removed tile from one the user has no access to, so neither does the text.
        return (
          <State icon="xp-lock" title="You can't see this tile's data">
            {canUpdate ? "You don't have access to everything it reads, or it was removed. Limit what it reads in its properties, or take it out." : "You don't have access to it, or it was removed."}
          </State>
        );
      case "NotAvailable":
        return <State icon="xp-ban-sign" title="Not available with this site's marketing setup" />;
      case "Unregistered":
        return (
          <State icon="xp-chain-broken" title="This data source is no longer available"
            action={canUpdate ? <Button label="Remove tile" icon="xp-bin" color={ButtonColor.Tertiary} size={ButtonSize.S} onClick={props.onRemove} /> : undefined}>
            {canUpdate && load.answer.componentIdentifier ? <>Identifier: <span className="rp-code">{load.answer.componentIdentifier}</span></> : undefined}
          </State>
        );
      case "NeedsConfiguration":
        return (
          <State icon="xp-exclamation-triangle" tone="rp-warn" title="Configure this tile"
            action={<Button label="Configure" icon="xp-cogwheel" color={ButtonColor.Secondary} size={ButtonSize.S} onClick={props.onProperties} />}>
            Some of its settings are missing or no longer valid.
          </State>
        );
    }
    if (!result) {
      return <State role="alert" icon="xp-exclamation-triangle" tone="rp-bad" title="This tile couldn't load" />;
    }
    if (result.shape === "empty") {
      // The library's own no-data message gets the range; a widget's message shows as written.
      return result.message === "No data for this range."
        ? <State icon="xp-graph" title="No data for this range">{rangeText(props.from, props.to)}. Try a longer range.</State>
        : <State icon="xp-graph" title={result.message} />;
    }
    return <TileBody tile={tile} result={result} from={props.from} to={props.to} today={props.today} asTable={asTable} printing={props.printing === true} linkTo={props.linkTo} />;
  };

  const tableToggle = isChart && (
    <button className="rp-ib" type="button" aria-pressed={asTable} aria-label={`Show ${tile.title} as table`} title="Show as table" onClick={props.onAsTable}>
      {editing ? <SolidIcon name="table" /> : <Icon name="xp-table" />}
    </button>
  );
  const exportButton = props.canExport && result && result.shape !== "empty" && (
    // aria-disabled instead of disabled keeps the focus on the button while the file is made.
    <button className="rp-ib" type="button" aria-label={`Export ${tile.title} as CSV`} title="Export CSV" aria-disabled={exporting}
      onClick={() => {
        if (!exporting) {
          setExporting(true);
          void props.onExport().finally(() => setExporting(false));
        }
      }}>
      {editing ? <SolidIcon name="export" /> : <Icon name="xp-arrow-down-line" />}
    </button>
  );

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
          {tableToggle}
          {!tile.isHidden && (
            <button className="rp-ib" type="button" aria-label={`Properties of ${tile.title}`} title="Properties" data-properties={tile.id} onClick={props.onProperties}>
              <SolidIcon name="properties" />
            </button>
          )}
          {exportButton}
          <button className="rp-ib" type="button" aria-label={`Remove ${tile.title}`} title="Remove" data-remove={tile.id} onClick={props.onRemove}>
            <SolidIcon name="remove" />
          </button>
        </div>
      )}
      <div className="rp-thead">
        <h2 id={headingId}>{tile.title}</h2>
        {!editing && <div className="rp-tact">{tableToggle}{exportButton}</div>}
      </div>
      {tile.description && <TileDescription id={descriptionId} text={tile.description} />}
      {props.hints.map((hint) => (
        <div key={hint} className="rp-thint"><Icon name="xp-i-circle" />{hint}</div>
      ))}
      <div className="rp-tbody">{body()}</div>
      {props.sizeTip && <span className="rp-sizetip" aria-hidden="true">{props.sizeTip}</span>}
    </section>
  );
};
