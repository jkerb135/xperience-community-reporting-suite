import { culture, text } from "./texts.ts";
import type { Grain, ReportFormat } from "./types.ts";

/**
 * Shows a value in its format, in the admin user's locale: grouped numbers, percentages of fractions, durations of seconds, currency amounts.
 * @param value The value; null shows as empty.
 * @param format The format.
 * @returns The text.
 */
export const formatValue = (value: number | string | null | undefined, format: ReportFormat): string => {
  if (value === null || value === undefined) {
    return "";
  }
  if (typeof value === "string" || format.kind === "Text") {
    return String(value);
  }
  switch (format.kind) {
    case "Percent":
      return new Intl.NumberFormat(culture(), { style: "percent", maximumFractionDigits: 1 }).format(value);
    case "Currency":
      return new Intl.NumberFormat(culture(), { style: "currency", currency: format.currencyCode || "USD" }).format(value);
    case "Duration": {
      const seconds = Math.round(value);
      const parts = [[Math.floor(seconds / 3600), text("duration.hours")], [Math.floor((seconds % 3600) / 60), text("duration.minutes")], [seconds % 60, text("duration.seconds")]] as const;
      // The two largest units that matter: "1h 5m", "3m 20s", "45s".
      const first = parts.findIndex(([amount]) => amount > 0);
      return first < 0 ? `0${text("duration.seconds")}` : parts.slice(first, first + 2).filter(([amount], index) => index === 0 || amount > 0).map(([amount, unit]) => `${amount}${unit}`).join(" ");
    }
    default:
      return new Intl.NumberFormat(culture(), { maximumFractionDigits: 2 }).format(value);
  }
};

/**
 * The change from the previous value as a percentage, for the Number tile's delta.
 * @param value The current value.
 * @param previous The previous period's value.
 * @returns The signed change as a fraction, or null when there is no previous value to divide by.
 */
export const change = (value: number, previous: number) => (previous === 0 ? null : (value - previous) / Math.abs(previous));

/**
 * Shows a day of a chart or table in the admin user's locale, for example "Nov 21".
 * @param day The day, "yyyy-MM-dd".
 * @param withYear Whether to add the year.
 * @returns The text.
 */
export const dayText = (day: string, withYear = false) =>
  new Intl.DateTimeFormat(culture(), { month: "short", day: "numeric", year: withYear ? "numeric" : undefined, timeZone: "UTC" }).format(new Date(`${day}T00:00:00Z`));

/**
 * Labels a date on the axis of a Line chart: the day, or the month for a chart by month, whose Januaries also name the year.
 * @param time The start of the period, in milliseconds.
 * @param grain The period.
 * @returns The text, for example "Nov 21" or "Jan 2026".
 */
export const axisText = (time: number, grain: Grain) => {
  const date = new Date(time);
  return grain === "Month"
    ? new Intl.DateTimeFormat(culture(), { month: "short", year: date.getUTCMonth() === 0 ? "numeric" : undefined, timeZone: "UTC" }).format(date)
    : dayText(date.toISOString().slice(0, 10));
};

/**
 * Gives where a label of a date axis belongs within its interval, so that it stands under the point of the date it names. The chart draws a point in
 * the middle of its day, week or month, while one label can span several of them.
 * @param start The date the label names, the start of its interval.
 * @param end The end of its interval.
 * @param grain The interval of the points.
 * @returns The place, from 0 for the start of the label's interval to 1 for its end.
 */
export const axisLabelLocation = (start: number, end: number, grain: Grain) => {
  const date = new Date(start);
  const next = grain === "Month" ? Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1) : start + (grain === "Week" ? 7 : 1) * 86_400_000;
  return end > start ? (next - start) / 2 / (end - start) : 0;
};
