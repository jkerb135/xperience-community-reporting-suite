import { Icon } from "@kentico/xperience-admin-components";
import { Fragment, useEffect, useState, type ReactNode } from "react";
import { Chart, type ChartData } from "./Chart.tsx";
import { DataTable } from "./DataTable.tsx";
import { change, dayText, formatValue, periodText, withShare } from "./format.ts";
import { colorOf } from "./palette.ts";
import { canSelect, selectHint, spotBelow, type ChartItem, type ChartLink, type Spot } from "./links.ts";
import { periodEnd, periodOf, rangeText } from "./range.ts";
import { funnelSteps, leavesOut, placesOf, sharesOf, splitMap } from "./shapes.ts";
import { text } from "./texts.ts";
import type { DashboardTile, Grain, ReportFormat, ReportResult } from "./types.ts";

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
  /** Gives the filter a chart's items stand for; null when the page doesn't offer that filter. */
  readonly linkTo: (filter: string) => TileLink | null;
  /** Does what a selected number or chart item offers; null when nothing can be selected, as in edit mode and on paper. */
  readonly onSelect: ((choice: TileChoice, at: Spot) => void) | null;
}

/** The filter a chart's items stand for. */
export interface TileLink {
  /** Its name, as the Filters panel shows it. */
  readonly name: string;
  /** Its value when only one is chosen, which selecting it again takes out. */
  readonly current: string | undefined;
  /**
   * Sets the filter to an item's value, or back to All when it already has it.
   * @param value The item's value.
   * @param label The value's name.
   */
  readonly select: (value: string, label: string) => void;
}

/** What was selected: a chart item or a number, and what it offers. */
export interface TileChoice {
  /** The item's name; null for a number. */
  readonly label: string | null;
  /** The filter, and the value to set with its name; null when the item doesn't filter. */
  readonly filter: { readonly link: TileLink; readonly value: string; readonly label: string } | null;
  /** What the server finds the records by; null when there are none to show. */
  readonly recordsKey: string | null;
  /** The days the item covers: the tile's range, or a point's period in it. */
  readonly from: string;
  readonly to: string;
}

/** What selecting an item does, and the filter value that is in use. */
type BodyLink = ChartLink & { readonly current: string | undefined };

/**
 * A legend entry, or a value of a tile shown as a table: a button when its item can be selected, otherwise plain text.
 * @param props The entry's item, what selecting does, the class and the content.
 * @returns The entry.
 */
const LegendEntry = ({ item, link, className, children }: {
  readonly item: ChartItem;
  readonly link: BodyLink | null;
  readonly className?: string;
  readonly children: ReactNode;
}) => link && canSelect(item)
  ? (
    <button type="button" className={`rp-lgb${className ? ` ${className}` : ""}`} aria-pressed={item.filterValue ? link.current === item.filterValue : undefined}
      aria-haspopup={item.filterValue && item.recordsKey ? "menu" : undefined}
      title={selectHint(item, link.filter)} onClick={(event) => link.select(item, spotBelow(event.currentTarget))}>
      {children}
    </button>
  )
  : <span className={className}>{children}</span>;

/** The legend of lines or of the parts of bars: a swatch and name per series, wrapping as whole items; a series that can be selected is a button. */
const Legend = ({ items, partial, link }: {
  readonly items: readonly { readonly name: string; readonly color: string; readonly filterValue?: string | null; readonly recordsKey?: string | null }[];
  readonly partial: boolean;
  readonly link: BodyLink | null;
}) => (
  <div className="rp-legend">
    {items.map((item) => <LegendEntry key={item.name} item={{ ...item, label: item.name }} link={link}><i className="rp-sw" style={{ background: item.color }} />{item.name}</LegendEntry>)}
    {partial && (
      <span>
        <svg width="18" height="4" aria-hidden="true"><line x1="0" y1="2" x2="18" y2="2" stroke="var(--color-text-low-emphasis)" strokeWidth="2" strokeDasharray="4 3" /></svg>
        {text("chart.partial")}
      </span>
    )}
  </div>
);

