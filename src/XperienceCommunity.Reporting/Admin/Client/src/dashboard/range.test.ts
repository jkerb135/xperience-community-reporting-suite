import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { choicesFor, droppedOnOpen, filterTexts, ignoredFilters, periodOf, presetState, previousPeriod, readState, selectLinked, stepRange, valuesInUse } from "./range.ts";
import type { DashboardFilter } from "./types.ts";

const today = "2026-12-20";

// Bug: the presets end before today or span one day too many.
test("a 30-day preset ends today and starts 29 days earlier", () => assert.deepEqual(presetState(30, today), { preset: 30, from: "2026-11-21", to: today, filters: {} }));

// Bug: stepping shifts by a wrong length, or Next goes past today.
test("stepping moves by the range's length and never past today", () => {
  const range = presetState(30, today);
  assert.deepEqual(stepRange(range, -1, today), { ...range, from: "2026-10-22", to: "2026-11-20" });
  assert.equal(stepRange(range, 1, today), null);
  assert.deepEqual(stepRange(stepRange(range, -1, today)!, 1, today), range);
});

// Bug: clicking a bar clears the reader's other filters, or clicking it again doesn't go back to All.
test("selecting a chart item sets its filter, selecting it again sets it back to All, and other filters stay", () => {
  const chosen = selectLinked({ country: ["5", "6"] }, "channel", "2");
  assert.deepEqual(chosen, { country: ["5", "6"], channel: ["2"] });
  assert.deepEqual(selectLinked(chosen, "channel", "2"), { country: ["5", "6"] });
  assert.deepEqual(selectLinked(chosen, "country", "5"), { country: ["5"], channel: ["2"] });
});

/** A filter with three countries and what the view does with it. */
const country = (rule: DashboardFilter["rule"]): readonly DashboardFilter[] =>
  [{ identifier: "country", displayName: "Country", options: ["de", "fr", "us"].map((value) => ({ value, label: value.toUpperCase() })), rule, isHidden: false }];
const opensWith = (...values: string[]) => country({ isLocked: false, values: values.map((value) => ({ value, label: value.toUpperCase() })) });

// Bug: "All" silently returns to what the view opens with, or the view's own values are sent as if the reader had chosen them.
for (const [name, filters, wanted, expected] of [
  ["what the view opens with", opensWith("de", "fr"), { country: ["fr", "de"] }, { channel: ["1"] }],
  ["All over the view's values", opensWith("de"), {}, { channel: ["1"], country: [] }],
  ["All when this reader may see none of the view's values", opensWith(), {}, { channel: ["1"], country: [] }],
  ["All without a rule", country(null), {}, { channel: ["1"] }],
  ["another value", opensWith("de"), { country: ["us"] }, { channel: ["1"], country: ["us"] }],
] as const) {
  test(`choices to send: ${name}`, () => assert.deepEqual(choicesFor(wanted, filters, { channel: ["1"] }), expected));
}

// Bugs: a view doesn't open with its own values, or a value only the last view offered makes every tile an error.
for (const [name, filters, value, expected] of [
  ["a filter the view opens with values of its own", opensWith("de"), "us", ["country"]],
  ["a value the view doesn't offer", country(null), "gb", ["country"]],
  ["nothing the view offers", country(null), "us", []],
  ["nothing under a lock", country({ isLocked: true, values: [] }), "us", []],
] as const) {
  test(`opening a view drops ${name}`, () => assert.deepEqual(droppedOnOpen({ country: [value], channel: ["1"] }, filters), expected));
}

// Bugs: a locked filter shows the value chosen in another view, or changing another filter drops that choice.
test("a lock hides the reader's choice in this view and keeps it for the others", () => {
  const locked = country({ isLocked: true, values: [{ value: "gb", label: "United Kingdom" }] });
  const chosen = { country: ["us"] };
  assert.deepEqual(valuesInUse(chosen, locked), { country: ["gb"] });
  assert.deepEqual(filterTexts(valuesInUse(chosen, locked), locked), ["Country: United Kingdom"]);
  assert.deepEqual(choicesFor(valuesInUse(chosen, locked), locked, chosen), chosen);
});

test("the comparison period is the same length just before the range", () =>
  assert.deepEqual(previousPeriod(presetState(30, today)), { from: "2026-10-22", to: "2026-11-20" }));

// Bug: a stale saved state (a later day, a longer range, a removed filter option, damaged JSON) reaches the server.
for (const [name, saved, expected] of [
  ["a valid state", { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us", "cz"] } }, { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us", "cz"] } }],
  ["a filter value no longer offered", { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us", "xx"], gone: ["1"] } }, { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us"] } }],
  ["a filter set to All over the view's values", { preset: 7, from: "2026-12-14", to: today, filters: { c: [] } }, { preset: 7, from: "2026-12-14", to: today, filters: { c: [] } }],
  ["filters saved as one text each", { preset: 7, from: "2026-12-14", to: today, filters: { c: "us" } }, { preset: 7, from: "2026-12-14", to: today, filters: {} }],
  ["a range past today", { preset: 7, from: "2026-12-15", to: "2026-12-21", filters: {} }, null],
  ["a range over the maximum", { preset: "custom", from: "2025-01-01", to: today, filters: {} }, null],
  ["damaged JSON", "{", null],
] as const) {
  test(`readState: ${name}`, () =>
    assert.deepEqual(readState(typeof saved === "string" ? saved : JSON.stringify(saved), today, 366, { c: ["us", "cz"] }), expected));
}

// Bug: the records of a week's or month's point include days the chart doesn't show, or only the first day of its period.
test("a point stands for its period as far as it is in the range", () => {
  assert.deepEqual(periodOf("2026-11-10", "Day", "2026-11-05", "2026-12-10"), { from: "2026-11-10", to: "2026-11-10" });
  assert.deepEqual(periodOf("2026-11-02", "Week", "2026-11-05", "2026-12-10"), { from: "2026-11-05", to: "2026-11-08" });
  assert.deepEqual(periodOf("2026-12-01", "Month", "2026-11-05", "2026-12-10"), { from: "2026-12-01", to: "2026-12-10" });
});

// Bug: a tile looks as if it follows the filter someone set, or warns about filters nobody set.
test("a tile ignores the filters in use that it doesn't read", () => {
  const filters = [{ identifier: "Channel" }, { identifier: "Country" }, { identifier: "Form" }];
  assert.deepEqual(ignoredFilters({ filters: ["Channel"] }, filters, { Channel: ["1"], Country: ["DE"] }), [{ identifier: "Country" }]);
});
