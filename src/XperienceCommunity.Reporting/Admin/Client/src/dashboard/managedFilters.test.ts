import { deepStrictEqual, match } from "node:assert/strict";
import { test } from "node:test";
import "./testTexts.ts";
import { addableFilters, missingFilters, usageText } from "./managedFilters.ts";
import type { ManagedFilterList } from "./types.ts";

const LIST: ManagedFilterList = {
  filters: [
    { identifier: "country", displayName: "Country", usedBy: [{ id: 1, title: "Revenue" }, { id: -1, title: "Orders" }] },
    { identifier: "status", displayName: "Status", usedBy: [{ id: -1, title: "Orders" }] },
    { identifier: "team", displayName: "Team", usedBy: [] },
  ],
  chosen: ["country"], byAnyItem: true, tileCount: 5, values: {},
};

// Bug: an editor isn't told that a filter does nothing yet, or which tiles it changes.
test("a filter names the tiles that use it, or says that none does", () => {
  match(usageText(LIST.filters[0], 5), /2 of 5.*Revenue, Orders/);
  match(usageText(LIST.filters[2], 5), /No tile/);
});

// Bug: a filter can be added twice, or one no tile uses looks like the others.
test("only filters that aren't chosen can be added", () => {
  const options = addableFilters(LIST, ["country"]);
  deepStrictEqual(options.map((option) => option.value), ["status", "team"]);
  match(options[1].label, /no tile/);
});

// Bug: a tile offers a filter that it doesn't read or that the dashboard already has.
test("a tile offers the filters it reads that the dashboard doesn't have", () => {
  deepStrictEqual(missingFilters(LIST, -1).map((filter) => filter.identifier), ["status"]);
  deepStrictEqual(missingFilters(LIST, 1), []);
});
