import { FilterRuleSection } from "./FilterRuleSection.tsx";
import { text } from "./texts.ts";
import type { DashboardFilter, ViewFilters } from "./types.ts";

interface ViewFilterRulesProps {
  /** The filters the dashboard's tiles read, also those the dashboard hides. */
  readonly filters: readonly DashboardFilter[];
  readonly rules: ViewFilters;
  readonly onChange: (rules: ViewFilters) => void;
}

/** What a view does with each filter: leaves it open, opens with some values, or shows only them. */
export const ViewFilterRules = ({ filters, rules, onChange }: ViewFilterRulesProps) => (
  <div className="rp-rules">
    <h3>{text("views.filters")}</h3>
    {filters.map((filter) => {
      const { [filter.identifier]: rule, ...others } = rules;
      const mode = !rule ? "open" : rule.isLocked ? "locked" : "preset";
      const hidden = filter.isHidden ? text("views.filter.hidden") : undefined;
      // A hidden filter ignores what a view opens with, so that is only offered while it is still set.
      const options = [
        { value: "open", label: text("views.filter.open"), explanation: hidden },
        ...(!filter.isHidden || mode === "preset" ? [{ value: "preset", label: text("views.filter.preset"), explanation: hidden ?? text("views.filter.preset.explanation"), hasValues: true }] : []),
        { value: "locked", label: text("views.filter.locked"), explanation: hidden ?? text("views.filter.locked.explanation"), hasValues: true },
      ];
      return (
        <FilterRuleSection key={filter.identifier} filter={filter} options={options} chosen={mode} values={rule?.values ?? []}
          onChange={(chosen, values) => onChange(chosen === "open" ? others : { ...others, [filter.identifier]: { isLocked: chosen === "locked", values } })} />
      );
    })}
  </div>
);
