import { formatValue } from "./format.ts";
import { text } from "./texts.ts";
import type { ListRecordsResult } from "./types.ts";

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