/**
 * A world map of a breakdown's countries, with the rows it can't shade listed under it. Waits for the map's outlines, which say which
 * countries it has.
 * @param props The tile's title, the rows in the order to list them, the value formatter, the link and whether it is drawn for paper.
 * @returns The map and its list; nothing until the outlines have loaded.
 */
const MapBody = ({ title, rows, valueText, link, printing }: {
  readonly title: string;
  readonly rows: readonly (ChartItem & { readonly value: number; readonly countryCode?: string | null })[];
  readonly valueText: (value: number) => string;
  readonly link: BodyLink | null;
  readonly printing: boolean;
}) => {
  const [known, setKnown] = useState<ReadonlySet<string> | null>(null);
  useEffect(() => {
    let live = true;
    import(/* webpackChunkName: "map" */ "./map.ts").then((map) => {
      if (live) {
        setKnown(map.worldCodes);
      }
    });
    return () => {
      live = false;
    };
  }, []);
  if (!known) {
    return null;
  }
  const { placed, unplaced } = splitMap(rows, known);
  const parts = placed.map((row) => ({ label: row.label, value: row.value, countryCode: row.countryCode!, filterValue: row.filterValue, recordsKey: row.recordsKey }));
  const [before, after] = text("chart.map.unplaced", { values: "\n" }).split("\n");
  return (
    <>
      <Chart still={printing} data={{ kind: "map", parts }} format={valueText} link={link}
        summary={text("chart.map.summary", { title, count: parts.length })} />
      {unplaced.length > 0 && (
        <div className="rp-tfoot">
          {before}
          {unplaced.map((row, index) => <Fragment key={index}>{index > 0 && " · "}<LegendEntry item={row} link={link}>{row.label} {valueText(row.value)}</LegendEntry></Fragment>)}
          {after}
        </div>
      )}
    </>
  );
};

/**
 * Says what period the points, bars or columns of a chart stand for, and whether the first one starts before the range.
 * @param grain The period.
 * @param first The start of the first period; undefined for none.
 * @param from The range's first day.
 * @returns The sentences; none for days.
 */
const periodNotes = (grain: Grain, first: string | undefined, from: string) => {
  const isWeek = grain === "Week";
  return grain === "Day" ? [] : [
    isWeek ? text("chart.grain.week") : text("chart.grain.month"),
    ...(first !== undefined && first < from ? [isWeek ? text("chart.partial.week", { day: dayText(from) }) : text("chart.partial.month", { day: dayText(from) })] : []),
  ];
};

