import * as am5 from "@amcharts/amcharts5";
import * as am5xy from "@amcharts/amcharts5/xy";
import * as am5percent from "@amcharts/amcharts5/percent";
import am5themes_Animated from "@amcharts/amcharts5/themes/Animated";

/** One line of a Line chart; the last segment is dashed when its period isn't complete. */
export interface LineData {
  readonly name: string;
  readonly color: string;
  /** The value of the chart's link filter that selecting the line sets; none for no link. */
  readonly filterValue?: string | null;
  readonly points: readonly { readonly day: string; readonly value: number }[];
}

/** One bar or slice. */
export interface PartData {
  readonly label: string;
  readonly value: number;
  readonly color: string;
  /** The value of the chart's link filter that selecting the bar or slice sets; none for no link. */
  readonly filterValue?: string | null;
}

/** What selecting a chart item does: sets the dashboard filter its items stand for. */
export interface ChartLink {
  /** The filter's name, as the Filters panel shows it. */
  readonly name: string;
  /**
   * Sets the filter to an item's value, or back to All when it already has it.
   * @param value The item's value.
   */
  readonly select: (value: string) => void;
}

/**
 * The words added to a linked item's tooltip and accessible name.
 * @param link The chart's link.
 * @returns For example "Select to filter by Country".
 */
export const linkText = (link: ChartLink) => `Select to filter by ${link.name}`;

/**
 * Reads a CSS color, a token as var(--name), at the chart's element, because amCharts needs a real color.
 * @param element The chart's element.
 * @param color The color.
 * @returns The amCharts color.
 */
export const resolve = (element: Element, color: string) =>
  am5.color(color.startsWith("var(") ? getComputedStyle(element).getPropertyValue(color.slice(4, -1).split(",")[0].trim()).trim() || "#8c8c8c" : color);

/**
 * A new amCharts root in the element, with labels in the admin's text tokens; animated unless the user asks for reduced motion or it
 * is drawn for paper.
 * @param element The chart's element.
 * @param still Whether to draw it without animation.
 * @returns The root; the caller disposes it.
 */
export const rootIn = (element: HTMLElement, still: boolean) => {
  const root = am5.Root.new(element);
  // Points are dated at midnight UTC; drawn in browser time they would show a day early west of it.
  root.utc = true;
  const tokens = am5.Theme.new(root);
  tokens.rule("Label").setAll({ fill: resolve(element, "var(--color-text-low-emphasis)"), fontSize: 11, fontFamily: getComputedStyle(element).fontFamily });
  const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  root.setThemes(still || reduceMotion ? [tokens] : [am5themes_Animated.new(root), tokens]);
  return root;
};

