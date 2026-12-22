import { useEffect, useRef } from "react";
import type { ChartLink, LineData, PartData } from "./charts.ts";

/** What a chart draws: lines over time, horizontal bars or a donut. */
export type ChartData =
  | { readonly kind: "line"; readonly lines: readonly LineData[]; readonly grain: "Day" | "Week" | "Month"; readonly partialLast: boolean }
  | { readonly kind: "bar"; readonly parts: readonly PartData[] }
  | { readonly kind: "donut"; readonly parts: readonly PartData[]; readonly center: string };

interface ChartProps {
  readonly data: ChartData;
  /** Formats a value for axis labels and tooltips. */
  readonly format: (value: number) => string;
  /** What the chart shows, for assistive technology; the canvas itself is one image. */
  readonly summary: string;
  /** Whether to draw it without animation, as for paper. */
  readonly still?: boolean;
  /** What selecting an item with a filter value does; null or absent when items aren't linked. */
  readonly link?: ChartLink | null;
}

/**
 * An amCharts 5 chart. amCharts loads the first time a chart tile draws, as its own bundle chunk, so a dashboard without charts never
 * downloads it. Redraws when the data changes and disposes the chart on unmount.
 */
export const Chart = ({ data, format, summary, still = false, link = null }: ChartProps) => {
  const element = useRef<HTMLDivElement>(null);
  // Callers build the formatter and link afresh on every render, so the chart redraws only when what it shows changes.
  const formatRef = useRef(format);
  formatRef.current = format;
  const linkRef = useRef(link);
  linkRef.current = link;
  const shown = JSON.stringify([data, link?.name ?? null]);

  useEffect(() => {
    let dispose: (() => void) | undefined;
    let canceled = false;
    const formatted = (value: number) => formatRef.current(value);
    const linked = link ? { name: link.name, select: (value: string) => linkRef.current?.select(value) } : null;
    import(/* webpackChunkName: "charts" */ "./charts.ts").then((charts) => {
      if (canceled || !element.current) {
        return;
      }
      dispose =
        data.kind === "line"
          ? charts.drawLines(element.current, data.lines, data.grain, data.partialLast, formatted, still, linked)
          : data.kind === "bar"
            ? charts.drawBars(element.current, data.parts, formatted, still, linked)
            : charts.drawDonut(element.current, data.parts, data.center, formatted, still, linked);
    });
    return () => {
      canceled = true;
      dispose?.();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [shown]);

  // Linked bars are focusable buttons inside the chart, which an image role would hide.
  return <div ref={element} className="rp-chart" role={link && data.kind === "bar" ? "group" : "img"} aria-label={summary} />;
};
