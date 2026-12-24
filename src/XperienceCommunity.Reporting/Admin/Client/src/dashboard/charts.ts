import * as am5 from "@amcharts/amcharts5";
import * as am5xy from "@amcharts/amcharts5/xy";
import * as am5percent from "@amcharts/amcharts5/percent";
import am5themes_Animated from "@amcharts/amcharts5/themes/Animated";
import { axisLabelLocation, axisText, formatValue, withShare } from "./format.ts";
import { canSelect, selectHint, spotBelow, type ChartItem, type ChartLink, type Spot } from "./links.ts";
import { centerBars, CLUSTER_SHARE, visibleParts } from "./splitBars.ts";
import type { Arrangement, Grain } from "./types.ts";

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
type Item = ChartItem & {
  readonly value: number;
  /** The value as a fraction of the bar's total, where the chart draws that. */
  readonly share?: number | null;
};

/**
 * The words for an item, in its tooltip and as its accessible name.
 * @param item The item.
 * @param format Formats its value.
 * @param link What selecting it does; null when items aren't linked.
 * @returns For example "Germany: 12. Select to filter by Country".
 */
const itemText = (item: Item, format: (value: number) => string, link: ChartLink | null) =>
  `${item.label}: ${withShare(item.value, item.share, format)}${link && canSelect(item) ? `. ${selectHint(item, link.filter)}` : ""}`;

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
 * Formats the values along an axis.
 * @param renderer The axis renderer.
 * @param format Formats a value.
 */
const formatLabels = (renderer: am5xy.AxisRenderer, format: (value: number) => string) => {
  renderer.labels.template.adapters.add("text", (text, target) => {
    const value = target.dataItem?.get("value" as never) as number | undefined;
    return value === undefined ? text : format(value);
  });
};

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
  formatLabels(renderer, format);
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

/** One part of split bars or columns: its color, and an item for each place on the axis, without a value where the part has none. */
export interface GroupedPart {
  readonly color: string;
  readonly items: readonly (ChartItem & { readonly value: number | null; readonly share?: number | null })[];
}

/** An average character is about 6.5 pixels wide. */
const widest = (texts: readonly string[]) => Math.max(0, ...texts.map((text) => text.length)) * 6.5;

/**
 * Prepares a chart of horizontal bars or vertical columns: its axes, and names that fit.
 * @param element The chart's element.
 * @param categories The places on the axis, in order.
 * @param isVertical Whether to draw columns.
 * @param isDated Whether the places are periods, whose labels can be skipped because their order tells the ones between.
 * @param hasNegative Whether a value is below 0 and needs its place on the axis.
 * @param format Formats a value for the axis of columns.
 * @param still Whether to draw it without animation.
 * @param isShares Whether the axis goes from 0 to 100% instead of over the values.
 * @returns The chart; the renderer of the axis with the names; what a series needs to know its axes; the pixels a place has along the axis, 0 before the chart is laid out; and what gives
 * the axis its places, which also takes what to do when that space changes.
 */
const barChart = (element: HTMLElement, categories: readonly Category[], isVertical: boolean, isDated: boolean, hasNegative: boolean, format: (value: number) => string, still: boolean, isShares = false) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5xy.XYChart.new(root, { panX: false, panY: false, wheelX: "none", wheelY: "none", paddingLeft: 0, paddingRight: isVertical ? 8 : 24 }));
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
  const extra = isVertical ? 0.1 : 0.15;
  const asPercent = (share: number) => formatValue(share, { kind: "Percent" });
  const values = isVertical ? valueRenderer(root, element, isShares ? asPercent : format) : am5xy.AxisRendererX.new(root, {});
  if (!isVertical) {
    values.grid.template.set("forceHidden", true);
  }
  if (!isVertical && isShares) {
    formatLabels(values, asPercent);
  }
  const valueAxis = am5xy.ValueAxis.new(root, {
    ...(isShares ? { min: 0, max: 1, strictMinMax: true } : { min: hasNegative ? undefined : 0, extraMax: extra, extraMin: hasNegative ? extra : 0 }),
    renderer: values as am5xy.AxisRenderer,
  });
  const [xAxis, yAxis] = isVertical ? [nameAxis, valueAxis] : [valueAxis, nameAxis];
  chart.xAxes.push(xAxis as am5xy.Axis<am5xy.AxisRenderer>);
  chart.yAxes.push(yAxis as am5xy.Axis<am5xy.AxisRenderer>);
  const space = () => (isVertical ? chart.plotContainer.width() : chart.plotContainer.height()) / Math.max(1, categories.length);
  const widestName = widest(categories.map((category) => category.label));
  /** Slants the names of columns when one doesn't fit. */
  const fitNames = () => {
    if (!isVertical || isDated || space() <= 0) {
      return;
    }
    const isSlanted = widestName > space();
    // The first name reaches left past its column and the value axis, by its length at 45 degrees.
    chart.set("paddingLeft", isSlanted ? Math.max(0, Math.min(90, widest([categories[0].label])) * Math.SQRT1_2 - 40) : 0);
    names.labels.template.setAll(isSlanted
      ? { rotation: -45, centerX: am5.p100, centerY: am5.p50, maxWidth: 90 }
      : { rotation: 0, centerX: am5.p50, centerY: am5.p0, maxWidth: undefined });
  };
  return {
    root, chart, space, names,
    axes: { xAxis, yAxis, ...(isVertical ? { valueYField: "value", categoryXField: "label" } : { valueXField: "value", categoryYField: "label" }) },
    place: (fit: () => void) => {
      const fitAll = () => {
        fitNames();
        fit();
      };
      chart.plotContainer.onPrivate(isVertical ? "width" : "height", fitAll);
      nameAxis.data.setAll([...categories]);
      fitAll();
    },
  };
};

