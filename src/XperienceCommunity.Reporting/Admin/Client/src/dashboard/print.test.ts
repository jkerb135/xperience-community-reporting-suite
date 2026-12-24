import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import type { Place } from "./layout.ts";
import { notLoaded, PRINT_WAIT_MS, printHeader, printOrder, printReady } from "./print.ts";
import { rangeText } from "./range.ts";
import type { TileLoad } from "./Tile.tsx";
import type { DashboardTile } from "./types.ts";

const place = (id: number, x: number, y: number, w: number): Place => ({ id, x, y, w, h: 3, minW: 1, minH: 1 });
const tile = (id: number, isHidden = false) => ({ id, isHidden }) as DashboardTile;
const done = (state = "Ok"): TileLoad => ({ status: "done", answer: { state, message: null, componentIdentifier: null, result: null } as never, result: null });

// Bug: tiles print in the order they were added, or a half-width tile fills the page.
test("tiles print in reading order with their share of the 12 columns", () =>
  assert.deepEqual(printOrder([place(1, 6, 3, 6), place(2, 0, 0, 12), place(3, 0, 3, 6)]).map((item) => `${item.id}:${item.percent}`), ["2:100", "3:50", "1:50"]));

// Bug: paper doesn't say which view, period or country it shows, or shows a filter's value instead of its label.
test("the header names the view, the range, the compared period, the filters set and the tiles that couldn't load", () => {
  const state = { preset: 30, from: "2026-11-21", to: "2026-12-20", filters: { country: ["US", "FR"] } } as const;
  const filters = [
    { identifier: "country", displayName: "Country", options: [{ value: "US", label: "United States" }, { value: "FR", label: "France" }], rule: null, isHidden: false, byItemOnly: false, hasDashboardValues: false },
    { identifier: "channel", displayName: "Channel", options: [{ value: "1", label: "Dancing Goat" }], rule: null, isHidden: false, byItemOnly: false, hasDashboardValues: false },
  ];
  const lines = printHeader(state, filters, "Sales", new Date("2026-12-21T10:00:00Z"), 2);
  assert.deepEqual(lines.slice(0, 4), [
    "View: Sales",
    `${rangeText("2026-11-21", "2026-12-20")}, compared with ${rangeText("2026-10-22", "2026-11-20")}`,
    "Country: United States, France",
    "2 tiles couldn't load",
  ]);
  assert.match(lines[4]!, /^Printed /);
  assert.equal(printHeader(state, [], null, new Date(), 0).length, 2);
});

// Bug: the page prints spinners; or a dashboard with one slow tile never prints.
test("printing waits for every tile shown until the time limit", () => {
  const tiles = [tile(1), tile(2), tile(3, true)];
  assert.equal(printReady(tiles, { 1: done() }, 0), false);
  assert.equal(printReady(tiles, { 1: done(), 2: { status: "loading" } }, 0), false);
  assert.equal(printReady(tiles, { 1: done(), 2: { status: "failed" } }, 0), true);
  assert.equal(printReady(tiles, { 1: done(), 2: { status: "loading" } }, PRINT_WAIT_MS), true);
  assert.equal(notLoaded(tiles, { 1: done("Error"), 2: { status: "loading" } }), 2);
  assert.equal(notLoaded(tiles, { 1: done(), 2: done("NotFound") }), 0);
});
