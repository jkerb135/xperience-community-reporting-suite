import { deepStrictEqual, match, strictEqual } from "node:assert/strict";
import { test } from "node:test";
import "./testTexts.ts";
import type { DashboardFilter, ViewFilterMode } from "./types.ts";
import { areComplete, ruleOptions, rulesInUse, withRule } from "./viewFilters.ts";

const COUNTRY: DashboardFilter = { identifier: "country", displayName: "Country", options: [{ value: "DE", label: "Germany" }], rule: null, isHidden: false, byItemOnly: false, hasDashboardValues: false };
const HIDDEN = { ...COUNTRY, isHidden: true };

// Bug: an editor is offered a choice that changes nothing, or loses the one that is set.
test("a filter the dashboard doesn't have offers a lock, and what is set", () => {
  const offered = (filter: DashboardFilter, mode: ViewFilterMode | "Open") => ruleOptions(filter, mode).map((option) => option.value);
  deepStrictEqual(offered(COUNTRY, "Open"), ["Open", "Preset", "Locked", "Excluded"]);
  deepStrictEqual(offered(HIDDEN, "Open"), ["Open", "Locked"]);
  deepStrictEqual(offered(HIDDEN, "Excluded"), ["Open", "Locked", "Excluded"]);
  match(ruleOptions(HIDDEN, "Open")[0]!.explanation!, /doesn't have the filter/);
});

// Bugs: Apply sends a lock without values, or never becomes available for a filter that needs none.
test("only a filter that needs values has to have some", () => {
  strictEqual(areComplete(withRule({}, "country", "Locked", [])), false);
  strictEqual(areComplete(withRule({}, "country", "Locked", ["DE"])), true);
  deepStrictEqual(withRule({}, "country", "Excluded", ["DE"]), { country: { mode: "Excluded", values: [] } });
  deepStrictEqual(withRule({ country: { mode: "Excluded", values: [] } }, "country", "Open", []), {});
});

// Bug: a new view from a locked view opens the lock, or gets back a filter the view shown leaves out.
test("a new view starts with what the page shows", () => {
  const locked = { ...COUNTRY, rule: { isLocked: true, values: COUNTRY.options, isOfDashboard: false } };
  deepStrictEqual(rulesInUse({ country: ["DE"] }, [COUNTRY], null), { country: { mode: "Preset", values: ["DE"] } });
  deepStrictEqual(rulesInUse({ country: ["DE"] }, [locked], { country: { mode: "Locked", values: ["DE"] }, state: { mode: "Excluded", values: [] } }),
    { state: { mode: "Excluded", values: [] }, country: { mode: "Locked", values: ["DE"] } });
});

// Bugs: a view can't open at All once the dashboard opens with values, or a view saved from a cleared filter opens filtered again.
test("a view can open at All when the dashboard opens with values", () => {
  const preset = { ...COUNTRY, hasDashboardValues: true, rule: { isLocked: false, values: COUNTRY.options, isOfDashboard: true } };
  deepStrictEqual(ruleOptions(preset, "Open").map((option) => option.value), ["Open", "All", "Preset", "Locked", "Excluded"]);
  match(ruleOptions(preset, "Open")[0]!.explanation!, /Germany/);
  strictEqual(areComplete(withRule({}, "country", "All", ["DE"])), true);
  deepStrictEqual(rulesInUse({}, [preset], null), { country: { mode: "All", values: [] } });
  deepStrictEqual(rulesInUse({ country: ["DE"] }, [preset], null), { country: { mode: "Preset", values: ["DE"] } });
});