/**
 * A value next to the end of a bar or column.
 * @param root The chart's root.
 * @param value The value.
 * @param isVertical Whether it belongs to a column.
 * @param format Formats the value.
 * @returns The label, past the bar's end, which is below or left of 0 for a negative value.
 */
const valueLabel = (root: am5.Root, value: number, isVertical: boolean, format: (value: number) => string) => am5.Label.new(root, {
  text: plain(format(value)), populateText: false,
  ...(isVertical
    ? { centerX: am5.p50, centerY: value < 0 ? am5.p0 : am5.p100, paddingTop: 2, paddingBottom: 2 }
    : { centerY: am5.p50, centerX: value < 0 ? am5.p100 : am5.p0, paddingLeft: 6, paddingRight: 6 }),
});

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
  const isDated = categories.some((category) => category.label !== category.part);
  const { root, chart, axes, space, place } = barChart(element, categories, isVertical, isDated, parts.some((part) => part.value < 0), format, still);
  const series = chart.series.push(am5xy.ColumnSeries.new(root, axes as am5xy.IColumnSeriesSettings));
  series.columns.template.setAll({
    ...(isVertical ? { width: am5.percent(70), maxWidth: 80, cornerRadiusTL: 4 } : { height: am5.percent(70), cornerRadiusBR: 4 }),
    cornerRadiusTR: 4, templateField: "columnSettings", tooltipText: "",
  });
  describe(series.columns.template, format, link);
  const valueLabels: am5.Label[] = [];
  const widestValue = widest(parts.map((part) => format(part.value)));
  /** Hides the values of columns when one would run into the next; the tooltip still has them. */
  const fit = () => valueLabels.forEach((label) => label.set("forceHidden", isVertical && widestValue > space()));
  series.bullets.push((_, __, dataItem) => {
    const label = valueLabel(root, (dataItem.dataContext as PartData).value, isVertical, format);
    valueLabels.push(label);
    fit();
    return am5.Bullet.new(root, { ...(isVertical ? { locationY: 1 } : { locationX: 1 }), sprite: label });
  });
  place(fit);
  series.data.setAll(parts.map((part) => ({
    ...part,
    columnSettings: {
      fill: resolve(element, part.color),
      stroke: resolve(element, part.color),
      ...buttonSettings(part, format, link),
    },
  })));
  return () => root.dispose();
};

/**
 * Draws bars or columns split into parts: side by side with a value on each, stacked with the total at the end, or stacked to 100%. The parts aren't focusable, because
 * a chart can have hundreds of them; the legend and the table are the keyboard path.
 * @param element The chart's element.
 * @param data The parts, the axis label of each place, and how to draw them.
 * @param format Formats a value for labels and tooltips.
 * @param still Whether to draw it without animation.
 * @param link What selecting a part does; null when parts aren't linked.
 * @returns Disposes the chart.
 */