/** Escapes amCharts markup brackets in text shown in a tooltip. */
export const plain = (text: string) => text.replace(/\[/g, "[[");

/**
 * Draws a Line chart by day, week or month with point markers and hover values.
 * @param element The chart's element.
 * @param lines The lines.
 * @param grain The interval of the points.
 * @param partialLast Whether the last period isn't complete yet, which dashes the last segment.
 * @param format Formats a value for axis labels and tooltips.
 * @param still Whether to draw it without animation.
 * @param link What selecting a line does; null when lines aren't linked.
 * @returns Disposes the chart.
 */
export const drawLines = (element: HTMLElement, lines: readonly LineData[], grain: "Day" | "Week" | "Month", partialLast: boolean, format: (value: number) => string, still: boolean,
  link: ChartLink | null) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5xy.XYChart.new(root, { panX: false, panY: false, wheelX: "none", wheelY: "none", paddingLeft: 0, paddingRight: 8 }));
  const xRenderer = am5xy.AxisRendererX.new(root, { minGridDistance: 60 });
  xRenderer.grid.template.set("forceHidden", true);
  const xAxis = chart.xAxes.push(am5xy.DateAxis.new(root, { baseInterval: { timeUnit: grain === "Day" ? "day" : grain === "Week" ? "week" : "month", count: 1 }, renderer: xRenderer }));
  const yRenderer = am5xy.AxisRendererY.new(root, {});
  yRenderer.grid.template.setAll({ stroke: resolve(element, "var(--color-border-default)"), strokeOpacity: 0.4, strokeDasharray: [4, 4] });
  yRenderer.labels.template.adapters.add("text", (text, target) => {
    const value = target.dataItem?.get("value" as never) as number | undefined;
    return value === undefined ? text : format(value);
  });
  const yAxis = chart.yAxes.push(am5xy.ValueAxis.new(root, { min: 0, renderer: yRenderer }));

  for (const line of lines) {
    const color = resolve(element, line.color);
    const series = chart.series.push(am5xy.LineSeries.new(root, { name: line.name, xAxis, yAxis, valueYField: "value", valueXField: "date", stroke: color, fill: color, connect: false }));
    series.strokes.template.setAll({ strokeWidth: 2, templateField: "strokeSettings" });
    const value = link ? line.filterValue : null;
    if (link && value) {
      // The legend under the chart is the keyboard path to the same choice.
      series.strokes.template.setAll({ cursorOverStyle: "pointer" });
      series.strokes.template.events.on("click", () => link.select(value));
    }
    series.bullets.push(() => am5.Bullet.new(root, { sprite: am5.Circle.new(root, { radius: 3, fill: resolve(element, "var(--color-paper-background)"), stroke: color, strokeWidth: 2 }) }));
    const tooltip = am5.Tooltip.new(root, {});
    tooltip.label.adapters.add("text", (_, target) => {
      const row = target.dataItem?.dataContext as { date: number; value: number } | undefined;
      return row ? plain(`${line.name}: ${format(row.value)}${link && value ? `. ${linkText(link)}` : ""}`) : "";
    });
    series.set("tooltip", tooltip);
    // A segment's stroke settings apply from its point onward, so the second-to-last point starts the dashed last segment.
    series.data.setAll(line.points.map((point, index) => ({
      date: new Date(`${point.day}T00:00:00Z`).getTime(),
      value: point.value,
      strokeSettings: partialLast && index === line.points.length - 2 ? { strokeDasharray: [4, 3] } : undefined,
    })));
  }
  chart.set("cursor", am5xy.XYCursor.new(root, { behavior: "none" }));
  return () => root.dispose();
};

/**
 * Draws horizontal bars, largest first, with the category labels never wrapping.
 * @param element The chart's element.
 * @param parts The bars.
 * @param format Formats a value for labels and tooltips.
 * @param still Whether to draw it without animation.
 * @param link What selecting a bar does; null when bars aren't linked. Linked bars are focusable buttons, the chart's keyboard path.
 * @returns Disposes the chart.
 */
export const drawBars = (element: HTMLElement, parts: readonly PartData[], format: (value: number) => string, still: boolean, link: ChartLink | null) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5xy.XYChart.new(root, { panX: false, panY: false, wheelX: "none", wheelY: "none", paddingLeft: 0, paddingRight: 8 }));
  const yRenderer = am5xy.AxisRendererY.new(root, { inversed: true, minGridDistance: 10 });
  yRenderer.grid.template.set("forceHidden", true);
  yRenderer.labels.template.setAll({ oversizedBehavior: "none" });
  const yAxis = chart.yAxes.push(am5xy.CategoryAxis.new(root, { categoryField: "label", renderer: yRenderer }));
  const xRenderer = am5xy.AxisRendererX.new(root, {});
  xRenderer.grid.template.set("forceHidden", true);
  xRenderer.labels.template.set("forceHidden", true);
  const xAxis = chart.xAxes.push(am5xy.ValueAxis.new(root, { min: 0, extraMax: 0.15, renderer: xRenderer }));
  const series = chart.series.push(am5xy.ColumnSeries.new(root, { xAxis, yAxis, valueXField: "value", categoryYField: "label" }));
  series.columns.template.setAll({ height: am5.percent(70), cornerRadiusTR: 4, cornerRadiusBR: 4, templateField: "columnSettings", tooltipText: "" });
  series.columns.template.adapters.add("tooltipText", (_, target) => {
    const row = target.dataItem?.dataContext as PartData | undefined;
    return row ? plain(`${row.label}: ${format(row.value)}${link && row.filterValue ? `. ${linkText(link)}` : ""}`) : "";
  });
  series.columns.template.events.on("click", (event) => {
    const row = event.target.dataItem?.dataContext as PartData | undefined;
    if (link && row?.filterValue) {
      link.select(row.filterValue);
    }
  });
  series.bullets.push((_, __, dataItem) => am5.Bullet.new(root, {
    locationX: 1,
    sprite: am5.Label.new(root, { text: plain(format((dataItem.dataContext as PartData).value)), centerY: am5.p50, paddingLeft: 6, populateText: false }),
  }));
  const data = parts.map((part) => ({
    ...part,
    columnSettings: {
      fill: resolve(element, part.color),
      stroke: resolve(element, part.color),
      ...(link && part.filterValue
        ? { cursorOverStyle: "pointer", focusable: true, role: "button", ariaLabel: `${part.label}: ${format(part.value)}. ${linkText(link)}` }
        : {}),
    },
  }));
  yAxis.data.setAll(data);
  series.data.setAll(data);
  return () => root.dispose();
};

