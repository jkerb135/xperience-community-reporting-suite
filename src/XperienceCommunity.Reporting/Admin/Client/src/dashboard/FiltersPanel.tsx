import { useState } from "react";
import { Button, ButtonColor, Checkbox, Inline, Input, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import type { FilterValues } from "./range.ts";
import type { DashboardFilter } from "./types.ts";

interface FiltersPanelProps {
  readonly filters: readonly DashboardFilter[];
  /** The panel's working copy of the values in use by filter identifier; undefined while the panel is closed. */
  readonly draft: FilterValues | undefined;
  readonly onChange: (draft: FilterValues) => void;
  /** Closes the panel; true applies the draft. */
  readonly onClose: (apply: boolean) => void;
}

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts, without scrolling past its top.
const focusOnMount = (element: HTMLElement | null) => element?.focus({ preventScroll: true });

/** With more options than this, a search box shows above them. */
const SEARCH_FROM = 10;

interface FilterChoicesProps {
  readonly filter: DashboardFilter;
  /** The chosen values of every filter; "All" is left out. */
  readonly values: FilterValues;
  readonly onChange: (values: FilterValues) => void;
  /** What nothing chosen means. */
  readonly none?: string;
}

/** One filter's choices as checkboxes, under the names of those chosen; none chosen is "All". One the view locks shows only its values. */
export const FilterChoices = ({ filter, values, onChange, none = "All" }: FilterChoicesProps) => {
  const [search, setSearch] = useState("");
  if (filter.rule?.isLocked) {
    return (
      <div><fieldset className="rp-people">
        <legend>{filter.displayName}</legend>
        <p>{filter.rule.values.map((option) => option.label).join(", ") || "None available to you"}</p>
        <p>Set by this view.</p>
      </fieldset></div>
    );
  }
  const chosen = values[filter.identifier] ?? [];
  // The view may open with values the filter doesn't offer this user.
  const offered = [...filter.options, ...(filter.rule?.values ?? []).filter(({ value }) => !filter.options.some((option) => option.value === value))];
  // A stored value may no longer be offered; it still needs a checkbox, or nobody could take it out.
  const options = [...offered, ...chosen.filter((value) => !offered.some((option) => option.value === value))
    .map((value) => ({ value, label: `${value} (no longer available)` }))];
  const words = search.trim().toLowerCase();
  const shown = options.filter((option) => option.label.toLowerCase().includes(words));

  /**
   * Adds or takes out one value.
   * @param value The value.
   * @param checked Whether it is now chosen.
   */
  const toggle = (value: string, checked: boolean) => {
    // In the options' order, so the same choice always compares equal.
    const next = options.map((option) => option.value).filter((other) => (other === value ? checked : chosen.includes(other)));
    const { [filter.identifier]: _, ...rest } = values;
    onChange(next.length > 0 ? { ...rest, [filter.identifier]: next } : rest);
  };

  return (
    <div><fieldset className="rp-people">
      <legend>{filter.displayName}</legend>
      <p>{options.filter((option) => chosen.includes(option.value)).map((option) => option.label).join(", ") || none}</p>
      {options.length > SEARCH_FROM && (
        <Input aria-label={`Search ${filter.displayName}`} placeholder="Search" value={search} onChange={(event) => setSearch(event.target.value)} />
      )}
      <div className="rp-choices">
        {shown.map((option) => (
          <Checkbox key={option.value} label={option.label} checked={chosen.includes(option.value)} onChange={(_, checked) => toggle(option.value, checked)} />
        ))}
        {shown.length === 0 && <p role="status">{options.length > 0 ? "Nothing matches your search." : "There is nothing to choose."}</p>}
      </div>
    </fieldset></div>
  );
};

/** The dashboard's Filters side panel: the choices of each registered filter, edited as a draft and applied together. */
export const FiltersPanel = ({ filters, draft, onChange, onClose }: FiltersPanelProps) => (
  <SidePanel
    headline="Filters"
    size={SidePanelSize.Stackable}
    isVisible={draft !== undefined}
    tooltips={{ close: "Close" }}
    onClose={() => onClose(false)}
    footer={
      <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
        <Button label="Clear all" icon="xp-times-circle" color={ButtonColor.Secondary} onClick={() => onChange({})} />
        <Inline spacingX={Spacing.S}>
          <Button label="Cancel" color={ButtonColor.Secondary} onClick={() => onClose(false)} />
          <Button label="Apply" color={ButtonColor.Primary} onClick={() => onClose(true)} />
        </Inline>
      </div>
    }
  >
    {draft && (
      <div ref={focusOnMount} tabIndex={-1} style={{ outline: "none" }}>
        <Stack spacing={Spacing.XL}>
          {filters.map((filter) => <FilterChoices key={filter.identifier} filter={filter} values={draft} onChange={onChange} />)}
        </Stack>
      </div>
    )}
  </SidePanel>
);
