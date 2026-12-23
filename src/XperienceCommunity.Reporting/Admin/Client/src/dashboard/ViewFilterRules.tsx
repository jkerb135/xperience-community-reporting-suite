import { MenuItem, Select, Spacing, Stack } from "@kentico/xperience-admin-components";
import { FilterChoices } from "./FiltersPanel.tsx";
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
  <Stack spacing={Spacing.XL}>
    {filters.map((filter) => {
      const { [filter.identifier]: rule, ...others } = rules;
      const mode = !rule ? "open" : rule.isLocked ? "locked" : "preset";
      // A hidden filter ignores what a view opens with, so that is only offered while it is still set.
      const modes = [
        { value: "open", label: text("views.filter.open") },
        ...(!filter.isHidden || mode === "preset" ? [{ value: "preset", label: text("views.filter.preset") }] : []),
        { value: "locked", label: text("views.filter.locked") },
      ];
      return (
        <div key={filter.identifier}>
          <Stack spacing={Spacing.M}>
            <Select
              label={text("views.filter.label", { name: filter.displayName })}
              value={mode}
              explanationText={filter.isHidden ? text("views.filter.hidden")
                : mode === "locked" ? text("views.filter.locked.explanation")
                : mode === "preset" ? text("views.filter.preset.explanation") : undefined}
              onChange={(value) => value && onChange(value === "open" ? others : { ...others, [filter.identifier]: { isLocked: value === "locked", values: rule?.values ?? [] } })}
            >
              {modes.map((item) => <MenuItem key={item.value} primaryLabel={item.label} value={item.value} selected={item.value === mode} />)}
            </Select>
            {rule && (
              <FilterChoices filter={filter} values={{ [filter.identifier]: rule.values }} none={text("views.filter.none")}
                onChange={(values) => onChange({ ...others, [filter.identifier]: { ...rule, values: values[filter.identifier] ?? [] } })} />
            )}
          </Stack>
        </div>
      );
    })}
  </Stack>
);
