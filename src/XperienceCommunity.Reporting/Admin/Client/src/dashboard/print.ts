import { COLUMNS, readingOrder, type Place } from "./layout.ts";
import { previousPeriod, rangeText, type ViewState } from "./range.ts";
import type { DashboardFilter, DashboardTile } from "./types.ts";
import type { TileLoad } from "./Tile.tsx";

/** The longest the page waits for tiles before it prints what has loaded. */
export const PRINT_WAIT_MS = 30_000;

/** The width, in CSS pixels, the dashboard is laid out at for paper; fits A4 and Letter landscape, and portrait with the browser's shrink to fit. */
export const PRINT_WIDTH = 960;

/**
 * The tiles as they print: in reading order, each with its share of the page width.
 * @param layout The places of the tiles shown.
 * @returns The tile IDs, heights in grid rows and widths in percent.
 */
export const printOrder = (layout: readonly Place[]) =>
  readingOrder(layout).map((tile) => ({ id: tile.id, h: tile.h, percent: (tile.w / COLUMNS) * 100 }));

/**
 * What the printed page says under the dashboard's name, so paper says which data it shows.
 * @param state The range and filters chosen.
 * @param filters The dashboard's filters, whose labels stand for the chosen values.
 * @param viewName The view shown; null without views.
 * @param printedAt When it was printed.
 * @param missing How many tiles have no data to print.
 * @returns The lines, in order.
 */
export const printHeader = (state: ViewState, filters: readonly DashboardFilter[], viewName: string | null, printedAt: Date, missing: number) => {
  const previous = previousPeriod(state);
  const chosen = filters.filter((filter) => state.filters[filter.identifier]).map((filter) => {
    const value = state.filters[filter.identifier]!;
    return `${filter.displayName}: ${filter.options.find((option) => option.value === value)?.label ?? value}`;
  });
  return [
    ...(viewName === null ? [] : [`View: ${viewName}`]),
    `${rangeText(state.from, state.to)}, compared with ${rangeText(previous.from, previous.to)}`,
    ...chosen,
    ...(missing === 0 ? [] : [`${missing} ${missing === 1 ? "tile" : "tiles"} couldn't load`]),
    `Printed ${printedAt.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" })}`,
  ];
};

/**
 * Whether the page can print: every tile shown has loaded, failed or found no data, or the wait is over.
 * @param tiles The tiles shown.
 * @param loads Where each tile's load stands.
 * @param waited How long the page has waited, in milliseconds.
 * @returns True to print.
 */
export const printReady = (tiles: readonly DashboardTile[], loads: Readonly<Record<number, TileLoad>>, waited: number) =>
  waited >= PRINT_WAIT_MS || tiles.every((tile) => tile.isHidden || (loads[tile.id] !== undefined && loads[tile.id]!.status !== "loading"));

/**
 * How many of the tiles shown have no data to print: still loading, failed, or refused by the server.
 * @param tiles The tiles shown.
 * @param loads Where each tile's load stands.
 * @returns The count.
 */
export const notLoaded = (tiles: readonly DashboardTile[], loads: Readonly<Record<number, TileLoad>>) =>
  tiles.filter((tile) => {
    const load = loads[tile.id];
    return !tile.isHidden && (load?.status !== "done" || load.answer.state === "Error" || load.answer.state === "InvalidRequest");
  }).length;
