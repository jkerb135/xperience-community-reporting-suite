import { axisText, periodText } from "./format.ts";
import { periodsBetween } from "./range.ts";
import type { Grain } from "./types.ts";

/** A funnel step with its rates. */
export interface FunnelStep {
  readonly label: string;
  readonly value: number;
  /** The step's value as a fraction of the first step's; null when the first step is 0. */
  readonly ofFirst: number | null;
  /** The step's value as a fraction of the step before; null for the first step, or when the step before is 0. */
  readonly fromPrevious: number | null;
}

/**
 * Gives a value as a fraction of another.
 * @param value The value.
 * @param of The value it is a share of.
 * @returns The fraction; null when the other value is 0, which has no rate.
 */
const rate = (value: number, of: number) => (of === 0 ? null : value / of);

/**
 * Gives a funnel's steps with their rates, in the order the widget gave them.
 * @param rows The steps.
 * @returns The steps with each one's share of the first step and of the step before.
 */
export const funnelSteps = (rows: readonly { readonly label: string; readonly value: number }[]): FunnelStep[] =>
  rows.map((row, index) => ({
    label: row.label,
    value: row.value,
    ofFirst: rate(row.value, rows[0].value),
    fromPrevious: index === 0 ? null : rate(row.value, rows[index - 1].value),
  }));

/**
 * Gives the parts of bars as fractions of their bar's total.
 * @param parts Each part's value in every bar; null where it has none.
 * @returns For each part its fraction in every bar; null where the part has no value or the bar's total is 0.
 */
export const sharesOf = (parts: readonly (readonly (number | null)[])[]): (number | null)[][] =>
  parts.map((values) => values.map((value, bar) => (value === null ? null : rate(value, parts.reduce((sum, part) => sum + (part[bar] ?? 0), 0)))));

/**
 * Tells whether a donut leaves out part of its total: groups past the tile's top N.
 * @param values The slices' values.
 * @param total What the slices are shares of; null when the values don't add up.
 * @returns True when the slices add up to another value than the total, beyond rounding of decimals.
 */
export const leavesOut = (values: readonly number[], total: number | null) =>
  total !== null && Math.abs(total - values.reduce((sum, value) => sum + value, 0)) > Math.abs(total) * 1e-9;

/**
 * Splits a map's rows into the countries it shades and the rows listed under it.
 * @param rows The rows, in the order to list them.
 * @param known The country codes the map has.
 * @returns The rows with a code the map has, and the others: those without a code or with one the map doesn't have.
 */
export const splitMap = <T extends { readonly countryCode?: string | null }>(rows: readonly T[], known: ReadonlySet<string>) => ({
  placed: rows.filter((row) => row.countryCode && known.has(row.countryCode)),
  unplaced: rows.filter((row) => !row.countryCode || !known.has(row.countryCode)),
});

/** A place on the axis of bars or columns. */
export interface Place {
  /** The text on the axis. */
  readonly label: string;
  /** The full name, which is longer than the text on the axis for a period. */
  readonly name: string;
  /** Which row stands here; -1 for a period without one. */
  readonly index: number;
}

/**
 * Gives the places on the axis of bars or columns: one per row or, for rows that are periods, one per period from the first to the last, so that a
 * period without a row leaves a gap.
 * @param rows The rows in display order.
 * @param grain The period a row with a day stands for.
 * @returns The places in order.
 */
export const placesOf = (rows: readonly { readonly label: string; readonly day?: string | null }[], grain: Grain): Place[] => {
  const [first, last] = [rows[0]?.day, rows[rows.length - 1]?.day];
  return first && last
    ? periodsBetween(first, last, grain).map((day) => ({ label: axisText(Date.parse(day), grain), name: periodText(day, grain), index: rows.findIndex((row) => row.day === day) }))
    : rows.map((row, index) => ({ label: row.label, name: row.label, index }));
};
