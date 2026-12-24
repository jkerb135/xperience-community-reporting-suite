import type { FormComponentProps } from "@kentico/xperience-admin-base";
import { FilterRuleSection, type FilterRuleOption } from "./FilterRuleSection.tsx";
import { STYLES } from "./styles.ts";
import { text } from "./texts.ts";
import type { DashboardFilter } from "./types.ts";

/** What a tile does with one filter; one it follows has none. */
type TileFilterEntry = {
  readonly identifier: string;
  readonly isIgnored: boolean;
  /** The values it always uses. */
  readonly values: string[];
};

interface TileFiltersProps extends FormComponentProps<TileFilterEntry[]> {
  /** The filters the tile reads. The rule of each names the values the tile has. */
  readonly filters: readonly DashboardFilter[];
}

/** The tile properties' field that tells what the tile does with each dashboard filter. */
export const TileFiltersFormComponent = ({ filters, value, onChange }: TileFiltersProps) => {
  const entries = value ?? [];
  const options: readonly FilterRuleOption[] = [
    { value: "follow", label: text("tilefilters.follow") },
    { value: "ignore", label: text("tilefilters.ignore"), explanation: text("tilefilters.ignore.explanation") },
    { value: "fixed", label: text("tilefilters.fixed"), explanation: text("tilefilters.fixed.explanation"), hasValues: true },
  ];
  return (
    <div className="rp-access rp-rules">
      <style>{STYLES}</style>
      {filters.map((filter) => {
        // An identifier may be stored in another letter case than the filter is registered in.
        const isOf = (entry: TileFilterEntry) => entry.identifier.toLowerCase() === filter.identifier.toLowerCase();
        const entry = entries.find(isOf);
        return (
          <FilterRuleSection key={filter.identifier} filter={filter} options={options} values={entry?.values ?? []}
            chosen={!entry ? "follow" : entry.isIgnored ? "ignore" : "fixed"}
            onChange={(chosen, values) => onChange?.([
              ...entries.filter((other) => !isOf(other)),
              ...(chosen === "follow" ? [] : [{ identifier: filter.identifier, isIgnored: chosen === "ignore", values: chosen === "ignore" ? [] : [...values] }]),
            ])} />
        );
      })}
    </div>
  );
};
