import { Icon } from "@kentico/xperience-admin-components";
import type { ReactNode } from "react";
import { Chart, type ChartData } from "./Chart.tsx";
import type { ChartLink } from "./charts.ts";
import { change, dayText, formatValue } from "./format.ts";
import { colorOf, OTHER_LABEL } from "./palette.ts";
import { addDays, rangeText } from "./range.ts";
import type { DashboardTile, ReportFormat, ReportResult } from "./types.ts";

export interface TileBodyProps {
  readonly tile: DashboardTile;
  readonly result: Exclude<ReportResult, { shape: "empty" }>;
  readonly from: string;
  readonly to: string;
  readonly today: string;
  /** Whether a chart shows its values as a table instead. */
  readonly asTable: boolean;
  /** Whether the tile is drawn for paper: charts without animation. */
  readonly printing: boolean;
  /** Gives what selecting a chart item does for the filter its items stand for; null when the page doesn't offer that filter or charts don't link. */
  readonly linkTo: ((filter: string) => TileLink | null) | null;
}

/** What selecting a chart item does, with the filter's chosen value. */
export type TileLink = ChartLink & { readonly current: string | undefined };

/**
 * A legend entry: a button that selects the item when it links to a filter, otherwise plain text.
 * @param props The entry's value of the link filter, the link, the class and the content.
 * @returns The entry.
 */
const LegendEntry = ({ filterValue, link, className, children }: {
  readonly filterValue: string | null | undefined;
  readonly link: TileLink | null;
  readonly className?: string;
  readonly children: ReactNode;
}) => link && filterValue
  ? (
    <button type="button" className={`rp-lgb${className ? ` ${className}` : ""}`} aria-pressed={link.current === filterValue}
      title={`Select to filter by ${link.name}`} onClick={() => link.select(filterValue)}>
      {children}
    </button>
  )
  : <span className={className}>{children}</span>;

/** A table of a tile's values in a focusable, labeled area that scrolls sideways and down; cells never wrap. */
const DataTable = ({ title, headers, rows }: { readonly title: string; readonly headers: readonly { readonly text: string; readonly numeric: boolean }[]; readonly rows: readonly (readonly string[])[] }) => (
  // The area is focusable so keyboard users can scroll it.
  // eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex
  <div className="rp-scroll" tabIndex={0} role="region" aria-label={`${title}, scrollable`}>
    <table className="rp-dt">
      <caption className="rp-sr">{title}</caption>
      <thead>
        <tr>{headers.map((header, index) => <th key={index} scope="col" className={header.numeric ? "rp-n" : undefined}>{header.text}</th>)}</tr>
      </thead>
      <tbody>
        {rows.map((row, index) => (
          <tr key={index}>{row.map((cell, column) => <td key={column} className={headers[column]?.numeric ? "rp-n" : undefined}>{cell}</td>)}</tr>
        ))}
      </tbody>
    </table>
  </div>
);

/** The legend of a Line chart: a swatch and name per series, wrapping as whole items; a linked series is a button that selects it. */
const Legend = ({ items, partial, link }: {
  readonly items: readonly { readonly name: string; readonly color: string; readonly filterValue?: string | null }[];
  readonly partial: boolean;
  readonly link: TileLink | null;
}) => (
  <div className="rp-legend">
    {items.map((item) => <LegendEntry key={item.name} filterValue={item.filterValue} link={link}><i className="rp-sw" style={{ background: item.color }} />{item.name}</LegendEntry>)}
    {partial && (
      <span>
        <svg width="18" height="4" aria-hidden="true"><line x1="0" y1="2" x2="18" y2="2" stroke="var(--color-text-low-emphasis)" strokeWidth="2" strokeDasharray="4 3" /></svg>
        Period not complete
      </span>
    )}
  </div>
);

/**
 * The last day of the period a point starts: the day itself, the Sunday of its week or the last day of its month.
 * @param day The point's day, the start of its period.
 * @param grain The period.
 * @returns The last day.
 */
const periodEnd = (day: string, grain: "Day" | "Week" | "Month") => {
  if (grain === "Day") {
    return day;
  }
  if (grain === "Week") {
    return addDays(day, 6);
  }
  const date = new Date(`${day}T00:00:00Z`);
  return new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1, 0)).toISOString().slice(0, 10);
};

