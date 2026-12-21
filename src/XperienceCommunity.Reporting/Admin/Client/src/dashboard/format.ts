import type { ReportFormat } from "./types.ts";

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
      return new Intl.NumberFormat(undefined, { style: "percent", maximumFractionDigits: 1 }).format(value);
    case "Currency":
      return new Intl.NumberFormat(undefined, { style: "currency", currency: format.currencyCode || "USD" }).format(value);
    case "Duration": {
      const seconds = Math.round(value);
      const parts = [[Math.floor(seconds / 3600), "h"], [Math.floor((seconds % 3600) / 60), "m"], [seconds % 60, "s"]] as const;
      // The two largest units that matter: "1h 5m", "3m 20s", "45s".
      const first = parts.findIndex(([amount]) => amount > 0);
      return first < 0 ? "0s" : parts.slice(first, first + 2).filter(([amount], index) => index === 0 || amount > 0).map(([amount, unit]) => `${amount}${unit}`).join(" ");
    }
    default:
      return new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 }).format(value);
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
  new Intl.DateTimeFormat(undefined, { month: "short", day: "numeric", year: withYear ? "numeric" : undefined, timeZone: "UTC" }).format(new Date(`${day}T00:00:00Z`));
