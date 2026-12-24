import { useRef } from "react";
import { Button, ButtonColor, ButtonSize, Tag } from "@kentico/xperience-admin-components";
import { appliedFilters } from "./choices.ts";
import type { FilterValues } from "./range.ts";
import { text } from "./texts.ts";
import type { DashboardFilter } from "./types.ts";

interface AppliedFiltersProps {
  readonly filters: readonly DashboardFilter[];
  /** The values in use by filter identifier; "All" is left out. */
  readonly inUse: FilterValues;
  /** The new values in use after one was taken out or all were cleared. */
  readonly onFilters: (values: FilterValues) => void;
  /** Starts a new view with the filters in use; null hides the button. */
  readonly onSave: (() => void) | null;
}

/** The bar below the filter bar while a filter is in use: a tag for each that takes it out, Clear all, and Save as view. A filter the view locks can't be taken out. */
export const AppliedFilters = ({ filters, inUse, onFilters, onSave }: AppliedFiltersProps) => {
  const bar = useRef<HTMLDivElement>(null);
  const applied = appliedFilters(filters, inUse);
  if (applied.length === 0) {
    return null;
  }

  /** Applies new values and moves the focus, whose button is gone: to the bar while it is there, otherwise to the Filter button, or without one to the first button of the filter bar. */
  const apply = (values: FilterValues) => {
    onFilters(values);
    requestAnimationFrame(() => (bar.current ?? document.querySelector<HTMLElement>(".rp-ftoggle [aria-expanded]") ?? document.querySelector<HTMLElement>(".rp-fbar button"))?.focus({ preventScroll: true }));
  };
  return (
    <div ref={bar} className="rp-applied" role="group" aria-label={text("filters.applied")} tabIndex={-1}>
      <span>{text("filters.applied")}</span>
      {applied.some((item) => !item.isLocked) && <Button label={text("filters.clear")} icon="xp-times-circle" size={ButtonSize.S} color={ButtonColor.Quinary} onClick={() => apply({})} />}
      {onSave && <Button label={text("filters.saveasview")} icon="xp-plus-square" size={ButtonSize.S} color={ButtonColor.Quinary} onClick={onSave} />}
      {applied.map(({ identifier, name, labels, isLocked }) => (
        <Tag key={identifier} readOnly={isLocked}
          label={labels.length > 1 ? text("filters.applied.more", { name, value: labels[0], number: labels.length - 1 }) : text("filters.applied.one", { name, value: labels[0] })}
          tooltipText={isLocked ? `${labels.join(", ")}. ${text("filters.setbyview")}` : labels.join(", ")}
          onRemoveClick={isLocked ? undefined : () => apply(Object.fromEntries(Object.entries(inUse).filter(([id]) => id !== identifier)))} />
      ))}
    </div>
  );
};
