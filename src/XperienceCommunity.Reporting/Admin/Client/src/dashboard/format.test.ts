import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { axisLabelLocation, axisText, change, dayText, formatValue } from "./format.ts";
import { setCulture } from "./texts.ts";

// Bug: durations in seconds show as raw numbers or with a zero unit.
for (const [seconds, expected] of [[0, "0s"], [45, "45s"], [200, "3m 20s"], [3900, "1h 5m"], [3600, "1h"]] as const) {
  test(`a duration of ${seconds} s shows as ${expected}`, () => assert.equal(formatValue(seconds, { kind: "Duration" }), expected));
}

// Bug: a delta against a previous value of 0 shows Infinity, or a negative previous value flips the direction.
test("the change divides by the previous value's size and has none from 0", () => {
  assert.equal(change(1284, 1142)!.toFixed(3), "0.124");
  assert.equal(change(5, 0), null);
  assert.equal(change(-5, -10), 0.5);
});

// Bug: a German admin in an English browser shows English months and decimal points between German texts, or a chart's axis stays English.
test("dates and numbers follow the admin's culture, not the browser's", () => {
  setCulture("de-DE");
  try {
    assert.equal(formatValue(1234.5, { kind: "Number" }), "1.234,5");
    assert.equal(dayText("2026-10-21"), "21. Okt.");
    assert.equal(axisText(Date.UTC(2026, 9, 21), "Day"), "21. Okt.");
    assert.equal(axisText(Date.UTC(2026, 9, 1), "Month"), "Okt");
    assert.equal(axisText(Date.UTC(2026, 0, 1), "Month"), "Jan. 2026");
  } finally {
    setCulture("en-US");
  }
});

// Bug: a label stands beside another day's point, so the point of July 13 reads as July 1.
for (const [name, start, end, grain, expected] of [
  ["one day", Date.UTC(2026, 6, 13), Date.UTC(2026, 6, 14), "Day", 0.5],
  ["two days", Date.UTC(2026, 6, 13), Date.UTC(2026, 6, 15), "Day", 0.25],
  ["two weeks", Date.UTC(2026, 6, 13), Date.UTC(2026, 6, 27), "Week", 0.25],
  ["a quarter", Date.UTC(2026, 0, 1), Date.UTC(2026, 3, 1), "Month", 15.5 / 90],
  ["a leap February", Date.UTC(2028, 1, 1), Date.UTC(2028, 2, 1), "Month", 0.5],
] as const) {
  test(`a label over ${name} stands under the point of its first ${grain.toLowerCase()}`, () => assert.equal(axisLabelLocation(start, end, grain), expected));
}

// Bugs: a time shows in UTC or without its zone, a winter's time in summer gets the summer's offset, or a day moves to the one before it west of Greenwich.
for (const [zone, cell, expected] of [
  ["America/Chicago", { time: "2026-12-20T23:41:51Z" }, "12/20/2026 5:41 PM (GMT-06:00)"],
  ["America/Chicago", { time: "2026-07-20T23:41:51Z" }, "07/20/2026 6:41 PM (GMT-05:00)"],
  ["UTC", { time: "2026-12-20T23:41:51Z" }, "12/20/2026 11:41 PM (GMT+00:00)"],
  ["America/Chicago", { day: "2026-12-20" }, "12/20/2026"],
] as const) {
  test(`${JSON.stringify(cell)} in ${zone} shows as ${expected}`, () => {
    const before = process.env.TZ;
    process.env.TZ = zone;
    try {
      assert.equal(formatValue(cell, { kind: "Text" }).replaceAll("\u202f", " "), expected);
    } finally {
      if (before === undefined) {
        delete process.env.TZ;
      } else {
        process.env.TZ = before;
      }
    }
  });
}
