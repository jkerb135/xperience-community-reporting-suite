import { culture, text } from "./texts.ts";
import type { DashboardFilter, FilterOption, Grain } from "./types.ts";

/** The chosen values per filter identifier; an empty list is "All", and a filter left as the view sets it is absent. */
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
 * Gives a day as Kentico's date fields take it: its midnight in the browser's time zone. They turn a clicked day into a date in that zone.
 * @param day The day.
 * @returns The date.
 */
export const toLocalDate = (day: string) => new Date(`${day}T00:00:00`);

/**
 * Reads the day of a date a Kentico date field gives.
 * @param date The date.
 * @returns Its day in the browser's time zone, as "yyyy-MM-dd".
 */
export const toLocalDay = (date: Date) =>
  [String(date.getFullYear()).padStart(4, "0"), String(date.getMonth() + 1).padStart(2, "0"), String(date.getDate()).padStart(2, "0")].join("-");

/**
 * Checks a range someone picked, as the server does.
 * @param from The first day.
 * @param to The last day.
 * @param today Today.
 * @param maxDays The longest range allowed.
 * @returns Why it is refused, or null for a range that can be shown.
 */
export const rangeProblem = (from: string, to: string, today: string, maxDays: number) =>
  from > to ? text("range.reversed") : to > today ? text("range.nofuture") : lengthOf(from, to) > maxDays ? text("range.long", { count: maxDays }) : null;

/**
 * Moves a preset that ended today along when a new day has begun. A custom range, or a preset the user stepped back, keeps its days.
 * @param state The current state.
 * @param before The day that was today when the state was set.
 * @param today Today.
 * @returns The state for today; the same object when nothing moves.
 */
export const rollOver = (state: ViewState, before: string, today: string): ViewState =>
  state.preset !== "custom" && state.to === before && before !== today ? presetState(state.preset, today, state.filters) : state;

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
 * The last day of the period a point starts: the day itself, the Sunday of its week or the last day of its month.
 * @param day The point's day, the start of its period.
 * @param grain The period.
 * @returns The last day.
 */
export const periodEnd = (day: string, grain: Grain) => {
  if (grain === "Day") {
    return day;
  }
  if (grain === "Week") {
    return addDays(day, 6);
  }
  const date = new Date(`${day}T00:00:00Z`);
  return new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1, 0)).toISOString().slice(0, 10);
};

/**
 * Lists every period from the first to the last one, so that a chart keeps a gap for one without a value.
 * @param first The start of the first period.
 * @param last The start of the last one.
 * @param grain The period.
 * @returns The starts of the periods, in order.
 */
export const periodsBetween = (first: string, last: string, grain: Grain) => {
  const starts: string[] = [];
  for (let start = first; start <= last; start = addDays(periodEnd(start, grain), 1)) {
    starts.push(start);
  }
  return starts;
};

/**
 * Gives the days a point of a line stands for, as far as they are in the chart's range.
 * @param day The point's day, the start of its period.
 * @param grain The period.
 * @param from The range's first day.
 * @param to The range's last day.
 * @returns The first and last day.
 */
export const periodOf = (day: string, grain: Grain, from: string, to: string) => {
  const end = periodEnd(day, grain);
  return { from: day < from ? from : day, to: end > to ? to : end };
};

/**
 * Shows a range as the admin user's locale writes it, for example "Nov 21 – Dec 20, 2026".
 * @param from The first day.
 * @param to The last day.
 * @returns The text.
 */
export const rangeText = (from: string, to: string) =>
  new Intl.DateTimeFormat(culture(), { month: "short", day: "numeric", year: "numeric", timeZone: "UTC" }).formatRange(toDate(from), toDate(to));

/**
 * Reads the state saved for a dashboard in this tab, refusing one that no longer fits: a range past today, longer than the
 * maximum, or filter values no longer offered. A preset that ended on the day it was saved ends today.
 * @param saved The saved JSON, or null. Its "today" is the day it was saved.
 * @param today Today.
 * @param maxDays The longest range allowed.
 * @param offered The values each dashboard filter offers now.
 * @returns The saved state, or null to use the dashboard's default.
 */
export const readState = (saved: string | null, today: string, maxDays: number, offered: Readonly<Record<string, readonly string[]>>): ViewState | null => {
  try {
    const state = JSON.parse(saved ?? "null") as (ViewState & { readonly today?: string }) | null;
    const isDay = (value: unknown) => typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);
    if (!state || !isDay(state.from) || !isDay(state.to) || state.to > today || state.from > state.to || lengthOf(state.from, state.to) > maxDays) {
      return null;
    }
    const filters = Object.fromEntries(Object.entries(state.filters ?? {})
      .filter(([, values]) => Array.isArray(values))
      .map(([id, values]) => [id, values.filter((value) => offered[id]?.includes(value)), values.length] as const)
      // Without any of its values left, the filter goes back to how the view sets it; one chosen as "All" stays "All".
      .filter(([, values, before]) => values.length > 0 || before === 0)
      .map(([id, values]) => [id, values]));
    const preset = [7, 30, 90].includes(state.preset as number) ? state.preset : "custom";
    return rollOver({ preset, from: state.from, to: state.to, filters }, state.today ?? today, today);
  } catch {
    return null;
  }
};

