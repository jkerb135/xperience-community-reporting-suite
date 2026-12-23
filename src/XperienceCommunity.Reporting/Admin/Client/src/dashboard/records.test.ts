import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { describeRecords } from "./records.ts";
import type { ListRecordsResult } from "./types.ts";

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
