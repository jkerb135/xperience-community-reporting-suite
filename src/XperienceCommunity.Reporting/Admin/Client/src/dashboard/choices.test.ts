import { test } from "node:test";
import assert from "node:assert/strict";
import "./testTexts.ts";
import { appliedFilters, chosenAfter, describeRule, optionsOf } from "./choices.ts";
import type { DashboardFilter } from "./types.ts";

const option = (value: string) => ({ value, label: `Option ${value}` });
const options = ["1", "2", "3"].map(option);
const filter = (ruleValues?: readonly string[]): DashboardFilter =>
  ({ identifier: "country", displayName: "Country", options, isHidden: false, byItemOnly: false, hasDashboardValues: false, rule: ruleValues ? { isLocked: false, values: ruleValues.map(option), isOfDashboard: false } : null });

// Bug: choosing the same values in another order counts as a change and loads every tile again.
test("the chosen values follow the order of the options, however they were chosen", () => assert.deepEqual(chosenAfter(options, ["3"], ["3", "1"]), ["1", "3"]));

// Bug: changing a view's users silently takes access from someone the list doesn't show.
test("a chosen value without an option survives a change", () => {
  assert.deepEqual(chosenAfter(options, ["9", "1"], ["1", "2"]), ["9", "1", "2"]);
  assert.deepEqual(chosenAfter(options, ["9", "1"], []), ["9"]);
});

// Bug: a stored value that is gone still filters the tiles, but nothing on the panel shows it or takes it out.
test("a chosen value that is no longer offered gets an option that says so", () =>
  assert.deepEqual(optionsOf(filter(), ["2", "9"]), [...options, { value: "9", label: "9 (no longer available)" }]));

// Bug: a value of the view's rule is listed twice, or named as gone.
test("the values a view opens with are listed once, with their label", () => assert.deepEqual(optionsOf(filter(["2", "7"]), ["2", "7"]), [...options, option("7")]));

// Bugs: the bar shows a filter on "All", shows values instead of their labels, or offers to take out what the view locks.
test("the applied filters are those with a value, by label, and tell which are locked", () => {
  const locked: DashboardFilter = { ...filter(["2"]), identifier: "channel", displayName: "Channel", rule: { isLocked: true, values: [option("2")], isOfDashboard: false } };
  assert.deepEqual(appliedFilters([filter(), { ...filter(), identifier: "form" }, locked], { country: ["1", "3"], channel: ["2"], gone: ["4"] }), [
    { identifier: "country", name: "Country", labels: ["Option 1", "Option 3"], isLocked: false },
    { identifier: "channel", name: "Channel", labels: ["Option 2"], isLocked: true },
  ]);
});

// Bug: the heading of a closed section leaves out a value that is no longer offered, so nobody sees what empties the tile.
test("the heading of a filter's section names every value that is set", () => {
  assert.equal(describeRule(filter(), "Always", ["2", "9"]), "Always: Option 2, 9 (no longer available)");
  assert.equal(describeRule(filter(), "Follow the dashboard", []), "Follow the dashboard");
});
