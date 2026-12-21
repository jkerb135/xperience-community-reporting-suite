import { useState } from "react";
import { DateTimeRangeInput, Icon, MenuItem, NameToggleButtons, Select } from "@kentico/xperience-admin-components";
import { lengthOf, presetState, previousPeriod, rangeText, stepRange, toDate, toDay, type ViewState } from "./range.ts";
import type { DashboardFilter } from "./types.ts";

interface FilterBarProps {
  readonly state: ViewState;
  readonly today: string;
  readonly maxRangeDays: number;
  readonly filters: readonly DashboardFilter[];
  /** A new range; every tile reloads. */
  readonly onRange: (state: ViewState) => void;
  /** A filter's new value, or null for "All"; the tiles that read it reload. */
  readonly onFilter: (identifier: string, value: string | null) => void;
}

const PRESETS = [7, 30, 90] as const;
const ALL = "";

/** The dashboard's filter bar: range presets and Custom, stepping, the comparison period and one drop-down per dashboard filter. */
export const FilterBar = ({ state, today, maxRangeDays, filters, onRange, onFilter }: FilterBarProps) => {
  const [custom, setCustom] = useState(state.preset === "custom");
  const days = lengthOf(state.from, state.to);
  const previous = previousPeriod(state);
  const back = stepRange(state, -1, today);
  const next = stepRange(state, 1, today);
  const span = `${days} ${days === 1 ? "day" : "days"}`;

  return (
    <div className="rp-fbar" role="group" aria-label="Dashboard filters">
      <NameToggleButtons
        items={[...PRESETS.map((preset) => ({ id: String(preset), label: `${preset} days` })), { id: "custom", label: "Custom" }]}
        selectedItemId={custom ? "custom" : String(state.preset)}
        onChange={(id) => {
          setCustom(id === "custom");
          if (id !== "custom") {
            onRange(presetState(Number(id), today, state.filters));
          }
        }}
      />
      {custom && (
        <div className="rp-custom">
          <DateTimeRangeInput
            value={{ from: toDate(state.from), to: toDate(state.to) }}
            maxDate={toDate(today)}
            showTime={false}
            timeZone="UTC"
            onChange={(value) => {
              // A range longer than the maximum is refused by the server, so it isn't applied.
              if (value && toDay(value.from) <= toDay(value.to) && lengthOf(toDay(value.from), toDay(value.to)) <= maxRangeDays) {
                onRange({ ...state, preset: "custom", from: toDay(value.from), to: toDay(value.to) });
              }
            }}
          />
        </div>
      )}
      <div className="rp-range">
        <button className="rp-ib" type="button" aria-label={`Previous ${span}`} disabled={!back} onClick={() => back && onRange(back)} style={{ width: 32, height: 32 }}>
          <Icon name="xp-chevron-left" />
        </button>
        <span aria-live="polite">{rangeText(state.from, state.to)}</span>
        <button className="rp-ib" type="button" aria-label={`Next ${span}`} disabled={!next} title={next ? undefined : "The range can't go past today"}
          onClick={() => next && onRange(next)} style={{ width: 32, height: 32 }}>
          <Icon name="xp-chevron-right" />
        </button>
      </div>
      <span className="rp-cmp">compared with previous period ({rangeText(previous.from, previous.to)})</span>
      {filters.length > 0 && <span className="rp-fsep" aria-hidden="true" />}
      {filters.map((filter) => (
        <div key={filter.identifier} className="rp-filter">
          <Select label={filter.displayName} value={state.filters[filter.identifier] ?? ALL} onChange={(value) => onFilter(filter.identifier, value ? value : null)}>
            <MenuItem primaryLabel="All" value={ALL} selected={!state.filters[filter.identifier]} />
            {filter.options.map((option) => (
              <MenuItem key={option.value} primaryLabel={option.label} value={option.value} selected={state.filters[filter.identifier] === option.value} />
            ))}
          </Select>
        </div>
      ))}
    </div>
  );
};
