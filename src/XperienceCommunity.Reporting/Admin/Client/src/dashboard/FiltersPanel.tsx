import { Button, ButtonColor, Inline, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import { optionsOf } from "./choices.ts";
import { MultiSelect } from "./MultiSelect.tsx";
import type { FilterValues } from "./range.ts";
import { text } from "./texts.ts";
import type { DashboardFilter } from "./types.ts";

interface FiltersPanelProps {
  /** The filters whose values can be chosen; without any, the panel says so. */
  readonly filters: readonly DashboardFilter[];
  /** Whether the user can edit the dashboard, and so is told how it gets filters. */
  readonly canUpdate: boolean;
  /** The panel's working copy of the values in use by filter identifier; undefined while the panel is closed. */
  readonly draft: FilterValues | undefined;
  readonly onChange: (draft: FilterValues) => void;
  /** Closes the panel; true applies the draft. */
  readonly onClose: (apply: boolean) => void;
}

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts, without scrolling past its top.
const focusOnMount = (element: HTMLElement | null) => element?.focus({ preventScroll: true });

interface FilterChoicesProps {
  readonly filter: DashboardFilter;
  /** The chosen values of every filter; "All" is left out. */
  readonly values: FilterValues;
  readonly onChange: (values: FilterValues) => void;
  /** What nothing chosen means. */
  readonly none?: string;
}

/** One filter's choices in a multi-select; none chosen is "All". One the view locks shows only its values. */
export const FilterChoices = ({ filter, values, onChange, none = text("filters.all") }: FilterChoicesProps) => {
  if (filter.rule?.isLocked) {
    return (
      <div><fieldset className="rp-people">
        <legend>{filter.displayName}</legend>
        <p>{filter.rule.values.map((option) => option.label).join(", ") || text("filters.noneavailable")}</p>
        <p>{text("filters.setbyview")}</p>
      </fieldset></div>
    );
  }
  const chosen = values[filter.identifier] ?? [];
  const { [filter.identifier]: _, ...rest } = values;
  return (
    <MultiSelect label={filter.displayName} options={optionsOf(filter, chosen)} chosen={chosen} none={none}
      onChange={(next) => onChange(next.length > 0 ? { ...rest, [filter.identifier]: next } : rest)} />
  );
};

/** The dashboard's Filters side panel: the choices of each registered filter, edited as a draft and applied together. */
export const FiltersPanel = ({ filters, canUpdate, draft, onChange, onClose }: FiltersPanelProps) => (
  <SidePanel
    headline={text("filters.headline")}
    size={SidePanelSize.Stackable}
    isVisible={draft !== undefined}
    tooltips={{ close: text("common.close") }}
    onClose={() => onClose(false)}
    footer={filters.length === 0 ? undefined : (
      <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
        <Button label={text("filters.clear")} icon="xp-times-circle" color={ButtonColor.Secondary} onClick={() => onChange({})} />
        <Inline spacingX={Spacing.S}>
          <Button label={text("common.cancel")} color={ButtonColor.Secondary} onClick={() => onClose(false)} />
          <Button label={text("common.apply")} color={ButtonColor.Primary} onClick={() => onClose(true)} />
        </Inline>
      </div>
    )}
  >
    {draft && (
      <div ref={focusOnMount} tabIndex={-1} style={{ outline: "none" }}>
        <Stack spacing={Spacing.XL}>
          {filters.length === 0 && <div><p>{canUpdate ? text("filters.empty.editor") : text("filters.empty")}</p></div>}
          {filters.map((filter) => <FilterChoices key={filter.identifier} filter={filter} values={draft} onChange={onChange} />)}
        </Stack>
      </div>
    )}
  </SidePanel>
);