/**
 * The values each offered filter has now: those the view locks, those chosen, or those the view or the dashboard opens with.
 * @param chosen The chosen values.
 * @param filters The filters the page offers.
 * @returns The values in use by filter identifier; a filter on "All" is absent.
 */
export const valuesInUse = (chosen: FilterValues, filters: readonly DashboardFilter[]): FilterValues =>
  Object.fromEntries(filters
    .map(({ identifier, rule }) => [identifier, (rule?.isLocked ? undefined : chosen[identifier]) ?? rule?.values.map((option) => option.value) ?? []] as const)
    .filter(([, values]) => values.length > 0));

/**
 * The choices to keep and send after the values in use were changed. A filter that has what the view opens with isn't sent, so it follows the
 * view, and "All" is sent when the view opens with something else. Choices for filters the page doesn't offer, or the view locks, stay for
 * the other views.
 * @param wanted The new values in use; a filter that is absent is on "All".
 * @param filters The filters the page offers.
 * @param before The choices so far.
 * @returns The new choices.
 */
export const choicesFor = (wanted: FilterValues, filters: readonly DashboardFilter[], before: FilterValues): FilterValues => {
  const next = { ...before };
  for (const { identifier, rule } of filters.filter((filter) => !filter.rule?.isLocked)) {
    const values = wanted[identifier] ?? [];
    const opensWith = rule?.values.map((option) => option.value) ?? [];
    // A view that opens with values this user may not see shows no data, which "All" isn't.
    if (values.length === opensWith.length && values.every((value) => opensWith.includes(value)) && !(rule && opensWith.length === 0)) {
      delete next[identifier];
    } else {
      next[identifier] = values;
    }
  }
  return next;
};

/**
 * The choices that don't carry over to another view: those for a filter it opens with values of its own, or with a value it doesn't offer. A choice over the
 * values the dashboard opens with stays.
 * @param chosen The choices so far.
 * @param filters The filters of the view being opened.
 * @returns The identifiers of the filters whose choice goes.
 */
export const droppedOnOpen = (chosen: FilterValues, filters: readonly DashboardFilter[]) =>
  filters.filter(({ identifier, rule, options }) => chosen[identifier] && !rule?.isLocked
    && ((rule && !rule.isOfDashboard) || chosen[identifier]!.some((value) => ![...options, ...rule?.values ?? []].some((option) => option.value === value)))).map((filter) => filter.identifier);

/**
 * The filter values after a chart item was selected: its value alone, or "All" when only that was in use. Other filters keep their values.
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
 * Gives the filters that only chart items set the value of the last item selected for them, so that the page can name it.
 * @param filters The filters as the server gives them, or as they were after the last selection.
 * @param selected The last selected value by filter identifier.
 * @returns The filters.
 */
export const withSelected = (filters: readonly DashboardFilter[], selected: Readonly<Record<string, FilterOption>>): readonly DashboardFilter[] =>
  filters.map((filter) => filter.byItemOnly && selected[filter.identifier] ? { ...filter, options: [selected[filter.identifier]!] } : filter);

/**
 * Reads the values of selected chart items saved in this tab.
 * @param saved The saved JSON, or null.
 * @returns The value with its name by filter identifier; none when the text can't be read.
 */
export const readSelected = (saved: string | null): Readonly<Record<string, FilterOption>> => {
  try {
    return Object.fromEntries(Object.entries(JSON.parse(saved ?? "{}") as Record<string, FilterOption>)
      .filter(([, item]) => typeof item?.value === "string" && typeof item.label === "string"));
  } catch {
    return {};
  }
};

/**
 * Names the filter values in use.
 * @param values The values by filter identifier.
 * @param filters The filters the dashboard offers; values of any other, such as a hidden one, aren't used and aren't named.
 * @returns One text per filter in use, such as "Country: France, Germany". A value that no longer exists shows as stored.
 */
export const filterTexts = (values: FilterValues, filters: readonly DashboardFilter[]) =>
  filters.flatMap((filter) => {
    // The view's values come with their labels, because the filter may not offer them to this user.
    const known = [...filter.options, ...filter.rule?.values ?? []];
    const names = values[filter.identifier]?.map((value) => known.find((option) => option.value === value)?.label ?? value);
    return names ? [`${filter.displayName}: ${names.join(", ")}`] : [];
  });

/**
 * The sessionStorage key of a dashboard's state; state lives per tab and never in the URL.
 * @param dashboardId The dashboard.
 * @returns The key.
 */
export const stateKey = (dashboardId: number) => `xperience-community-reporting:dashboard:${dashboardId}`;

/**
 * Finds the filters in use that a tile doesn't apply, because its data can't be filtered that way, an editor chose so, or it always uses values of its own.
 * @param tile The tile, with the filters it reads.
 * @param filters The dashboard's filters.
 * @param inUse The values in use per filter; a filter on All is absent.
 * @returns The filters, in the dashboard's order.
 */
export const ignoredFilters = <T extends Pick<DashboardFilter, "identifier">>(tile: { readonly filters: readonly string[] }, filters: readonly T[], inUse: FilterValues): T[] =>
  filters.filter((filter) => inUse[filter.identifier] && !tile.filters.includes(filter.identifier));
