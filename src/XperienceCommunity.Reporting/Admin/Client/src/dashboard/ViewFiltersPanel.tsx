import { Spacing, Stack } from "@kentico/xperience-admin-components";
import { DraftPanel } from "./DraftPanel.tsx";
import { FilterRuleSection } from "./FilterRuleSection.tsx";
import { MultiSelect } from "./MultiSelect.tsx";
import { text } from "./texts.ts";
import type { ViewFilterList, ViewFilters } from "./types.ts";
import { areComplete, ruleOptions, withRule } from "./viewFilters.ts";

interface ViewFiltersPanelProps {
  readonly isOpen: boolean;
  /** The view's name. */
  readonly name: string;
  /** Reads the filters the view can have rules for and those it has, with the user's changes; undefined when they can't be read. */
  readonly onLoad: () => Promise<ViewFilterList | undefined>;
  /** Stores the rules in the user's draft. Gives why they were refused, or null once the page shows them. */
  readonly onApply: (rules: ViewFilters) => Promise<string | null>;
  readonly onClose: () => void;
}

/**
 * The side panel of edit mode that says what a view does with each filter: leaves it open, opens with some values, shows only them, or doesn't have it. It lists
 * the dashboard's filters and those the view has a rule for; the others can be added for this view alone.
 */
export const ViewFiltersPanel = ({ isOpen, name, onLoad, onApply, onClose }: ViewFiltersPanelProps) => (
  <DraftPanel isOpen={isOpen} headline={text("viewfilters.headline", { name })} explanation={text("viewfilters.explanation")} loadFailed={text("managefilters.loadfailed")} onClose={onClose}
    onLoad={async () => {
      const list = await onLoad();
      // A section stays when its filter is set to open, or the focus would be lost, so what is listed is kept apart from the rules.
      return list && { filters: list.filters, rules: list.rules, listed: [...list.ofDashboard, ...Object.keys(list.rules)] };
    }}
    isComplete={({ rules }) => areComplete(rules)}
    onApply={({ rules }) => onApply(rules)}
  >
    {(value, change) => {
      const { filters, rules, listed } = value;
      const shown = filters.filter((filter) => listed.includes(filter.identifier));
      const others = filters.filter((filter) => !listed.includes(filter.identifier));
      return (
        <Stack spacing={Spacing.XL}>
          <div className="rp-rules">
            {shown.map((filter) => {
              const rule = rules[filter.identifier];
              const mode = rule?.mode ?? "Open";
              return (
                <FilterRuleSection key={filter.identifier} filter={filter} options={ruleOptions(filter, mode)} chosen={mode} values={rule?.values ?? []}
                  onChange={(chosen, values) => change({ ...value, rules: withRule(rules, filter.identifier, chosen, values) })} />
              );
            })}
            {shown.length === 0 && <p>{text("viewfilters.none")}</p>}
          </div>
          {others.length > 0 && (
            <div>
              <MultiSelect label={text("viewfilters.add")} options={others.map((filter) => ({ value: filter.identifier, label: filter.displayName }))} chosen={[]}
                none={text("managefilters.add.placeholder")}
                onChange={(added) => change({
                  ...value, listed: [...listed, ...added],
                  rules: added.reduce((all, identifier) => withRule(all, identifier, "Locked", []), rules),
                })} />
              <p>{text("viewfilters.add.explanation")}</p>
            </div>
          )}
        </Stack>
      );
    }}
  </DraftPanel>
);
