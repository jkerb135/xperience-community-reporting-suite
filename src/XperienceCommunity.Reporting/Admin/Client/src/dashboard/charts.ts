import * as am5 from "@amcharts/amcharts5";
import * as am5xy from "@amcharts/amcharts5/xy";
import * as am5percent from "@amcharts/amcharts5/percent";
import am5themes_Animated from "@amcharts/amcharts5/themes/Animated";
import { axisLabelLocation, axisText } from "./format.ts";
import { canSelect, selectHint, spotBelow, type ChartItem, type ChartLink, type Spot } from "./links.ts";
import type { Grain } from "./types.ts";

/** One line of a Line chart, with what selecting it or one of its points offers; the last segment is dashed when its period isn't complete. */
export interface LineData {
  readonly name: string;
  readonly color: string;
  readonly filterValue?: string | null;
  readonly recordsKey?: string | null;
  readonly points: readonly { readonly day: string; readonly value: number }[];
}

/** One bar, column, step or slice. */
export interface PartData extends ChartItem {
  readonly value: number;
  readonly color: string;
}

/** A place for a bar or column on the axis, in order. One without a part stays empty. */
export interface Category {
  readonly label: string;
  /** The label of the part that stands here, which is longer than the axis label for a date. */
  readonly part: string;
}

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
export const plain = (text: string) => text.replace(/[[\]]/g, "$&$&");

/** What every kind of chart item knows about itself. */
type Item = ChartItem & { readonly value: number };

/**
 * The words for an item, in its tooltip and as its accessible name.
 * @param item The item.
 * @param format Formats its value.
 * @param link What selecting it does; null when items aren't linked.
 * @returns For example "Germany: 12. Select to filter by Country".
 */
const itemText = (item: Item, format: (value: number) => string, link: ChartLink | null) =>
  `${item.label}: ${format(item.value)}${link && canSelect(item) ? `. ${selectHint(item, link.filter)}` : ""}`;

/**
 * Finds where a chart item was selected.
 * @param event The browser's event: a pointer, or a key on the focused item.
 * @returns The pointer's place, or the one below the item.
 */
const spotOf = (event: object): Spot => {
  const { clientX: x, clientY: y } = event as Partial<MouseEvent>;
  return x || y ? { x: x ?? 0, y: y ?? 0 } : spotBelow(document.activeElement);
};

/**
 * Gives the items of a chart their tooltip, and a click on a linked one its effect.
 * @param template The template of the bars, slices or countries.
 * @param format Formats a value.
 * @param link What selecting an item does; null when items aren't linked.
 */
export const describe = <T extends am5.Graphics>(template: am5.Template<T>, format: (value: number) => string, link: ChartLink | null) => {
  // A template is typed by its sprite; the tooltip and the click are the same for every one.
  const items = template as unknown as am5.Template<am5.Graphics>;
  const itemOf = (sprite: am5.Graphics) => sprite.dataItem?.dataContext as (Partial<Item> & { readonly name?: string }) | undefined;
  items.adapters.add("tooltipText", (_, target) => {
    const item = itemOf(target);
    // A country without a value has only its name.
    return plain(item?.label === undefined ? item?.name ?? "" : itemText(item as Item, format, link));
  });
  items.events.on("click", (event) => {
    const item = itemOf(event.target);
    if (link && item?.label !== undefined && canSelect(item as Item)) {
      link.select(item as Item, spotOf(event.originalEvent));
    }
  });
};

/**
 * The settings that make a linked item a focusable button, the chart's keyboard path.
 * @param item The item.
 * @param format Formats its value.
 * @param link What selecting it does; null when items aren't linked.
 * @returns The settings; none for an item without a link.
 */
export const buttonSettings = (item: Item, format: (value: number) => string, link: ChartLink | null) =>
  link && canSelect(item) ? { cursorOverStyle: "pointer", focusable: true, role: "button", ariaLabel: itemText(item, format, link) } : {};

