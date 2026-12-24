import { useState, type Ref } from "react";
import { Button, ButtonColor, Icon, NameToggleButtons } from "@kentico/xperience-admin-components";
import { CustomRange } from "./CustomRange.tsx";
import { lengthOf, presetState, previousPeriod, rangeText, stepRange, type ViewState } from "./range.ts";
import { text } from "./texts.ts";

interface FilterBarProps {
  readonly state: ViewState;
  readonly today: string;
  readonly maxRangeDays: number;
  /** A new range; every tile reloads. */
  readonly onRange: (state: ViewState) => void;
  /** Prints the dashboard; null hides the Print button. */
  readonly onPrint: (() => void) | null;
  /** The Print button, which gets the focus back after printing. */
  readonly printButton: Ref<HTMLDivElement>;
}

const PRESETS = [7, 30, 90] as const;

/** The dashboard's filter bar: range presets and Custom, stepping, the comparison period, and Print. The filters have the round button at the end of the page. */
export const FilterBar = ({ state, today, maxRangeDays, onRange, onPrint, printButton }: FilterBarProps) => {
  const [custom, setCustom] = useState(state.preset === "custom");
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
      {custom && <CustomRange state={state} today={today} maxRangeDays={maxRangeDays} onRange={onRange} />}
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
      {onPrint && (
        <div className="rp-ftoggle">
          <Button label={text("print.button")} icon="xp-printer" color={ButtonColor.Secondary} onClick={onPrint} ref={printButton} />
        </div>
      )}
    </div>
  );
};
