import * as am5 from "@amcharts/amcharts5";
import * as am5map from "@amcharts/amcharts5/map";
import worldLow from "@amcharts/amcharts5-geodata/worldLow";
import { linkText, plain, resolve, rootIn, type ChartLink } from "./charts.ts";

/** One country of a map: a row with a code the map has. */
export interface MapPart {
  readonly label: string;
  readonly value: number;
  readonly countryCode: string;
  /** The value of the chart's link filter that selecting the country sets; none for no link. */
  readonly filterValue?: string | null;
}

/** The outlines the map leaves out: Antarctica, which would take a band of the tile for no data. */
const LEFT_OUT = ["AQ"];

/** The codes of the countries the world map draws. */
export const worldCodes: ReadonlySet<string> = new Set(worldLow.features.map((feature) => String(feature.id)).filter((code) => !LEFT_OUT.includes(code)));

/**
 * Draws a world map with each country shaded by its value, light to dark in the product color, and a scale under it; countries without a
 * value stay light grey. The map doesn't pan or zoom.
 * @param element The chart's element.
 * @param parts The countries with a value.
 * @param format Formats a value for tooltips and the scale.
 * @param still Whether to draw it without animation.
 * @param link What selecting a country does; null when countries aren't linked. Linked countries are focusable buttons.
 * @returns Disposes the chart.
 */
export const drawMap = (element: HTMLElement, parts: readonly MapPart[], format: (value: number) => string, still: boolean, link: ChartLink | null) => {
  const root = rootIn(element, still);
  const chart = root.container.children.push(am5map.MapChart.new(root, {
    projection: am5map.geoNaturalEarth1(), panX: "none", panY: "none", wheelX: "none", wheelY: "none", pinchZoom: false, maxPanOut: 0,
  }));
  const series = chart.series.push(am5map.MapPolygonSeries.new(root, { geoJSON: worldLow, exclude: LEFT_OUT, valueField: "value", calculateAggregates: true }));
  const dark = resolve(element, "var(--color-product)");
  const light = am5.Color.lighten(dark, 0.7);
  series.mapPolygons.template.setAll({
    fill: resolve(element, "var(--color-divider-default)"), stroke: resolve(element, "var(--color-paper-background)"), strokeWidth: 0.5,
    templateField: "polygonSettings", tooltipText: "",
  });
  series.mapPolygons.template.adapters.add("tooltipText", (_, target) => {
    const row = target.dataItem?.dataContext as (MapPart & { readonly name?: string }) | undefined;
    if (!row) {
      return "";
    }
    return row.label === undefined ? plain(row.name ?? "") : plain(`${row.label}: ${format(row.value)}${link && row.filterValue ? `. ${linkText(link)}` : ""}`);
  });
  series.mapPolygons.template.events.on("click", (event) => {
    const row = event.target.dataItem?.dataContext as MapPart | undefined;
    if (link && row?.filterValue) {
      link.select(row.filterValue);
    }
  });
  series.set("heatRules", [{ target: series.mapPolygons.template, dataField: "value", min: light, max: dark, key: "fill" }]);
  series.data.setAll(parts.map((part) => ({
    ...part,
    id: part.countryCode,
    polygonSettings: link && part.filterValue
      ? { cursorOverStyle: "pointer", focusable: true, role: "button", ariaLabel: `${part.label}: ${format(part.value)}. ${linkText(link)}` }
      : {},
  })));
  const values = parts.map((part) => part.value);
  const legend = chart.children.push(am5.HeatLegend.new(root, {
    orientation: "horizontal", startColor: light, endColor: dark, startText: plain(format(Math.min(...values, 0))), endText: plain(format(Math.max(...values, 0))),
    x: am5.p50, centerX: am5.p50, y: am5.percent(100), centerY: am5.percent(100), width: am5.percent(40), stepCount: 5,
  }));
  legend.startLabel.setAll({ populateText: false });
  legend.endLabel.setAll({ populateText: false });
  return () => root.dispose();
};
