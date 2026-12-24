import type { FilterRuleOption } from "./FilterRuleSection.tsx";
import type { FilterValues } from "./range.ts";
import { text } from "./texts.ts";
import type { DashboardFilter, ViewFilterMode, ViewFilters } from "./types.ts";

/**
 * Lists what a view can do with a filter; the first is what happens without a rule.
 * @param filter The filter.
 * @param mode What the view does with it now.
 * @returns The options.
 */
export const ruleOptions = (filter: DashboardFilter, mode: ViewFilterMode | "Open"): readonly FilterRuleOption[] => {
  // Nobody can filter the dashboard by a hidden one, so only a lock changes anything; the others are offered only while they are still set.
  const hidden = filter.isHidden ? text("views.filter.hidden") : undefined;
  return [
    { value: "Open", label: text("views.filter.open"), explanation: hidden },
    ...(!filter.isHidden || mode === "Preset" ? [{ value: "Preset", label: text("views.filter.preset"), explanation: hidden ?? text("views.filter.preset.explanation"), hasValues: true }] : []),
    { value: "Locked", label: text("views.filter.locked"), explanation: hidden ?? text("views.filter.locked.explanation"), hasValues: true },
    ...(!filter.isHidden || mode === "Excluded" ? [{ value: "Excluded", label: text("views.filter.excluded"), explanation: hidden ?? text("views.filter.excluded.explanation") }] : []),
  ];
};

/**
 * Gives the rules after a filter's choice changed.
 * @param rules The rules before.
 * @param identifier The filter.
 * @param chosen The value of the option chosen.
 * @param values The filter's values.
 * @returns The rules; an open filter has none.
 */
export const withRule = (rules: ViewFilters, identifier: string, chosen: string, values: readonly string[]): ViewFilters => {
  const { [identifier]: _, ...others } = rules;
  return chosen === "Open" ? others : { ...others, [identifier]: { mode: chosen as ViewFilterMode, values: chosen === "Excluded" ? [] : values } };
};

/**
 * Tells whether every rule has the values it needs.
 * @param rules The rules.
 * @returns False when one that opens with values, or is locked to them, has none.
 */
export const areComplete = (rules: ViewFilters): boolean => Object.values(rules).every((rule) => rule.mode === "Excluded" || rule.values.length > 0);

/**
 * Gives the rules of a new view that shows what the page shows: the filters in use, and what the view shown leaves out.
 * @param inUse The values in use by filter identifier.
 * @param filters The filters the page offers.
 * @param shown The rules of the view shown; null for the whole dashboard.
 * @returns The rules.
 */
export const rulesInUse = (inUse: FilterValues, filters: readonly DashboardFilter[], shown: ViewFilters | null): ViewFilters => ({
  ...Object.fromEntries(Object.entries(shown ?? {}).filter(([, rule]) => rule.mode === "Excluded")),
  ...Object.fromEntries(Object.entries(inUse).map(([id, values]) =>
    [id, { mode: filters.find((filter) => filter.identifier === id)?.rule?.isLocked ? "Locked" as const : "Preset" as const, values }])),
});
