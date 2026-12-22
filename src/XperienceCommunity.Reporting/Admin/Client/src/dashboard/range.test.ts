import { test } from "node:test";
import assert from "node:assert/strict";
import { previousPeriod, presetState, readState, selectLinked, stepRange } from "./range.ts";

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

test("the comparison period is the same length just before the range", () =>
  assert.deepEqual(previousPeriod(presetState(30, today)), { from: "2026-10-22", to: "2026-11-20" }));

// Bug: a stale saved state (a later day, a longer range, a removed filter option, damaged JSON) reaches the server.
for (const [name, saved, expected] of [
  ["a valid state", { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us", "cz"] } }, { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us", "cz"] } }],
  ["a filter value no longer offered", { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us", "xx"], gone: ["1"] } }, { preset: 7, from: "2026-12-14", to: today, filters: { c: ["us"] } }],
  ["filters saved as one text each", { preset: 7, from: "2026-12-14", to: today, filters: { c: "us" } }, { preset: 7, from: "2026-12-14", to: today, filters: {} }],
  ["a range past today", { preset: 7, from: "2026-12-15", to: "2026-12-21", filters: {} }, null],
  ["a range over the maximum", { preset: "custom", from: "2025-01-01", to: today, filters: {} }, null],
  ["damaged JSON", "{", null],
] as const) {
  test(`readState: ${name}`, () =>
    assert.deepEqual(readState(typeof saved === "string" ? saved : JSON.stringify(saved), today, 366, { c: ["us", "cz"] }), expected));
}