export const drawGroupedBars = (element: HTMLElement, { parts, labels, isVertical, arrangement, isDated }: {
  readonly parts: readonly GroupedPart[]; readonly labels: readonly string[]; readonly isVertical: boolean; readonly arrangement: Arrangement; readonly isDated: boolean;
}, format: (value: number) => string, still: boolean, link: ChartLink | null) => {
  const [isStacked, isShares] = [arrangement !== "Clustered", arrangement === "Stacked100"];
  const hasNegative = parts.some((part) => part.items.some((item) => (item.value ?? 0) < 0));
  // Places are told apart by their number, because two can have the same label.
  const { root, chart, axes, space, names, place } = barChart(element, labels.map((label, index) => ({ label, part: String(index) })), isVertical, isDated, hasNegative, format, still, isShares);
  if (!isStacked) {
    // Leaves a gap between the bars of one place and those of the next.
    names.setAll({ cellStartLocation: (1 - CLUSTER_SHARE) / 2, cellEndLocation: (1 + CLUSTER_SHARE) / 2 });
  }
  const { most, shifts } = centerBars(parts.map((part) => part.items.map((item) => item.value)));
  const totals = labels.map((_, index) => parts.reduce((sum, part) => sum + (part.items[index].value ?? 0), 0));
  const texts = (isStacked ? totals : parts.flatMap((part) => part.items.map((item) => item.value ?? 0))).map(format);
  const valueLabels: am5.Label[] = [];
  /** Hides the values when they would run into each other: the bars of a place share its space unless they are stacked. */
  const fit = () => {
    const needed = isVertical ? widest(texts) : 12;
    valueLabels.forEach((label) => label.set("forceHidden", needed > space() / (isStacked ? 1 : most * 1.2)));
  };
  const addValue = (value: number | null | undefined) => {
    if (value === null || value === undefined) {
      return undefined;
    }
    const label = valueLabel(root, value, isVertical, format);
    valueLabels.push(label);
    fit();
    return am5.Bullet.new(root, { ...(isVertical ? { locationX: 0.5, locationY: 1 } : { locationX: 1, locationY: 0.5 }), sprite: label });
  };
  const keyed = <T extends object>(items: readonly T[]) => items.map((item, index) => ({ ...item, place: String(index) }));
  const placed = { ...axes, ...(isVertical ? { categoryXField: "place", valueYField: "drawn" } : { categoryYField: "place", valueXField: "drawn" }) };
  // Side by side, amCharts gives every place a slot for every part, so a bar's width is a share of such a slot: more than all of it when no place has all parts.
  const thickness = am5.percent(isStacked ? 70 : 90 * parts.length / most);
  const paper = resolve(element, "var(--color-paper-background)");
  // A position on the series, which the theme sets, would win over the position of each bar.
  const position = isStacked ? {} : { [isVertical ? "locationX" : "locationY"]: undefined };
  const drawnSeries = parts.map((part) => {
    const series = chart.series.push(am5xy.ColumnSeries.new(root, { ...placed, ...position, stacked: isStacked, clustered: !isStacked, fill: resolve(element, part.color) } as am5xy.IColumnSeriesSettings));
    series.columns.template.setAll({
      ...(isVertical ? { width: thickness, maxWidth: 80 } : { height: thickness }),
      ...(isStacked ? { stroke: paper, strokeWidth: 1 } : { strokeOpacity: 0 }), tooltipText: "",
    });
    series.columns.template.adapters.add("cursorOverStyle", (style, target) => {
      const item = target.dataItem?.dataContext as ChartItem | undefined;
      return link && item && canSelect(item) ? "pointer" : style;
    });
    describe(series.columns.template, format, link);
    if (!isStacked) {
      series.bullets.push((_, __, dataItem) => addValue((dataItem.dataContext as { readonly value: number | null }).value));
    }
    return series;
  });
  // The end of a stack with values below 0 isn't its total, and every stack of shares ends at 100%.
  const ends = isStacked && !isShares && !hasNegative ? chart.series.push(am5xy.LineSeries.new(root, placed as am5xy.ILineSeriesSettings)) : null;
  ends?.strokes.template.set("forceHidden", true);
  ends?.bullets.push((_, __, dataItem) => addValue((dataItem.dataContext as { readonly value: number }).value));
  place(fit);
  const sizes = parts.map((part) => part.items.map((item) => (isShares ? item.share : item.value) ?? null));
  const ofPlaces = labels.map((_, index) => sizes.map((values) => values[index]));
  /** The range of values the axis has to show, a little more for the room it leaves at the end. */
  const range = isShares ? 1 : 1.2 * [1, -1].reduce((sum, side) => sum + Math.max(0, ...ofPlaces.map((values) => {
    const own = values.map((value) => Math.max(0, side * (value ?? 0)));
    return isStacked ? own.reduce((total, value) => total + value, 0) : Math.max(0, ...own);
  })), 0);
  // The outline of a stacked part covers a pixel of it.
  const leastPixels = isStacked ? 4 : 3;
  let last = "";
  /** Gives the series their data, with values too small to see drawn larger; labels and tooltips keep the exact values. */
  const draw = () => {
    const length = isVertical ? chart.plotContainer.height() : chart.plotContainer.width();
    const drawn = ofPlaces.map((values) => visibleParts(values, length > 0 ? leastPixels * range / length : 0, isStacked));
    if (JSON.stringify(drawn) === last) {
      return;
    }
    last = JSON.stringify(drawn);
    valueLabels.length = 0;
    // Every series has an item for every place, because amCharts stacks items by their number.
    drawnSeries.forEach((series, part) => series.data.setAll(keyed(parts[part].items.map((item, index) => ({ ...item, drawn: drawn[index][part] })))));
    if (!isStacked) {
      drawnSeries.forEach((series, part) => series.dataItems.forEach((item, index) => item.set(isVertical ? "locationX" : "locationY", 0.5 + shifts[part][index])));
    }
    ends?.data.setAll(keyed(totals.map((value) => ({ value, drawn: value }))));
  };
  // What is too small to see depends on the chart's size.
  chart.plotContainer.onPrivate(isVertical ? "height" : "width", draw);
  draw();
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
