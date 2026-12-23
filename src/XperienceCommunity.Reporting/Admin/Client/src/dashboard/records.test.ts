import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { describeRecords, pageOf, sortRecords } from "./records.ts";
import type { Cell, ListRecordsResult } from "./types.ts";

const answer = (values: Partial<ListRecordsResult>): ListRecordsResult => ({ message: null, result: "{}", hasMore: false, isFiltered: true, ...values });

// Bug: someone who sees 2 of 100 records thinks the total is wrong.
test("the records a user can't view are counted", () =>
  assert.deepEqual(describeRecords(answer({ visibleCount: 2, hiddenCount: 1998 }), 2), {
    notice: { title: "Showing 2 of 2,000 records", body: "You don't have permission to view the other 1,998. The total on the dashboard counts all of them." },
    status: null,
  }));

// Bug: records past the end of the list look like records the user can't view.
test("a list that is cut off tells the two reasons apart", () => {
  const { notice, status } = describeRecords(answer({ hasMore: true, visibleCount: 800, hiddenCount: 200 }), 500);
  assert.equal(notice!.title, "Showing the first 500 of the 800 records you can view");
  assert.ok(notice!.body.startsWith("You don't have permission to view another 200."));
  assert.ok(status!.startsWith("Choose a shorter range"));
});

// Bugs: with every record hidden, the panel says there is no data although the dashboard shows a total, or speaks of "the other 98" with none shown.
test("a list with every record hidden says so", () => {
  const { notice, status } = describeRecords(answer({ result: null, message: "No data in this range.", visibleCount: 0, hiddenCount: 98 }), 0);
  assert.deepEqual(notice, { title: "You can't view these records", body: "You don't have permission to view any of the 98 records. The total on the dashboard counts all of them." });
  assert.equal(status, null);
});

// Bugs: a source that can't count hides that records may be missing, or everyone gets the notice.
test("without counts the notice stays general, and an unfiltered list has none", () => {
  assert.equal(describeRecords(answer({}), 3).notice!.title, "Filtered by your permissions");
  assert.deepEqual(describeRecords(answer({ isFiltered: false }), 3), { notice: null, status: "3 records in this selection." });
});

// Bugs: 10 sorts before 9, the newest record isn't first, or records without a value hide the largest ones.
test("records sort by value, with those without one last in both directions", () => {
  const sorted = (values: readonly Cell[], descending: boolean) => sortRecords(values.map((value) => [value]), 0, descending).map(([value]) => value);
  assert.deepEqual(sorted([9, null, 10, -1], false), [-1, 9, 10, null]);
  assert.deepEqual(sorted([9, null, 10, -1], true), [10, 9, -1, null]);
  assert.deepEqual(sorted(["Zoe", "", "ann", "Order 10", "Order 9"], false), ["ann", "Order 9", "Order 10", "Zoe", ""]);
  const [older, newer] = [{ time: "2026-12-09T19:29:00+00:00" }, { time: "2026-12-19T00:22:00+00:00" }];
  assert.deepEqual(sorted([older, newer], true), [newer, older]);
});

// Bugs: a record at the end of a page shows twice or never, or a full last page is followed by an empty one.
test("every record is on exactly one page", () => {
  assert.deepEqual([pageOf(57, 1), pageOf(57, 2), pageOf(57, 3)], [{ first: 1, last: 25, pages: 3 }, { first: 26, last: 50, pages: 3 }, { first: 51, last: 57, pages: 3 }]);
  assert.equal(pageOf(50, 1).pages, 2);
});
