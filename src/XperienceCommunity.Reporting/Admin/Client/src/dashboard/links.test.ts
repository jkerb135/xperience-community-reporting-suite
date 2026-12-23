import assert from "node:assert/strict";
import { test } from "node:test";
import "./testTexts.ts";
import { canSelect, selectHint } from "./links.ts";

// Bug: an item says it filters when it shows records, or is a button that does nothing.
test("an item says what selecting it does", () => {
  const filterValue = "DE";
  const recordsKey = "{}";
  assert.equal(selectHint({ label: "Germany", filterValue }, "Country"), "Select to filter by Country");
  assert.equal(selectHint({ label: "Germany", recordsKey }, null), "Select to show records");
  assert.equal(selectHint({ label: "Germany", filterValue, recordsKey }, "Country"), "Select to filter by Country or show records");
  assert.equal(canSelect({ label: "Other", filterValue: null, recordsKey: null }), false);
});
