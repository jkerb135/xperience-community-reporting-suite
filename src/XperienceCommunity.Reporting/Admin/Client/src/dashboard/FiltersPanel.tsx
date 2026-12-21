import { Button, ButtonColor, Inline, MenuItem, Select, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import type { DashboardFilter } from "./types.ts";

interface FiltersPanelProps {
  readonly filters: readonly DashboardFilter[];
  /** The panel's working copy of the chosen values by filter identifier; undefined while the panel is closed. */
  readonly draft: Readonly<Record<string, string>> | undefined;
  readonly onChange: (draft: Readonly<Record<string, string>>) => void;
  /** Closes the panel; true applies the draft. */
  readonly onClose: (apply: boolean) => void;
}

const ALL = "";

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts.
const focusOnMount = (element: HTMLElement | null) => element?.focus();

interface FilterSelectsProps {
  readonly filters: readonly DashboardFilter[];
  /** The chosen values by filter identifier; "All" is left out. */
  readonly values: Readonly<Record<string, string>>;
  readonly onChange: (values: Readonly<Record<string, string>>) => void;
}

/** One drop-down per filter, each starting with "All". */
export const FilterSelects = ({ filters, values, onChange }: FilterSelectsProps) => (
  <>
    {filters.map((filter) => (
      <Select
        key={filter.identifier}
        label={filter.displayName}
        value={values[filter.identifier] ?? ALL}
        onChange={(value) => {
          const next = { ...values };
          if (value) {
            next[filter.identifier] = value;
          } else {
            delete next[filter.identifier];
          }
          onChange(next);
        }}
      >
        <MenuItem primaryLabel="All" value={ALL} selected={!values[filter.identifier]} />
        {filter.options.map((option) => (
          <MenuItem key={option.value} primaryLabel={option.label} value={option.value} selected={values[filter.identifier] === option.value} />
        ))}
      </Select>
    ))}
  </>
);

/** The dashboard's Filters side panel: one drop-down per registered filter, edited as a draft and applied together. */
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
          <FilterSelects filters={filters} values={draft} onChange={onChange} />
        </Stack>
      </div>
    )}
  </SidePanel>
);
