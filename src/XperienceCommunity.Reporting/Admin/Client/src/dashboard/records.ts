import { formatValue } from "./format.ts";
import { culture, text } from "./texts.ts";
import type { Cell, ListRecordsResult } from "./types.ts";

/** What the records panel says above its table. */
export interface RecordsNote {
  /** What the user can't view; null when nothing is left out. */
  readonly notice: { readonly title: string; readonly body: string } | null;
  /** How many records there are, or why none are listed; null when the notice says it. */
  readonly status: string | null;
}

/**
 * Says how many records are listed, and how many the user can't view.
 * @param answer The ListRecords command's answer.
 * @param listed How many records the table lists; 0 without a table.
 * @returns The texts.
 */
export const describeRecords = (answer: ListRecordsResult, listed: number): RecordsNote => {
  const { visibleCount, hiddenCount, hasMore } = answer;
  const status = !answer.result ? answer.message : hasMore ? text("records.more", { count: listed }) : text("records.count", { count: listed });
  if (!answer.isFiltered) {
    return { notice: null, status };
  }
  // The records couldn't be counted, or the source can't tell.
  if (visibleCount === null || visibleCount === undefined || !hiddenCount) {
    return { notice: { title: text("records.filtered.title"), body: text("records.filtered") }, status };
  }
  const number = (value: number) => formatValue(value, { kind: "Number" });
  const hidden = { count: hiddenCount, hidden: number(hiddenCount) };
  if (visibleCount === 0) {
    return { notice: { title: text("records.none.title"), body: text("records.none", hidden) }, status: null };
  }
  return hasMore
    ? {
        notice: { title: text("records.hidden.more.title", { shown: number(listed), visible: number(visibleCount) }), body: text("records.hidden.more", hidden) },
        status: text("records.narrow"),
      }
    : { notice: { title: text("records.hidden.title", { shown: number(listed), total: number(visibleCount + hiddenCount) }), body: text("records.hidden", hidden) }, status: null };
};

/** How many records the panel shows at once. */
const pageSize = 25;

/**
 * Works out which records a page shows.
 * @param total How many records there are.
 * @param page The page, from 1.
 * @returns The page's first and last record, from 1, and how many pages there are.
 */
export const pageOf = (total: number, page: number) => ({
  first: (page - 1) * pageSize + 1,
  last: Math.min(page * pageSize, total),
  pages: Math.ceil(total / pageSize),
});

/**
 * Sorts records by a column: numbers by size, moments and days by time, texts as the user's language does. Records without a value come last in
 * both directions, and equal ones keep their order.
 * @param rows The records; they aren't changed.
 * @param column The index of the column.
 * @param descending Whether the largest comes first.
 * @returns The records in order.
 */
export const sortRecords = (rows: readonly (readonly Cell[])[], column: number, descending: boolean) => {
  const { compare } = new Intl.Collator(culture(), { numeric: true });
  const isEmpty = (cell: Cell) => cell === null || cell === undefined || cell === "";
  // Moments and days are written year first, so their text sorts by time.
  const written = (cell: Cell) => typeof cell !== "object" || cell === null ? String(cell) : "time" in cell ? cell.time : cell.day;
  return [...rows].sort(({ [column]: a }, { [column]: b }) => {
    if (isEmpty(a) || isEmpty(b)) {
      return Number(isEmpty(a)) - Number(isEmpty(b));
    }
    const order = typeof a === "number" && typeof b === "number" ? a - b : compare(written(a), written(b));
    return descending ? -order : order;
  });
};
