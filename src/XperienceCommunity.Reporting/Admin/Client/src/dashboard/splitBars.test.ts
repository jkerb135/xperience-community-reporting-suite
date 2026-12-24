import assert from "node:assert/strict";
import { test } from "node:test";
import { centerBars, CLUSTER_SHARE, visibleParts } from "./splitBars.ts";

/** Where a bar ends up, as a share of its place: the middle of the slot amCharts gives it, plus its shift. */
const middles = (parts: readonly (readonly (number | null)[])[], place: number) => {
  const { shifts } = centerBars(parts);
  return parts.flatMap((values, part) => values[place] === null ? [] : [0.5 + ((part + 0.5) / parts.length - 0.5) * CLUSTER_SHARE + shifts[part][place]]);
};
const near = (actual: readonly number[], expected: readonly number[]) => {
  assert.equal(actual.length, expected.length);
  actual.forEach((value, index) => assert.ok(Math.abs(value - expected[index]) < 1e-9, `${actual} is not ${expected}`));
};

// Bug: a form sent from one page only is drawn left or right of its name, beside empty slots for the other pages.
test("side-by-side bars are centered on their place, whatever parts are missing", () => {
  const parts = [[500, null, null], [null, 142, null], [null, null, 30], [null, null, 1]];
  near(middles(parts, 0), [0.5]);
  near(middles(parts, 1), [0.5]);
  near(middles(parts, 2), [0.3, 0.7]);
});

// Bug: centering changes the order of the parts, or moves bars of a place that has them all.
test("bars keep the order of the legend, and a full place stays as it is", () => {
  const parts = [[1, 1], [1, null], [1, 1]];
  assert.deepEqual(centerBars(parts).shifts.map(([first]) => Math.abs(first) < 1e-9), [true, true, true]);
  const [first, second] = middles(parts, 1);
  assert.ok(first < second);
});

// Bug: 1 submission beside 500 has a legend entry but nothing to see in the chart.
test("a value above 0 is drawn large enough to see, but 0 and a missing value aren't drawn", () => {
  assert.deepEqual(visibleParts([500, 1, 0, null, -1], 8, false), [500, 8, 0, null, -8]);
});

// Bug: making small layers visible makes the column taller than its total, or runs a 100% column past the top.
test("a stack keeps its length when small layers are made visible", () => {
  assert.deepEqual(visibleParts([30, 1, null, 2], 5, true), [23, 5, null, 5]);
  assert.deepEqual(visibleParts([30, 1, -40, -1], 5, true), [26, 5, -36, -5]);
});

// Bug: a short column turns its largest layer into nothing or a negative length to make room for the others.
test("a stack too short to make every layer visible stays exact", () => {
  assert.deepEqual(visibleParts([3, 1], 5, true), [3, 1]);
});
