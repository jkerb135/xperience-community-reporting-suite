import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { axisText, change, dayText, formatValue } from "./format.ts";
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
