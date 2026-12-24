import { text } from "./texts.ts";
import type { FilterValues } from "./range.ts";
import type { DashboardFilter, FilterOption } from "./types.ts";

/**
 * What a filter's multi-select lists: the filter's options, the values the view opens with, and the chosen values that are no longer offered.
 * The last two need an option of their own, or nobody could take them out.
 */
export const optionsOf = (filter: DashboardFilter, chosen: readonly string[]): readonly FilterOption[] => {
  const listed = [...filter.options, ...(filter.rule?.values ?? []), ...chosen.map((value) => ({ value, label: text("filters.gone", { value }) }))];
  // The first option of a value wins, so one that is still offered keeps its place and its label.
  return listed.filter((option, index) => listed.findIndex((other) => other.value === option.value) === index);
};

/**
 * The chosen values after a change in a multi-select.
 * They follow the order of the options, so the same choice always compares equal. Values without an option come first and stay: nobody saw them, so nobody took them out.
 * @param options What the multi-select lists.
 * @param before The values chosen before the change.
 * @param after The values of the options chosen now.
 */
export const chosenAfter = (options: readonly FilterOption[], before: readonly string[], after: readonly string[]): string[] => [
  ...before.filter((value) => !options.some((option) => option.value === value)),
  ...options.map((option) => option.value).filter((value) => after.includes(value)),
];

/** A filter in use, as the bar of applied filters names it. */
export interface AppliedFilter {
  readonly identifier: string;
  readonly name: string;
  /** The labels of its values, in the order of the options; at least one. */
  readonly labels: readonly string[];
  /** Whether the view locks it, so it can't be taken out. */
  readonly isLocked: boolean;
}

/**
 * Names the filters in use.
 * @param filters The filters the page offers.
 * @param inUse The values in use by filter identifier; "All" is left out.
 * @returns The filters with a value, in the order of the Filters panel.
 */
export const appliedFilters = (filters: readonly DashboardFilter[], inUse: FilterValues): readonly AppliedFilter[] =>
  filters.filter(({ identifier }) => inUse[identifier]?.length).map((filter) => ({
    identifier: filter.identifier,
    name: filter.displayName,
    labels: optionsOf(filter, inUse[filter.identifier]!).filter(({ value }) => inUse[filter.identifier]!.includes(value)).map(({ label }) => label),
    isLocked: filter.rule?.isLocked ?? false,
  }));

/**
 * Says what a tile or a view does with a filter, for the heading of its section.
 * @param filter The filter.
 * @param label What it does, for example "Always use chosen values".
 * @param values The values it does that with; none when it has no values.
 * @returns For example "Always use chosen values: Germany, France".
 */
export const describeRule = (filter: DashboardFilter, label: string, values: readonly string[]): string =>
  values.length === 0 ? label : `${label}: ${optionsOf(filter, values).filter(({ value }) => values.includes(value)).map((option) => option.label).join(", ")}`;