/** The content of a loaded tile, drawn by the result's shape: a number with its change, lines, bars, a donut or a table. */
export const TileBody = ({ tile, result, from, to, today, asTable, printing, linkTo }: TileBodyProps) => {
  const filter = result.shape === "breakdown" || result.shape === "series" ? result.filter : null;
  const link = filter && linkTo ? linkTo(filter) : null;
  const format = (format: ReportFormat) => (value: number) => formatValue(value, format);

  if (result.shape === "kpi") {
    const delta = result.previousValue === null ? null : change(result.value, result.previousValue);
    const direction = delta === null || delta === 0 ? "none" : delta > 0 ? "up" : "down";
    return (
      <>
        <div className="rp-kpi">{formatValue(result.value, result.format)}</div>
        {result.previousValue !== null && (
          <div className={`rp-delta rp-${direction === "none" ? "mut" : direction}`}>
            {direction !== "none" && <Icon name={direction === "up" ? "xp-arrow-up" : "xp-arrow-down"} />}
            {delta !== null && <span><span className="rp-sr">{direction === "none" ? "no change" : direction} </span>{formatValue(Math.abs(delta), { kind: "Percent" })}</span>}
            <span className="rp-mut">vs previous period ({formatValue(result.previousValue, result.format)})</span>
          </div>
        )}
      </>
    );
  }

  if (result.shape === "table") {
    const footnote = tile.view?.kind === "Rows" ? `Showing ${result.rows.length} rows.` : null;
    return (
      <>
        <DataTable
          title={tile.title}
          headers={result.columns.map((column) => ({ text: column.header, numeric: column.format.kind !== "Text" }))}
          rows={result.rows.map((row) => row.map((cell, index) => formatValue(cell, result.columns[index].format)))}
        />
        {footnote && <div className="rp-tfoot">{footnote}</div>}
      </>
    );
  }

  if (result.shape === "series") {
    const grain = tile.view?.grain ?? "Day";
    const lines = result.series.map((line, index) => ({ name: line.name, color: colorOf(line.name, index), points: line.points, filterValue: link ? line.filterValue : null }));
    const days = [...new Set(result.series.flatMap((line) => line.points.map((point) => point.day)))].sort();
    if (asTable) {
      return (
        <DataTable
          title={tile.title}
          headers={[{ text: grain === "Day" ? "Day" : grain === "Week" ? "Week of" : "Month of", numeric: false }, ...lines.map((line) => ({ text: line.name, numeric: true }))]}
          rows={days.map((day) => [dayText(day, true), ...result.series.map((line) => {
            const point = line.points.find((item) => item.day === day);
            return point ? formatValue(point.value, result.format) : "–";
          })])}
        />
      );
    }
    const last = days[days.length - 1];
    const partialLast = last !== undefined && (periodEnd(last, grain) >= today || periodEnd(last, grain) > to);
    const first = days[0];
    const unit = grain.toLowerCase();
    const footnote = grain === "Day" ? null
      : `Grain: ${unit}${grain === "Week" ? " (Monday start)" : ""}.${first !== undefined && first < from ? ` First ${unit} partial: starts ${dayText(from)}.` : ""}`;
    const chart: ChartData = { kind: "line", lines, grain, partialLast };
    return (
      <>
        <Chart still={printing} data={chart} format={format(result.format)} link={link}
          summary={`Line chart of ${tile.title}, ${rangeText(from, to)}: ${lines.map((line) => line.name).join(", ")}. Use Show as table for the values.`} />
        <Legend items={lines} partial={partialLast} link={link} />
        {footnote && <div className="rp-tfoot">{footnote}</div>}
      </>
    );
  }

  const parts = result.rows.map((row, index) => ({ label: row.label, value: row.value, color: colorOf(row.label, index), filterValue: link ? row.filterValue : null }));
  const valueText = format(result.format);
  const total = parts.reduce((sum, part) => sum + part.value, 0);
  const share = (value: number) => (total === 0 ? "" : `${Math.round((value / total) * 100)}%`);
  const listed = parts.map((part) => `${part.label} ${valueText(part.value)}`).join(", ");
  if (asTable) {
    return (
      <DataTable
        title={tile.title}
        headers={[{ text: tile.view?.groupBy ?? "Group", numeric: false }, { text: "Value", numeric: true }, ...(result.display === "Donut" ? [{ text: "Share", numeric: true }] : [])]}
        rows={parts.map((part) => [part.label, valueText(part.value), ...(result.display === "Donut" ? [share(part.value)] : [])])}
      />
    );
  }
  if (result.display === "Donut") {
    return (
      <div className="rp-dn">
        <Chart still={printing} data={{ kind: "donut", parts, center: valueText(total) }} format={valueText} link={link} summary={`Donut chart of ${tile.title}: ${listed}.`} />
        <div className="rp-lg">
          {parts.map((part) => (
            <LegendEntry key={part.label} filterValue={part.filterValue} link={link} className="rp-lg-row">
              <i className="rp-sw" style={{ background: part.color }} />
              <span className="rp-lg-name">{part.label}</span>
              <span className="rp-lg-val">{valueText(part.value)} · {share(part.value)}</span>
            </LegendEntry>
          ))}
        </div>
      </div>
    );
  }
  const folded = parts.some((part) => part.label === OTHER_LABEL);
  return (
    <>
      <Chart still={printing} data={{ kind: "bar", parts }} format={valueText} link={link} summary={`Bar chart of ${tile.title}: ${listed}.`} />
      {folded && tile.view && <div className="rp-tfoot">Top {tile.view.topN} by {tile.view.groupBy ?? "group"}, the rest in Other.</div>}
    </>
  );
};
