import { useEffect, useState } from "react";
import { DateTimeRangeInput } from "@kentico/xperience-admin-components";
import { rangeProblem, toLocalDate, toLocalDay, type ViewState } from "./range.ts";

/** How long the field waits after a change. Every typed digit is one, and a half-typed date isn't a range the user wants to see. */
const SETTLE_MS = 800;

interface CustomRangeProps {
  readonly state: ViewState;
  readonly today: string;
  readonly maxRangeDays: number;
  /** A new range that can be shown. */
  readonly onRange: (state: ViewState) => void;
}

/** The calendar field for a range of the user's own. It applies a range once the user stops changing it, and says why it doesn't apply one. */
export const CustomRange = ({ state, today, maxRangeDays, onRange }: CustomRangeProps) => {
  // What the field shows while it isn't applied; null when it shows the dashboard's range.
  const [picked, setPicked] = useState<{ readonly from: Date; readonly to: Date } | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  // The range was changed elsewhere, such as with the arrows.
  useEffect(() => {
    setPicked(null);
    setProblem(null);
  }, [state.from, state.to]);

  useEffect(() => {
    if (!picked) {
      return;
    }
    const timer = setTimeout(() => {
      const from = toLocalDay(picked.from);
      const to = toLocalDay(picked.to);
      const refused = rangeProblem(from, to, today, maxRangeDays);
      setProblem(refused);
      if (refused === null) {
        setPicked(null);
        if (from !== state.from || to !== state.to) {
          onRange({ ...state, preset: "custom", from, to });
        }
      }
    }, SETTLE_MS);
    return () => clearTimeout(timer);
    // Only a change of the field starts the wait again, not a new drawing of the page.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [picked]);

  return (
    <div className="rp-custom">
      <DateTimeRangeInput
        value={picked ?? { from: toLocalDate(state.from), to: toLocalDate(state.to) }}
        maxDate={toLocalDate(today)}
        showTime={false}
        onChange={(value) => value && setPicked(value)}
      />
      <div role="alert" className="rp-custom-problem">{problem}</div>
    </div>
  );
};