/** The content of a loaded tile, drawn by the result's shape: a number with its change, lines, bars, columns, a donut, a funnel, a map or a table. */
export const TileBody = ({ tile, result, from, to, today, asTable, printing, linkTo, onSelect }: TileBodyProps) => {
  const filter = result.shape === "breakdown" || result.shape === "series" || result.shape === "grouped" ? result.filter : null;
  const filterLink = filter && onSelect ? linkTo(filter) : null;
  const grain = result.shape === "series" || result.shape === "breakdown" || result.shape === "grouped" ? result.grain : "Day";
  /** Gives what selecting an item does when its value belongs to a filter; null for items without one. */
  const selectFor = (tileLink: TileLink | null) => ({ label, filterValue, filterLabel, recordsKey, day }: Omit<ChartItem, "label"> & { readonly label: string | null }, at: Spot) => onSelect?.({
    label,
    filter: tileLink && filterValue ? { link: tileLink, value: filterValue, label: filterLabel ?? label ?? filterValue } : null,
    recordsKey: recordsKey ?? null,
    ...(day === undefined ? { from, to } : periodOf(day, grain, from, to)),
  }, at);
  const select = selectFor(filterLink);
  const bodyLink = (tileLink: TileLink | null): BodyLink | null => onSelect ? { filter: tileLink?.name ?? null, current: tileLink?.current, select: selectFor(tileLink) } : null;
  const link = bodyLink(filterLink);
  /** Gives what an item offers here: its filter only while the page offers that filter, and nothing where nothing can be selected; and its period, if it is one. */
  const offered = (item: Pick<ChartItem, "filterValue" | "recordsKey"> & { readonly day?: string | null }) =>
    ({ filterValue: filterLink ? item.filterValue : null, recordsKey: onSelect ? item.recordsKey : null, day: item.day ?? undefined });
  /** Tells whether a chart's last period isn't complete: it is still going on, or the range ends within it. */
  const isPartial = (last: string | undefined, grain: Grain) => last !== undefined && (periodEnd(last, grain) >= today || periodEnd(last, grain) > to);
  const format = (format: ReportFormat) => (value: number) => formatValue(value, format);
  /** Says what the bars or columns of periods stand for, and which of them aren't complete; null for other bars. */
  const barNotes = (rows: readonly { readonly day?: string | null }[], grain: Grain) => {
    const [first, last] = [rows[0]?.day, rows[rows.length - 1]?.day];
    return first && last ? [...periodNotes(grain, first, from), ...(isPartial(last, grain) ? [text("chart.partial.last")] : [])].join(" ") : null;
  };
  /** Says that the bars past the tile's top N are added up. */
  const topNote = () => tile.view && <div className="rp-tfoot">{text("chart.top.other", { number: tile.view.topN, group: tile.view.groupBy ?? text("chart.top.group") })}</div>;

  if (result.shape === "kpi") {
    const isTarget = result.comparison === "Target";
    const compared = formatValue(result.previousValue, result.format);
    const delta = result.previousValue === null || isTarget ? null : change(result.value, result.previousValue);
    const direction = delta === null || delta === 0 ? "none" : delta > 0 ? "up" : "down";
    return (
      <>
        <div className="rp-kpi">
          {link && result.recordsKey
            ? (
              <button type="button" className="rp-lgb" title={text("chart.records")}
                onClick={(event) => select({ label: null, recordsKey: result.recordsKey }, spotBelow(event.currentTarget))}>
                {formatValue(result.value, result.format)}
              </button>
            )
            : formatValue(result.value, result.format)}
        </div>
        {result.previousValue !== null && isTarget && (
          <div className="rp-delta rp-mut">
            {text("number.target", { share: formatValue(result.value / result.previousValue, { kind: "Percent" }), value: compared })}
          </div>
        )}
        {result.previousValue !== null && !isTarget && (
          <div className={`rp-delta rp-${direction === "none" ? "mut" : (direction === "up") !== (result.lowerIsBetter === true) ? "better" : "worse"}`}>
            {direction !== "none" && <Icon name={direction === "up" ? "xp-arrow-up" : "xp-arrow-down"} />}
            {delta !== null && <span><span className="rp-sr">{direction === "none" ? text("number.nochange") : direction === "up" ? text("number.up") : text("number.down")} </span>{formatValue(Math.abs(delta), { kind: "Percent" })}</span>}
            <span className="rp-mut">{result.comparison === "LastYear" ? text("number.lastyear", { value: compared }) : text("number.previous", { value: compared })}</span>
          </div>
        )}
      </>
    );
  }

  if (result.shape === "text") {
    // Focusable like a table, so that a text longer than its tile can be scrolled with the keyboard.
    return <div className="rp-scroll rp-text" tabIndex={0} role="region" aria-labelledby={`rp-tile-${tile.id}`}>{result.text}</div>;
  }

  if (result.shape === "table") {
    const footnote = tile.view?.kind === "Rows" ? text("table.rows", { count: result.rows.length }) : null;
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
    const lines = result.series.map((line, index) => ({ name: line.name, color: colorOf(line, index), points: line.points, ...offered(line) }));
    const days = [...new Set(result.series.flatMap((line) => line.points.map((point) => point.day)))].sort();
    if (asTable) {
      return (
        <DataTable
          title={tile.title}
          headers={[{ text: grain === "Day" ? text("table.day") : grain === "Week" ? text("table.weekof") : text("table.monthof"), numeric: false }, ...lines.map((line) => ({ text: line.name, numeric: true }))]}
          rows={days.map((day) => [dayText(day, true), ...lines.map((line) => {
            const point = line.points.find((item) => item.day === day);
            // The keyboard's path to one point of a line.
            return point ? <LegendEntry item={{ ...line, label: line.name, day }} link={link}>{formatValue(point.value, result.format)}</LegendEntry> : "–";
          })])}
        />
      );
    }
    const partialLast = isPartial(days[days.length - 1], grain);
    const footnote = periodNotes(grain, days[0], from).join(" ");
    const chart: ChartData = { kind: "line", lines, grain, partialLast };
    return (
      <>
        <Chart still={printing} data={chart} format={format(result.format)} link={link}
          summary={text("chart.line.summary", { title: tile.title, range: rangeText(from, to), lines: lines.map((line) => line.name).join(", ") })} />
        <Legend items={lines} partial={partialLast} link={link} />
        {footnote && <div className="rp-tfoot">{footnote}</div>}
      </>
    );
  }

  if (result.shape === "grouped") {
    const partFilterLink = result.partFilter && onSelect ? linkTo(result.partFilter) : null;
    const partLink = bodyLink(partFilterLink);
    const valueText = format(result.format);
    const places = placesOf(result.categories, result.grain);
    const shares = result.arrangement === "Stacked100" ? sharesOf(result.parts.map((part) => part.values)) : null;
    const parts = result.parts.map((part, index) => ({
      name: part.name,
      color: colorOf(part, index),
      filterValue: partFilterLink ? part.filterValue : null,
      // One item per place on the axis. Selecting it filters by its bar; the legend filters by the part.
      items: places.map((place) => ({
        label: text("chart.part", { group: place.name, part: part.name }), filterLabel: place.name, value: part.values[place.index] ?? null, share: shares?.[index][place.index],
        ...offered({ filterValue: result.categories[place.index]?.filterValue, recordsKey: part.recordsKeys?.[place.index], day: result.categories[place.index]?.day }),
      })),
    }));
    if (asTable) {
      return (
        <DataTable
          title={tile.title}
          headers={[{ text: tile.view?.groupBy ?? text("table.group"), numeric: false }, ...parts.map((part) => ({ text: part.name, numeric: true }))]}
          rows={places.map((place, row) => ({ place, row })).filter(({ place }) => place.index >= 0).map(({ place, row }) => [
            <LegendEntry key="label" item={{ label: place.name, ...offered({ filterValue: result.categories[place.index].filterValue }) }} link={link}>{place.name}</LegendEntry>,
            // The keyboard's path to one part of a bar.
            ...parts.map(({ items }, index) => items[row].value === null ? "–" : <LegendEntry key={index} item={items[row]} link={link}>{withShare(items[row].value, items[row].share, valueText)}</LegendEntry>),
          ])}
        />
      );
    }
    const footnote = barNotes(result.categories, result.grain);
    const names = parts.map((part) => part.name).join(", ");
    return (
      <>
        <Chart still={printing} format={valueText} link={link}
          data={{ kind: "grouped", parts, labels: places.map((place) => place.label), isVertical: result.display === "Column", arrangement: result.arrangement, isDated: Boolean(result.categories[0]?.day) }}
          summary={result.display === "Column" ? text("chart.column.split", { title: tile.title, parts: names }) : text("chart.bar.split", { title: tile.title, parts: names })} />
        <Legend items={parts} partial={false} link={partLink} />
        {footnote && <div className="rp-tfoot">{footnote}</div>}
        {result.categories.some((category) => category.isOther) && topNote()}
      </>
    );
  }

  const isBars = result.display === "Bar" || result.display === "Column";
  // Bars of one measure over time share a color; a cycling palette would suggest that the periods differ in kind.
  const parts = result.rows.map((row, index) => ({
    label: row.day ? periodText(row.day, result.grain) : row.label, value: row.value, color: colorOf(row, row.day && isBars ? 0 : index), ...offered(row),
  }));
  const valueText = format(result.format);
  const total = result.total ?? null;
  const share = (value: number) => (total ? `${Math.round((value / total) * 100)}%` : "");
  const listed = parts.map((part) => `${part.label} ${valueText(part.value)}`).join(", ");
  if (result.display === "Funnel") {
    const steps = funnelSteps(parts);
    const percent = (value: number | null) => (value === null ? "–" : formatValue(value, { kind: "Percent" }));
    if (asTable) {
      return (
        <DataTable
          title={tile.title}
          headers={[{ text: text("table.step"), numeric: false }, { text: text("table.value"), numeric: true }, { text: text("table.offirst"), numeric: true }, { text: text("table.ofprevious"), numeric: true }]}
          rows={steps.map((step, index) => [<LegendEntry key="label" item={parts[index]} link={link}>{step.label}</LegendEntry>, valueText(step.value), percent(step.ofFirst), percent(step.fromPrevious)])}
        />
      );
    }
    return (
      <div className="rp-dn">
        <Chart still={printing} data={{ kind: "funnel", parts }} format={valueText} link={link} summary={text("chart.funnel.summary", { title: tile.title, values: listed })} />
        <div className="rp-lg">
          {steps.map((step, index) => (
            <LegendEntry key={index} item={parts[index]} link={link} className="rp-lg-row">
              <i className="rp-sw" style={{ background: parts[index].color }} />
              <span className="rp-lg-name">
                {step.label}
                {index > 0 && <span className="rp-fn-rate">{text("chart.funnel.rates", { first: percent(step.ofFirst), previous: percent(step.fromPrevious) })}</span>}
              </span>
              <span className="rp-lg-val">{valueText(step.value)}</span>
            </LegendEntry>
          ))}
        </div>
      </div>
    );
  }
  if (result.display === "Map" && !asTable) {
    return <MapBody title={tile.title} rows={result.rows.map((row) => ({ label: row.label, value: row.value, countryCode: row.countryCode, ...offered(row) }))} valueText={valueText} link={link} printing={printing} />;
  }
  if (asTable) {
    return (
      <DataTable
        title={tile.title}
        headers={[{ text: tile.view?.groupBy ?? text("table.group"), numeric: false }, { text: text("table.value"), numeric: true }, ...(total === null ? [] : [{ text: text("table.share"), numeric: true }])]}
        rows={parts.map((part) => [<LegendEntry key="label" item={part} link={link}>{part.label}</LegendEntry>, valueText(part.value), ...(total === null ? [] : [share(part.value)])])}
      />
    );
  }
  if (result.display === "Donut") {
    return (
      <>
        <div className="rp-dn">
          <Chart still={printing} data={{ kind: "donut", parts, center: total === null ? "" : valueText(total) }} format={valueText} link={link} summary={text("chart.donut.summary", { title: tile.title, values: listed })} />
          <div className="rp-lg">
            {parts.map((part) => (
              <LegendEntry key={part.label} item={part} link={link} className="rp-lg-row">
                <i className="rp-sw" style={{ background: part.color }} />
                <span className="rp-lg-name">{part.label}</span>
                <span className="rp-lg-val">{[valueText(part.value), share(part.value)].filter(Boolean).join(" · ")}</span>
              </LegendEntry>
            ))}
          </div>
        </div>
        {leavesOut(parts.map((part) => part.value), total) && tile.view
          && <div className="rp-tfoot">{text("chart.top.total", { number: tile.view.topN, group: tile.view.groupBy ?? text("chart.top.group") })}</div>}
      </>
    );
  }
  const folded = result.rows.some((row) => row.isOther);
  const categories = placesOf(result.rows, result.grain).map((place) => ({ label: place.label, part: place.name }));
  const footnote = barNotes(result.rows, result.grain);
  const isColumn = result.display === "Column";
  return (
    <>
      <Chart still={printing} data={{ kind: isColumn ? "column" : "bar", parts, categories }} format={valueText} link={link}
        summary={isColumn ? text("chart.column.summary", { title: tile.title, values: listed }) : text("chart.bar.summary", { title: tile.title, values: listed })} />
      {footnote && <div className="rp-tfoot">{footnote}</div>}
      {folded && topNote()}
    </>
  );
};
