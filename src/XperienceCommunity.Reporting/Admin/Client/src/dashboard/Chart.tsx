import { useEffect, useRef } from "react";
import type { Category, GroupedPart, LineData, PartData } from "./charts.ts";
import type { ChartItem, ChartLink, Spot } from "./links.ts";
import type { MapPart } from "./map.ts";
import type { Arrangement, Grain } from "./types.ts";

/** What a chart draws: lines over time, horizontal bars, vertical columns, either split into parts, a donut, funnel steps or a world map. */
export type ChartData =
  | { readonly kind: "line"; readonly lines: readonly LineData[]; readonly grain: Grain; readonly partialLast: boolean }
  | { readonly kind: "bar"; readonly parts: readonly PartData[]; readonly categories: readonly Category[] }
  | { readonly kind: "column"; readonly parts: readonly PartData[]; readonly categories: readonly Category[] }
  | {
    readonly kind: "grouped"; readonly parts: readonly GroupedPart[]; readonly labels: readonly string[];
    readonly isVertical: boolean; readonly arrangement: Arrangement; readonly isDated: boolean;
  }
  | { readonly kind: "donut"; readonly parts: readonly PartData[]; readonly center: string }
  | { readonly kind: "funnel"; readonly parts: readonly PartData[] }
  | { readonly kind: "map"; readonly parts: readonly MapPart[] };

interface ChartProps {
  readonly data: ChartData;
  /** Formats a value for axis labels and tooltips. */
  readonly format: (value: number) => string;
  /** What the chart shows, for assistive technology; the canvas itself is one image. */
  readonly summary: string;
  /** Whether to draw it without animation, as for paper. */
  readonly still?: boolean;
  /** What selecting an item does; null or absent when items offer nothing. */
  readonly link?: ChartLink | null;
}

/**
 * An amCharts 5 chart. amCharts loads the first time a chart tile draws, as its own bundle chunk, so a dashboard without charts never
 * downloads it; the world map's outlines are a chunk of their own, loaded only for a map. Redraws when the data changes and disposes the
 * chart on unmount.
 */
export const Chart = ({ data, format, summary, still = false, link = null }: ChartProps) => {
  const element = useRef<HTMLDivElement>(null);
  // Callers build the formatter and link afresh on every render, so the chart redraws only when what it shows changes.
  const formatRef = useRef(format);
  formatRef.current = format;
  const linkRef = useRef(link);
  linkRef.current = link;
  const shown = JSON.stringify([data, link?.filter ?? null]);

  useEffect(() => {
    let dispose: (() => void) | undefined;
    let canceled = false;
    const formatted = (value: number) => formatRef.current(value);
    const linked = link ? { filter: link.filter, select: (item: ChartItem, at: Spot) => linkRef.current?.select(item, at) } : null;
    const draw = data.kind === "map"
      ? import(/* webpackChunkName: "map" */ "./map.ts").then((map) => (target: HTMLElement) => map.drawMap(target, data.parts, formatted, still, linked))
      : import(/* webpackChunkName: "charts" */ "./charts.ts").then((charts) => (target: HTMLElement) =>
        data.kind === "line"
          ? charts.drawLines(target, data.lines, data.grain, data.partialLast, formatted, still, linked)
          : data.kind === "bar" || data.kind === "column"
            ? charts.drawBars(target, data.parts, data.categories, data.kind === "column", formatted, still, linked)
            : data.kind === "grouped"
              ? charts.drawGroupedBars(target, data, formatted, still, linked)
            : data.kind === "funnel"
              ? charts.drawFunnel(target, data.parts, formatted, still, linked)
              : charts.drawDonut(target, data.parts, data.center, formatted, still, linked));
    draw.then((drawIn) => {
      if (!canceled && element.current) {
        dispose = drawIn(element.current);
      }
    });
    return () => {
      canceled = true;
      dispose?.();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [shown]);

  // Linked bars, columns and countries are focusable buttons inside the chart, which an image role would hide.
  return <div ref={element} className="rp-chart" role={link && (data.kind === "bar" || data.kind === "column" || data.kind === "map") ? "group" : "img"} aria-label={summary} />;
};
