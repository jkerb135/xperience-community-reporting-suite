import { text } from "./texts.ts";

/** What a chart item offers when it is selected, or a number for itself. */
export interface ChartItem {
  readonly label: string;
  /** The value of the chart's link filter that selecting the item sets; none for no link. */
  readonly filterValue?: string | null;
  /** What the filter calls that value, when the label says more, as for a part of a bar. */
  readonly filterLabel?: string;
  /** What the server finds the item's records by; none when the user can't list them. */
  readonly recordsKey?: string | null;
  /** The day a point of a line, or a bar by date, starts its period on; none for an item of the whole range. */
  readonly day?: string;
}

/** A place in the window, to open a menu at. */
export interface Spot {
  readonly x: number;
  readonly y: number;
}

/** What selecting a chart's items does. */
export interface ChartLink {
  /** The name of the filter the items stand for, as the Filters panel shows it; null when they only have records. */
  readonly filter: string | null;
  /**
   * Does what the item offers, or asks which when it offers both.
   * @param item The item.
   * @param at Where it was selected.
   */
  readonly select: (item: ChartItem, at: Spot) => void;
}

/**
 * Tells whether selecting an item does anything.
 * @param item The item.
 * @returns True when it filters or has records to show.
 */
export const canSelect = (item: ChartItem) => Boolean(item.filterValue || item.recordsKey);

/**
 * Says what selecting an item does.
 * @param item An item that can be selected.
 * @param filter The name of the filter it stands for.
 * @returns For example "Select to filter by Country".
 */
export const selectHint = (item: ChartItem, filter: string | null) =>
  item.filterValue && item.recordsKey ? text("chart.choices", { filter: filter ?? "" })
    : item.filterValue ? text("chart.link", { filter: filter ?? "" })
    : text("chart.records");

/**
 * Finds where to open a menu for an element.
 * @param element The element; null for none.
 * @returns The bottom left corner of the element.
 */
export const spotBelow = (element: Element | null): Spot => {
  const box = element?.getBoundingClientRect();
  return { x: box?.left ?? 0, y: box?.bottom ?? 0 };
};