/**
 * The vertical value axis of lines and columns: formatted values and dashed grid lines.
 * @param root The chart's root.
 * @param element The chart's element.
 * @param format Formats a value.
 * @returns The axis renderer.
 */
const valueRenderer = (root: am5.Root, element: HTMLElement, format: (value: number) => string) => {
  const renderer = am5xy.AxisRendererY.new(root, {});
  renderer.grid.template.setAll({ stroke: resolve(element, "var(--color-border-default)"), strokeOpacity: 0.4, strokeDasharray: [4, 4] });
  renderer.labels.template.adapters.add("text", (text, target) => {
    const value = target.dataItem?.get("value" as never) as number | undefined;
    return value === undefined ? text : format(value);
  });
  return renderer;
};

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
export const drawLines = (element: HTMLElement, lines: readonly LineData[], grain: Grain, partialLast: boolean, format: (value: number) => string, still: boolean,
  link: ChartLink | null) => {
  const root = rootIn(element, still);
  // The space on the right holds the half of the last date label that reaches past its point.
  const chart = root.container.children.push(am5xy.XYChart.new(root, { panX: false, panY: false, wheelX: "none", wheelY: "none", paddingLeft: 0, paddingRight: 20 }));
  const xRenderer = am5xy.AxisRendererX.new(root, { minGridDistance: 60 });
  xRenderer.grid.template.set("forceHidden", true);
  // amCharts names months in English only.
  xRenderer.labels.template.adapters.add("text", (label, target) => {
    const time = target.dataItem?.get("value" as never) as number | undefined;
    return label === undefined || time === undefined ? label : axisText(time, grain);
  });
  // amCharts places a label by its own interval, which can hold several points, so each one is moved to the point of the date it names.
  for (const place of ["location", "multiLocation"] as const) {
    xRenderer.labels.template.adapters.add(place, (location, target) => {
      const start = target.dataItem?.get("value" as never) as number | undefined;
      const end = target.dataItem?.get("endValue" as never) as number | undefined;
      return start === undefined || end === undefined ? location : axisLabelLocation(start, end, grain);
    });
  }
  const xAxis = chart.xAxes.push(am5xy.DateAxis.new(root, { baseInterval: { timeUnit: grain === "Day" ? "day" : grain === "Week" ? "week" : "month", count: 1 }, renderer: xRenderer }));
  if (grain === "Week") {
    // Only the first day of a week has a point, so labels don't name the first day of a month.
    xAxis.set("gridIntervals", [1, 2, 3, 4, 6, 8, 13, 26, 52].map(count => ({ timeUnit: "week", count })));
  }
  const yRenderer = valueRenderer(root, element, format);
  const yAxis = chart.yAxes.push(am5xy.ValueAxis.new(root, { min: 0, renderer: yRenderer }));

  for (const line of lines) {
    const color = resolve(element, line.color);
    const series = chart.series.push(am5xy.LineSeries.new(root, { name: line.name, xAxis, yAxis, valueYField: "value", valueXField: "date", stroke: color, fill: color, connect: false }));
    series.strokes.template.setAll({ strokeWidth: 2, templateField: "strokeSettings" });
    const item = { label: line.name, filterValue: line.filterValue, recordsKey: line.recordsKey };
    if (link && canSelect(item)) {
      // The legend under the chart is the keyboard path to the same choice, and the table to a point.
      series.strokes.template.setAll({ cursorOverStyle: "pointer" });
      series.strokes.template.events.on("click", (event) => link.select(item, spotOf(event.originalEvent)));
    }
    series.bullets.push((_, __, dataItem) => {
      const point = am5.Container.new(root, {});
      point.children.push(am5.Circle.new(root, { radius: 3, fill: resolve(element, "var(--color-paper-background)"), stroke: color, strokeWidth: 2 }));
      if (link && canSelect(item)) {
        // A point is too small to hit, so a larger circle nobody sees takes the click.
        const target = point.children.push(am5.Circle.new(root, { radius: 9, fill: color, fillOpacity: 0, cursorOverStyle: "pointer" }));
        target.events.on("click", (event) => link.select({ ...item, day: (dataItem.dataContext as { day: string }).day }, spotOf(event.originalEvent)));
      }
      return am5.Bullet.new(root, { sprite: point });
    });
    const tooltip = am5.Tooltip.new(root, {});
    tooltip.label.adapters.add("text", (_, target) => {
      const row = target.dataItem?.dataContext as { date: number; value: number } | undefined;
      return row ? plain(itemText({ ...item, value: row.value }, format, link)) : "";
    });
    series.set("tooltip", tooltip);
    // A segment's stroke settings apply from its point onward, so the second-to-last point starts the dashed last segment.
    series.data.setAll(line.points.map((point, index) => ({
      date: new Date(`${point.day}T00:00:00Z`).getTime(),
      day: point.day,
      value: point.value,
      strokeSettings: partialLast && index === line.points.length - 2 ? { strokeDasharray: [4, 3] } : undefined,
    })));
  }
  chart.set("cursor", am5xy.XYCursor.new(root, { behavior: "none" }));
  return () => root.dispose();
};

