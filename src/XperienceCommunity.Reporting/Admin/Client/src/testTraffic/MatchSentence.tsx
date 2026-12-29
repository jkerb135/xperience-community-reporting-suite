import { useEffect, useId, useRef } from "react";
import { ConditionOperatorSelect, MenuItem, Select } from "@kentico/xperience-admin-components";
import { text } from "../dashboard/texts.ts";
import type { Match } from "./rule.ts";

interface MatchSentenceProps {
  /** The words before and after the choice. */
  readonly before: string;
  readonly after: string;
  readonly match: Match;
  readonly onChange: (match: Match) => void;
}

/** A sentence with the choice between any and all in it; the sentence names the choice for screen readers. */
export const MatchSentence = ({ before, after, match, onChange }: MatchSentenceProps) => {
  const id = useId();
  const input = useRef<HTMLInputElement>(null);
  // Select has no property for this; it goes on the native input.
  useEffect(() => input.current?.setAttribute("aria-labelledby", `${id}-before ${id}-after`), [id]);
  return (
    <ConditionOperatorSelect>
      <span id={`${id}-before`} className="rp-tt-word">{before}</span>
      <div className="rp-tt-match">
        <Select value={match} inputRef={input} onChange={(value) => value && onChange(value as Match)}>
          <MenuItem primaryLabel={text("testtraffic.any")} value="any" />
          <MenuItem primaryLabel={text("testtraffic.all")} value="all" />
        </Select>
      </div>
      <span id={`${id}-after`} className="rp-tt-word">{after}</span>
    </ConditionOperatorSelect>
  );
};
