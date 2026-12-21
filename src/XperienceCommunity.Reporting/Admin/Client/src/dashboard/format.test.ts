import { test } from "node:test";
import assert from "node:assert/strict";
import { change, formatValue } from "./format.ts";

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
