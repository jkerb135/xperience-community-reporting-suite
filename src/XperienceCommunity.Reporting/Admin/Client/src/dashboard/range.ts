import type { DashboardFilter } from "./types.ts";

/** The chosen values per filter identifier; a filter left on "All" is absent, any other has at least one. */
export type FilterValues = Readonly<Record<string, readonly string[]>>;

/** The dashboard's date range and filter choices, kept per dashboard for the browser tab. Days are "yyyy-MM-dd". */
export interface ViewState {
  /** The preset length in days, or "custom" for a range picked in the calendar. */
  readonly preset: number | "custom";
  readonly from: string;
  readonly to: string;
  readonly filters: FilterValues;
}

const DAY_MS = 86_400_000;

/**
 * Reads a "yyyy-MM-dd" day as midnight UTC.
 * @param day The day.
 * @returns The date.
 */
export const toDate = (day: string) => new Date(`${day}T00:00:00Z`);

/**
 * Writes a date's UTC day as "yyyy-MM-dd".
 * @param date The date.
 * @returns The day.
 */
export const toDay = (date: Date) => date.toISOString().slice(0, 10);

/**
 * Moves a day by whole days.
 * @param day The day.
 * @param days Days to add; negative goes back.
 * @returns The new day.
 */
export const addDays = (day: string, days: number) => toDay(new Date(toDate(day).getTime() + days * DAY_MS));

/**
 * Counts the days of a range, both ends included.
 * @param from The first day.
 * @param to The last day.
 * @returns The count.
 */
export const lengthOf = (from: string, to: string) => Math.round((toDate(to).getTime() - toDate(from).getTime()) / DAY_MS) + 1;

/**
 * The range of a preset: the given number of days ending today.
 * @param days The preset length.
 * @param today Today.
 * @returns The state with no filters chosen.
 */
export const presetState = (days: number, today: string, filters: FilterValues = {}): ViewState =>
  ({ preset: days, from: addDays(today, 1 - days), to: today, filters });

/**
 * Steps the range back or forward by its own length; a step that would pass today is refused.
 * @param state The current state.
 * @param direction -1 for the previous period, 1 for the next.
 * @param today Today.
 * @returns The stepped state, or null when the next period would end after today.
 */
export const stepRange = (state: ViewState, direction: -1 | 1, today: string): ViewState | null => {
  const days = lengthOf(state.from, state.to) * direction;
  const to = addDays(state.to, days);
  return to > today ? null : { ...state, from: addDays(state.from, days), to };
};

/**
 * The period the range is compared with: the same number of days just before it.
 * @param state The current state.
 * @returns The previous period's first and last day.
 */
export const previousPeriod = (state: ViewState) => {
  const days = lengthOf(state.from, state.to);
  return { from: addDays(state.from, -days), to: addDays(state.from, -1) };
};

/**
 * Shows a range as the admin user's locale writes it, for example "Nov 21 – Dec 20, 2026".
 * @param from The first day.
 * @param to The last day.
 * @returns The text.
 */
export const rangeText = (from: string, to: string) =>
  new Intl.DateTimeFormat(undefined, { month: "short", day: "numeric", year: "numeric", timeZone: "UTC" }).formatRange(toDate(from), toDate(to));

/**
 * Reads the state saved for a dashboard in this tab, refusing one that no longer fits: a range past today, longer than the
 * maximum, or filter values no longer offered.
 * @param saved The saved JSON, or null.
 * @param today Today.
 * @param maxDays The longest range allowed.
 * @param offered The values each dashboard filter offers now.
 * @returns The saved state, or null to use the dashboard's default.
 */
export const readState = (saved: string | null, today: string, maxDays: number, offered: Readonly<Record<string, readonly string[]>>): ViewState | null => {
  try {
    const state = JSON.parse(saved ?? "null") as ViewState | null;
    const isDay = (value: unknown) => typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);
    if (!state || !isDay(state.from) || !isDay(state.to) || state.to > today || state.from > state.to || lengthOf(state.from, state.to) > maxDays) {
      return null;
    }
    const filters = Object.fromEntries(Object.entries(state.filters ?? {})
      .map(([id, values]) => [id, Array.isArray(values) ? values.filter((value) => offered[id]?.includes(value)) : []] as const)
      .filter(([, values]) => values.length > 0));
    return { preset: state.preset === "custom" || [7, 30, 90].includes(state.preset) ? state.preset : "custom", from: state.from, to: state.to, filters };
  } catch {
    return null;
  }
};

/**
 * The filter choices after a chart item was selected: its value alone, or "All" when only that was chosen. Other filters keep their values.
 * @param filters The chosen values now.
 * @param filter The identifier of the filter the item stands for.
 * @param value The item's value of that filter.
 * @returns The new choices.
 */
export const selectLinked = (filters: FilterValues, filter: string, value: string): FilterValues => {
  const { [filter]: chosen, ...rest } = filters;
  return chosen?.length === 1 && chosen[0] === value ? rest : { ...rest, [filter]: [value] };
};

/**
 * Names the chosen filter values.
 * @param values The chosen values by filter identifier.
 * @param filters The filters the dashboard offers; values of any other, such as a hidden one, aren't used and aren't named.
 * @returns One text per filter in use, such as "Country: France, Germany". A value that no longer exists shows as stored.
 */
export const filterTexts = (values: FilterValues, filters: readonly DashboardFilter[]) =>
  filters.filter((filter) => values[filter.identifier]).map((filter) =>
    `${filter.displayName}: ${values[filter.identifier]!.map((value) => filter.options.find((option) => option.value === value)?.label ?? value).join(", ")}`);

/**
 * The sessionStorage key of a dashboard's state; state lives per tab and never in the URL.
 * @param dashboardId The dashboard.
 * @returns The key.
 */
export const stateKey = (dashboardId: number) => `xperience-community-reporting:dashboard:${dashboardId}`;
