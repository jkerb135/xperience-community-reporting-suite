import { text } from "./texts.ts";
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
