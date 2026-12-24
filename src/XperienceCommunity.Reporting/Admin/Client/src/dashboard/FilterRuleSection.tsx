import { useState } from "react";
import { RadioButton, RadioGroup, Spacing, Stack } from "@kentico/xperience-admin-components";
import { describeRule } from "./choices.ts";
import { FilterChoices } from "./FiltersPanel.tsx";
import { text } from "./texts.ts";
import type { DashboardFilter } from "./types.ts";

/** One thing that can be done with a filter. */
export interface FilterRuleOption {
  readonly value: string;
  readonly label: string;
  /** Said below the options while this one is chosen. */
  readonly explanation?: string;
  /** Whether it needs values of the filter. */
  readonly hasValues?: boolean;
}

interface FilterRuleSectionProps {
  readonly filter: DashboardFilter;
  /** What can be done with the filter; the first is what happens without a rule. */
  readonly options: readonly FilterRuleOption[];
  /** The value of the option chosen. */
  readonly chosen: string;
  /** The filter's values chosen. */
  readonly values: readonly string[];
  readonly onChange: (chosen: string, values: readonly string[]) => void;
}

/** What a tile or a view does with one filter, in a section that closes. Its heading says what is set, and it starts open when something is. */
export const FilterRuleSection = ({ filter, options, chosen, values, onChange }: FilterRuleSectionProps) => {
  const [startsOpen] = useState(chosen !== options[0]?.value);
  const option = options.find((item) => item.value === chosen);
  return (
    <details className="rp-rule" open={startsOpen}>
      <summary>
        <strong>{filter.displayName}</strong>
        <span>{describeRule(filter, option?.label ?? "", option?.hasValues ? values : [])}</span>
      </summary>
      <Stack spacing={Spacing.M}>
        <RadioGroup name={`rp-rule-${filter.identifier}`} label={text("filterrule.choice", { name: filter.displayName })} value={chosen} onChange={(value) => onChange(value, values)}>
          {options.map((item) => <RadioButton key={item.value} value={item.value}>{item.label}</RadioButton>)}
        </RadioGroup>
        {option?.explanation && <div><p>{option.explanation}</p></div>}
        {option?.hasValues && (
          <FilterChoices filter={filter} values={{ [filter.identifier]: values }} none={text("views.filter.none")}
            onChange={(next) => onChange(chosen, next[filter.identifier] ?? [])} />
        )}
      </Stack>
    </details>
  );
};