/**
 * Draws a donut with its total, if it has one, in the center; the legend is markup next to it.
 * @param element The chart's element.
 * @param parts The slices.
 * @param center The total as text; empty for none.
 * @param format Formats a value for tooltips.
 * @param still Whether to draw it without animation.
 * @param link What selecting a slice does; null when slices aren't linked. The legend is the keyboard path to the same choice.
 * @returns Disposes the chart.
 */
export const drawDonut = (element: HTMLElement, parts: readonly PartData[], center: string, format: (value: number) => string, still: boolean, link: ChartLink | null) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5percent.PieChart.new(root, { innerRadius: am5.percent(62), radius: am5.percent(96) }));
  const series = chart.series.push(am5percent.PieSeries.new(root, { valueField: "value", categoryField: "label" }));
  series.labels.template.set("forceHidden", true);
  series.ticks.template.set("forceHidden", true);
  series.slices.template.setAll({ templateField: "sliceSettings", stroke: resolve(element, "var(--color-paper-background)"), strokeWidth: 2, tooltipText: "" });
  series.slices.template.adapters.add("tooltipText", (_, target) => {
    const row = target.dataItem?.dataContext as PartData | undefined;
    return row ? plain(`${row.label}: ${format(row.value)}${link && row.filterValue ? `. ${linkText(link)}` : ""}`) : "";
  });
  series.slices.template.events.on("click", (event) => {
    const row = event.target.dataItem?.dataContext as PartData | undefined;
    if (link && row?.filterValue) {
      link.select(row.filterValue);
    }
  });
  series.children.push(am5.Label.new(root, {
    text: plain(center), centerX: am5.p50, centerY: am5.p50, fontSize: 18, fontWeight: "700",
    fill: resolve(element, "var(--color-text-default-on-light)"), populateText: false,
  }));
  series.data.setAll(parts.map((part) => ({ ...part, sliceSettings: { fill: resolve(element, part.color), ...(link && part.filterValue ? { cursorOverStyle: "pointer" } : {}) } })));
  return () => root.dispose();
};

/**
 * Draws funnel steps top to bottom in the order given; the steps' names, values and rates are markup next to it.
 * @param element The chart's element.
 * @param parts The steps.
 * @param format Formats a value for tooltips.
 * @param still Whether to draw it without animation.
 * @param link What selecting a step does; null when steps aren't linked. The list next to it is the keyboard path to the same choice.
 * @returns Disposes the chart.
 */
export const drawFunnel = (element: HTMLElement, parts: readonly PartData[], format: (value: number) => string, still: boolean, link: ChartLink | null) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5percent.SlicedChart.new(root, { layout: root.verticalLayout }));
  const series = chart.series.push(am5percent.FunnelSeries.new(root, { valueField: "value", categoryField: "label", orientation: "vertical", bottomRatio: 1 }));
  series.labels.template.set("forceHidden", true);
  series.ticks.template.set("forceHidden", true);
  series.links.template.set("height", 4);
  series.slices.template.setAll({ templateField: "sliceSettings", tooltipText: "" });
  series.slices.template.adapters.add("tooltipText", (_, target) => {
    const row = target.dataItem?.dataContext as PartData | undefined;
    return row ? plain(`${row.label}: ${format(row.value)}${link && row.filterValue ? `. ${linkText(link)}` : ""}`) : "";
  });
  series.slices.template.events.on("click", (event) => {
    const row = event.target.dataItem?.dataContext as PartData | undefined;
    if (link && row?.filterValue) {
      link.select(row.filterValue);
    }
  });
  series.data.setAll(parts.map((part) => ({ ...part, sliceSettings: { fill: resolve(element, part.color), ...(link && part.filterValue ? { cursorOverStyle: "pointer" } : {}) } })));
  return () => root.dispose();
};
