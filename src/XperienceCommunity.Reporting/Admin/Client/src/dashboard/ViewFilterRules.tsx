import { MenuItem, Select, Spacing, Stack } from "@kentico/xperience-admin-components";
import { FilterChoices } from "./FiltersPanel.tsx";
import type { DashboardFilter, ViewFilters } from "./types.ts";

interface ViewFilterRulesProps {
  /** The filters the dashboard's tiles read, also those the dashboard hides. */
  readonly filters: readonly DashboardFilter[];
  readonly rules: ViewFilters;
  readonly onChange: (rules: ViewFilters) => void;
}

/** What a view does with each filter: leaves it open, opens with some values, or shows only them. */
export const ViewFilterRules = ({ filters, rules, onChange }: ViewFilterRulesProps) => (
  <Stack spacing={Spacing.XL}>
    {filters.map((filter) => {
      const { [filter.identifier]: rule, ...others } = rules;
      const mode = !rule ? "open" : rule.isLocked ? "locked" : "preset";
      // A hidden filter ignores what a view opens with, so that is only offered while it is still set.
      const modes = [
        { value: "open", label: "Open" },
        ...(!filter.isHidden || mode === "preset" ? [{ value: "preset", label: "Opens with chosen values" }] : []),
        { value: "locked", label: "Locked to chosen values" },
      ];
      return (
        <div key={filter.identifier}>
          <Stack spacing={Spacing.M}>
            <Select
              label={`Filter: ${filter.displayName}`}
              value={mode}
              explanationText={filter.isHidden ? "This dashboard hides the filter. Only a lock has an effect."
                : mode === "locked" ? "People can't choose other values in this view."
                : mode === "preset" ? "People can choose other values." : undefined}
              onChange={(value) => value && onChange(value === "open" ? others : { ...others, [filter.identifier]: { isLocked: value === "locked", values: rule?.values ?? [] } })}
            >
              {modes.map((item) => <MenuItem key={item.value} primaryLabel={item.label} value={item.value} selected={item.value === mode} />)}
            </Select>
            {rule && (
              <FilterChoices filter={filter} values={{ [filter.identifier]: rule.values }} none="Choose at least one value"
                onChange={(values) => onChange({ ...others, [filter.identifier]: { ...rule, values: values[filter.identifier] ?? [] } })} />
            )}
          </Stack>
        </div>
      );
    })}
  </Stack>
);
