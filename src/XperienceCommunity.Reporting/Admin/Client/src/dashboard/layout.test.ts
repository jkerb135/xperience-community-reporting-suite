import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { closeRows, fitAround, keyAction, movedText, place, pushDown, readingOrder, resizedText, step, type Place } from "./layout.ts";

const tile = (id: number, x: number, y: number, w: number, h: number, minW = 1, minH = 1): Place => ({ id, x, y, w, h, minW, minH });
const at = (layout: readonly Place[] | null) => layout?.map((t) => `${t.id}:${t.x},${t.y} ${t.w}x${t.h}`).join(" ");

// Bug: arrow keys and Shift+arrow keys do the wrong thing, or Escape doesn't cancel.
for (const [key, shift, expected] of [
  ["ArrowRight", false, { kind: "move", dx: 1, dy: 0 }],
  ["ArrowUp", false, { kind: "move", dx: 0, dy: -1 }],
  ["ArrowDown", true, { kind: "resize", dx: 0, dy: 1 }],
  ["ArrowLeft", true, { kind: "resize", dx: -1, dy: 0 }],
  ["Escape", false, { kind: "cancel" }],
  ["Enter", false, null],
] as const) {
  test(`keyAction ${shift ? "Shift+" : ""}${key}`, () => assert.deepEqual(keyAction(key, shift), expected));
}

// Bug: a keyboard move leaves the grid or overlaps the tile it lands on.
for (const [name, layout, id, action, expected] of [
  ["a move right lands on a tile and pushes it down", [tile(1, 0, 0, 4, 2), tile(2, 4, 0, 4, 3)], 1, { kind: "move", dx: 1, dy: 0 }, "1:1,0 4x2 2:4,2 4x3"],
  ["a push cascades to the tile below", [tile(1, 0, 2, 4, 2), tile(2, 0, 0, 4, 2), tile(3, 0, 4, 4, 1)], 1, { kind: "move", dx: 0, dy: -1 }, "1:0,1 4x2 2:0,3 4x2 3:0,5 4x1"],
  ["the right edge stops a move", [tile(1, 8, 0, 4, 2)], 1, { kind: "move", dx: 1, dy: 0 }, undefined],
  ["the top edge stops a move", [tile(1, 0, 0, 4, 2)], 1, { kind: "move", dx: 0, dy: -1 }, undefined],
  ["a resize can't pass the right edge", [tile(1, 9, 0, 3, 2)], 1, { kind: "resize", dx: 1, dy: 0 }, undefined],
  ["a resize can't go under the minimum size", [tile(1, 0, 0, 3, 2, 3, 2)], 1, { kind: "resize", dx: -1, dy: 0 }, undefined],
  ["a resize can't pass 24 rows", [tile(1, 0, 0, 3, 24)], 1, { kind: "resize", dx: 0, dy: 1 }, undefined],
  ["a wider tile pushes its neighbor down, not aside", [tile(1, 0, 0, 4, 2), tile(2, 4, 0, 4, 2)], 1, { kind: "resize", dx: 1, dy: 0 }, "1:0,0 5x2 2:4,2 4x2"],
  ["a smaller tile leaves the others where they are", [tile(1, 0, 0, 4, 4), tile(2, 0, 4, 4, 2)], 1, { kind: "resize", dx: 0, dy: -1 }, "1:0,0 4x3 2:0,4 4x2"],
] as const) {
  test(`step: ${name}`, () => assert.equal(at(step(layout, id, action)), expected));
}

// Bug: outside edit mode an editor sees other gaps than a viewer, because this rule and the server's differ. Same cases as the server's test.
for (const [shown, hidden, expected] of [
  [[tile(1, 0, 0, 4, 2), tile(2, 0, 4, 4, 2)], [tile(3, 4, 0, 4, 2)], "1:0,0 4x2 2:0,4 4x2"],
  [[tile(1, 0, 3, 4, 2)], [tile(3, 0, 0, 12, 2)], "1:0,1 4x2"],
  [[tile(1, 0, 0, 4, 2), tile(2, 0, 5, 4, 2)], [tile(3, 4, 0, 4, 5)], "1:0,0 4x2 2:0,2 4x2"],
  [[tile(1, 0, 6, 4, 2), tile(2, 6, 7, 4, 2)], [tile(3, 0, 0, 4, 2), tile(4, 6, 1, 4, 3)], "1:0,2 4x2 2:6,3 4x2"],
] as const) {
  test(`closeRows ${expected}`, () => assert.equal(at(closeRows(shown, hidden)), expected));
}

// Bug: a mouse drop onto several tiles leaves overlaps, or moves tiles up (compaction).
test("pushDown keeps the dropped tile and moves only what it covers, downward", () => {
  const dropped = [tile(1, 2, 0, 6, 3), tile(2, 0, 0, 4, 2), tile(3, 6, 1, 6, 2), tile(4, 0, 10, 2, 2)];
  assert.equal(at(pushDown(dropped, 1)), "1:2,0 6x3 2:0,3 4x2 3:6,3 6x2 4:0,10 2x2");
});

// Bug: a drop outside the grid is saved, and the server refuses the whole layout.
test("place keeps a dropped tile inside the 12 columns", () => assert.equal(at(place([tile(1, 0, 0, 4, 2)], 1, { x: 11, y: -2, w: 4, h: 2 })), "1:8,0 4x2"));

// Bug: a tile added from free space lands on another tile, outside the grid, away from the space, or under its minimum size.
for (const [name, layout, cell, size, expected] of [
  ["open space starts at the cell", [], { x: 2, y: 1 }, { w: 4, h: 3, minW: 2, minH: 2 }, { x: 2, y: 1, w: 4, h: 3 }],
  ["the right edge shifts it left", [], { x: 11, y: 0 }, { w: 4, h: 3, minW: 2, minH: 2 }, { x: 8, y: 0, w: 4, h: 3 }],
  ["a gap between tiles shrinks it", [tile(1, 0, 0, 4, 4), tile(2, 7, 0, 5, 4), tile(3, 0, 4, 12, 2)], { x: 5, y: 3 }, { w: 6, h: 5, minW: 2, minH: 2 }, { x: 4, y: 0, w: 3, h: 4 }],
  ["a gap under the minimum has no room", [tile(1, 0, 0, 4, 4), tile(2, 7, 0, 5, 4)], { x: 5, y: 1 }, { w: 6, h: 3, minW: 4, minH: 2 }, null],
  ["a taken cell has no room", [tile(1, 0, 0, 4, 4)], { x: 1, y: 1 }, { w: 4, h: 3, minW: 1, minH: 1 }, null],
] as const) {
  test(`fitAround: ${name}`, () => assert.deepEqual(fitAround(layout, cell, size), expected));
}

test("the live region names the tile and counts columns and rows from 1", () => {
  assert.equal(movedText("Form submissions", tile(1, 4, 2, 3, 2)), "Moved Form submissions to column 5, row 3");
  assert.equal(resizedText("New contacts by country", tile(1, 8, 2, 4, 6)), "Resized New contacts by country to 4 columns, 6 rows");
  assert.equal(resizedText("Leads", tile(1, 0, 0, 1, 1)), "Resized Leads to 1 column, 1 row");
});

test("readingOrder sorts by row, then column", () =>
  assert.deepEqual(readingOrder([tile(1, 6, 2, 1, 1), tile(2, 0, 2, 1, 1), tile(3, 9, 0, 1, 1)]).map((t) => t.id), [3, 2, 1]));