/**
 * Draws horizontal bars or vertical columns in the order given.
 * @param element The chart's element.
 * @param parts The bars.
 * @param categories The places on the axis, in order; a place whose part is missing stays empty.
 * @param isVertical Whether to draw columns.
 * @param format Formats a value for labels and tooltips.
 * @param still Whether to draw it without animation.
 * @param link What selecting a bar does; null when bars aren't linked. Linked bars are focusable buttons, the chart's keyboard path.
 * @returns Disposes the chart.
 */
export const drawBars = (element: HTMLElement, parts: readonly PartData[], categories: readonly Category[], isVertical: boolean, format: (value: number) => string,
  still: boolean, link: ChartLink | null) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5xy.XYChart.new(root, { panX: false, panY: false, wheelX: "none", wheelY: "none", paddingLeft: 0, paddingRight: 8 }));
  // Dates can skip labels, because their order tells the ones between. Every other name needs its own.
  const isDated = categories.some((category) => category.label !== category.part);
  const names = isVertical
    ? am5xy.AxisRendererX.new(root, { minGridDistance: isDated ? 45 : 10 })
    : am5xy.AxisRendererY.new(root, { inversed: true, minGridDistance: isDated ? 20 : 10 });
  names.grid.template.set("forceHidden", true);
  names.labels.template.setAll({ oversizedBehavior: isVertical && !isDated ? "truncate" : "none" });
  // Without this, amCharts reads [brackets] in a name as formatting and leaves them out.
  names.labels.template.adapters.add("text", (label, target) => {
    const category = target.dataItem?.dataContext as Category | undefined;
    return category === undefined ? label : plain(category.label);
  });
  const nameAxis = am5xy.CategoryAxis.new(root, { categoryField: "part", renderer: names as am5xy.AxisRenderer });
  // A value below 0 needs its place on the axis.
  const hasNegative = parts.some((part) => part.value < 0);
  const extra = isVertical ? 0.1 : 0.15;
  const values = isVertical ? valueRenderer(root, element, format) : am5xy.AxisRendererX.new(root, {});
  if (!isVertical) {
    values.grid.template.set("forceHidden", true);
  }
  const valueAxis = am5xy.ValueAxis.new(root, { min: hasNegative ? undefined : 0, extraMax: extra, extraMin: hasNegative ? extra : 0, renderer: values as am5xy.AxisRenderer });
  const [xAxis, yAxis] = isVertical ? [nameAxis, valueAxis] : [valueAxis, nameAxis];
  chart.xAxes.push(xAxis as am5xy.Axis<am5xy.AxisRenderer>);
  chart.yAxes.push(yAxis as am5xy.Axis<am5xy.AxisRenderer>);
  const series = chart.series.push(am5xy.ColumnSeries.new(root, {
    xAxis, yAxis, ...(isVertical ? { valueYField: "value", categoryXField: "label" } : { valueXField: "value", categoryYField: "label" }),
  } as am5xy.IColumnSeriesSettings));
  series.columns.template.setAll({
    ...(isVertical ? { width: am5.percent(70), maxWidth: 80, cornerRadiusTL: 4 } : { height: am5.percent(70), cornerRadiusBR: 4 }),
    cornerRadiusTR: 4, templateField: "columnSettings", tooltipText: "",
  });
  describe(series.columns.template, format, link);
  const valueLabels: am5.Label[] = [];
  series.bullets.push((_, __, dataItem) => {
    const { value } = dataItem.dataContext as PartData;
    // Past the bar's end, which is below or left of 0 for a negative value.
    const label = am5.Label.new(root, {
      text: plain(format(value)), populateText: false,
      ...(isVertical
        ? { centerX: am5.p50, centerY: value < 0 ? am5.p0 : am5.p100, paddingTop: 2, paddingBottom: 2 }
        : { centerY: am5.p50, centerX: value < 0 ? am5.p100 : am5.p0, paddingLeft: 6, paddingRight: 6 }),
    });
    valueLabels.push(label);
    fit();
    return am5.Bullet.new(root, { ...(isVertical ? { locationY: 1 } : { locationX: 1 }), sprite: label });
  });
  // An average character is about 6.5 pixels wide.
  const widest = (texts: readonly string[]) => Math.max(0, ...texts.map((text) => text.length)) * 6.5;
  const [widestName, widestValue] = [widest(categories.map((category) => category.label)), widest(parts.map((part) => format(part.value)))];
  /** Fits a column's texts to its width: slanted names when one doesn't fit, and no value when it would run into the next one, which the tooltip still has. */
  const fit = () => {
    const width = chart.plotContainer.width() / Math.max(1, categories.length);
    if (!isVertical || width <= 0) {
      return;
    }
    if (!isDated) {
      const isSlanted = widestName > width;
      // The first name reaches left past its column and the value axis, by its length at 45 degrees.
      chart.set("paddingLeft", isSlanted ? Math.max(0, Math.min(90, widest([categories[0].label])) * Math.SQRT1_2 - 40) : 0);
      names.labels.template.setAll(isSlanted
        ? { rotation: -45, centerX: am5.p100, centerY: am5.p50, maxWidth: 90 }
        : { rotation: 0, centerX: am5.p50, centerY: am5.p0, maxWidth: undefined });
    }
    valueLabels.forEach((label) => label.set("forceHidden", widestValue > width));
  };
  chart.plotContainer.onPrivate("width", fit);
  const data = parts.map((part) => ({
    ...part,
    columnSettings: {
      fill: resolve(element, part.color),
      stroke: resolve(element, part.color),
      ...buttonSettings(part, format, link),
    },
  }));
  nameAxis.data.setAll([...categories]);
  series.data.setAll(data);
  fit();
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
  describe(series.slices.template, format, link);
  series.children.push(am5.Label.new(root, {
    text: plain(center), centerX: am5.p50, centerY: am5.p50, fontSize: 18, fontWeight: "700",
    fill: resolve(element, "var(--color-text-default-on-light)"), populateText: false,
  }));
  series.data.setAll(parts.map((part) => ({ ...part, sliceSettings: { fill: resolve(element, part.color), ...(link && canSelect(part) ? { cursorOverStyle: "pointer" } : {}) } })));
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
  describe(series.slices.template, format, link);
  series.data.setAll(parts.map((part) => ({ ...part, sliceSettings: { fill: resolve(element, part.color), ...(link && canSelect(part) ? { cursorOverStyle: "pointer" } : {}) } })));
  return () => root.dispose();
};
