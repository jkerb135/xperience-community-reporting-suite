import assert from "node:assert/strict";
import { test } from "node:test";
import { funnelSteps, splitMap } from "./shapes.ts";

// Bug: a step after a step of 0 shows "Infinity%" or "NaN%", or the steps get sorted by value and a drop-off reads as a rise.
test("a funnel keeps its order and has no rate after a step of 0", () => {
  const steps = funnelSteps([{ label: "Visited", value: 200 }, { label: "Added", value: 0 }, { label: "Bought", value: 0 }]);
  assert.deepEqual(steps.map((step) => step.label), ["Visited", "Added", "Bought"]);
  assert.deepEqual(steps.map((step) => [step.ofFirst, step.fromPrevious]), [[1, null], [0, 0], [0, null]]);
  assert.deepEqual(funnelSteps([{ label: "A", value: 0 }, { label: "B", value: 0 }]).map((step) => step.ofFirst), [null, null]);
});

// Bug: a country the map doesn't have vanishes from the tile, so the map adds up to less than its total.
test("a row whose code the map lacks is listed under the map, not dropped", () => {
  const rows = [{ label: "USA", countryCode: "US" }, { label: "Kosovo", countryCode: "XK" }, { label: "No country", countryCode: null }];
  const split = splitMap(rows, new Set(["US", "DE"]));
  assert.deepEqual(split.placed.map((row) => row.label), ["USA"]);
  assert.deepEqual(split.unplaced.map((row) => row.label), ["Kosovo", "No country"]);
});
