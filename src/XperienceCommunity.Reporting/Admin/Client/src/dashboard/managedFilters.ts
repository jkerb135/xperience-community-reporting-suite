import { text } from "./texts.ts";
import type { FilterOption, ManagedFilter, ManagedFilterList } from "./types.ts";

/**
 * Says which tiles a filter of the dashboard changes.
 * @param filter The filter.
 * @param tileCount How many tiles the dashboard has.
 * @returns A text such as "Used by 2 of 5 tiles: Revenue, Orders".
 */
export const usageText = (filter: ManagedFilter, tileCount: number) => filter.usedBy.length === 0
  ? text("managefilters.unused")
  : text("managefilters.usedby", { number: filter.usedBy.length, count: tileCount, tiles: filter.usedBy.map((tile) => tile.title).join(", ") });

/**
 * Lists the filters that can still be added, in the server's order: those that tiles use come first.
 * @param list The filters the dashboard has or can have.
 * @param chosen The identifiers of those chosen so far.
 * @returns The filters as options; the name of one without a tile says so.
 */
export const addableFilters = (list: ManagedFilterList, chosen: readonly string[]): FilterOption[] => list.filters
  .filter((filter) => !chosen.includes(filter.identifier))
  .map((filter) => ({ value: filter.identifier, label: filter.usedBy.length > 0 ? filter.displayName : text("managefilters.add.unused", { filter: filter.displayName }) }));

/**
 * Lists the filters that would change a tile and that the dashboard doesn't have.
 * @param list The filters the dashboard has or can have.
 * @param tileId The tile.
 * @returns The filters.
 */
export const missingFilters = (list: ManagedFilterList, tileId: number) =>
  list.filters.filter((filter) => !list.chosen.includes(filter.identifier) && filter.usedBy.some((tile) => tile.id === tileId));
