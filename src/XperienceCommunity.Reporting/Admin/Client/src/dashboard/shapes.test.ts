import assert from "node:assert/strict";
import { test } from "node:test";
import { funnelSteps, leavesOut, splitMap } from "./shapes.ts";

// Bug: a step after a step of 0 shows "Infinity%" or "NaN%", or the steps get sorted by value and a drop-off reads as a rise.
test("a funnel keeps its order and has no rate after a step of 0", () => {
  const steps = funnelSteps([{ label: "Visited", value: 200 }, { label: "Added", value: 0 }, { label: "Bought", value: 0 }]);
  assert.deepEqual(steps.map((step) => step.label), ["Visited", "Added", "Bought"]);
  assert.deepEqual(steps.map((step) => [step.ofFirst, step.fromPrevious]), [[1, null], [0, 0], [0, null]]);
  assert.deepEqual(funnelSteps([{ label: "A", value: 0 }, { label: "B", value: 0 }]).map((step) => step.ofFirst), [null, null]);
});

// Bug: a complete donut says it left groups out because 0.1 + 0.2 isn't exactly 0.3, or one that did leave groups out doesn't say so.
test("a donut leaves something out only when its slices really add up to less than the total", () => {
  assert.equal(leavesOut([0.1, 0.2], 0.3), false);
  assert.equal(leavesOut([70, 60], 280), true);
  assert.equal(leavesOut([70, 60], null), false);
});

// Bug: a country the map doesn't have vanishes from the tile, so the map adds up to less than its total.
test("a row whose code the map lacks is listed under the map, not dropped", () => {
  const rows = [{ label: "USA", countryCode: "US" }, { label: "Kosovo", countryCode: "XK" }, { label: "No country", countryCode: null }];
  const split = splitMap(rows, new Set(["US", "DE"]));
  assert.deepEqual(split.placed.map((row) => row.label), ["USA"]);
  assert.deepEqual(split.unplaced.map((row) => row.label), ["Kosovo", "No country"]);
});
