import { useState, type Ref } from "react";
import { Button, ButtonColor, DateTimeRangeInput, Icon, NameToggleButtons } from "@kentico/xperience-admin-components";
import { FiltersPanel } from "./FiltersPanel.tsx";
import { lengthOf, presetState, previousPeriod, rangeText, stepRange, toDate, toDay, valuesInUse, type FilterValues, type ViewState } from "./range.ts";
import { text } from "./texts.ts";
import type { DashboardFilter } from "./types.ts";

interface FilterBarProps {
  readonly state: ViewState;
  readonly today: string;
  readonly maxRangeDays: number;
  readonly filters: readonly DashboardFilter[];
  /** A new range; every tile reloads. */
  readonly onRange: (state: ViewState) => void;
  /** The filters' new values in use by identifier ("All" is left out); the tiles that read a changed filter reload. */
  readonly onFilters: (values: FilterValues) => void;
  /** Prints the dashboard; null hides the Print button. */
  readonly onPrint: (() => void) | null;
  /** The Print button, which gets the focus back after printing. */
  readonly printButton: Ref<HTMLDivElement>;
}

const PRESETS = [7, 30, 90] as const;

/** The dashboard's filter bar: range presets and Custom, stepping, the comparison period, a Filter button that opens the filters side panel, and Print. */
export const FilterBar = ({ state, today, maxRangeDays, filters, onRange, onFilters, onPrint, printButton }: FilterBarProps) => {
  const [custom, setCustom] = useState(state.preset === "custom");
  const [draft, setDraft] = useState<FilterValues | undefined>(undefined);
  const inUse = valuesInUse(state.filters, filters);
  const chosen = Object.keys(inUse).length;
  const days = lengthOf(state.from, state.to);
  const previous = previousPeriod(state);
  const back = stepRange(state, -1, today);
  const next = stepRange(state, 1, today);

  return (
    <div className="rp-fbar" role="group" aria-label={text("range.bar")}>
      <NameToggleButtons
        items={[...PRESETS.map((preset) => ({ id: String(preset), label: text("range.days", { count: preset }) })), { id: "custom", label: text("range.custom") }]}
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
        <button className="rp-ib" type="button" aria-label={text("range.previous", { count: days })} disabled={!back} onClick={() => back && onRange(back)} style={{ width: 32, height: 32 }}>
          <Icon name="xp-chevron-left" />
        </button>
        <span aria-live="polite">{rangeText(state.from, state.to)}</span>
        <button className="rp-ib" type="button" aria-label={text("range.next", { count: days })} disabled={!next} title={next ? undefined : text("range.nofuture")}
          onClick={() => next && onRange(next)} style={{ width: 32, height: 32 }}>
          <Icon name="xp-chevron-right" />
        </button>
      </div>
      <span className="rp-cmp">{text("range.compared", { range: rangeText(previous.from, previous.to) })}</span>
      {(filters.length > 0 || onPrint) && (
        <div className="rp-ftoggle">
          {onPrint && <Button label={text("print.button")} icon="xp-printer" color={ButtonColor.Secondary} onClick={onPrint} ref={printButton} />}
          {/* The label counts the filters in use, so a closed panel still shows that the dashboard is filtered. */}
          {filters.length > 0 && <Button label={chosen > 0 ? text("filters.button.chosen", { number: chosen }) : text("filters.button")} icon="xp-funnel" color={ButtonColor.Secondary}
            aria-expanded={draft !== undefined} onClick={() => setDraft(inUse)} />}
        </div>
      )}
      <FiltersPanel
        filters={filters}
        draft={draft}
        onChange={setDraft}
        onClose={(apply) => {
          if (apply && draft) {
            onFilters(draft);
          }
          setDraft(undefined);
        }}
      />
    </div>
  );
};
