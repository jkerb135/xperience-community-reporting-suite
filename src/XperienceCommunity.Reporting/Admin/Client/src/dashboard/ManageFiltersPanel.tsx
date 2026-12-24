import { useRef } from "react";
import { Checkbox, Spacing, Stack } from "@kentico/xperience-admin-components";
import { DraftPanel } from "./DraftPanel.tsx";
import { addableFilters, usageText } from "./managedFilters.ts";
import { MultiSelect } from "./MultiSelect.tsx";
import { SolidIcon } from "./SolidIcon.tsx";
import { text } from "./texts.ts";
import type { ManagedFilterList } from "./types.ts";

interface ManageFiltersPanelProps {
  readonly isOpen: boolean;
  /** Reads the filters the dashboard has and can have, with the user's changes; undefined when they can't be read. */
  readonly onLoad: () => Promise<ManagedFilterList | undefined>;
  /** Stores the filters in the user's draft. Gives why they were refused, or null once the page shows them. */
  readonly onApply: (list: ManagedFilterList, chosen: readonly string[], byAnyItem: boolean) => Promise<string | null>;
  readonly onClose: () => void;
}

/** The side panel of edit mode where filters are added to the whole dashboard and removed from it. */
export const ManageFiltersPanel = ({ isOpen, onLoad, onApply, onClose }: ManageFiltersPanelProps) => {
  const items = useRef<HTMLUListElement>(null);
  return (
    <DraftPanel isOpen={isOpen} headline={text("managefilters.headline")} explanation={text("managefilters.explanation")} loadFailed={text("managefilters.loadfailed")} onClose={onClose}
      onLoad={async () => {
        const list = await onLoad();
        return list && { list, chosen: list.chosen, byAnyItem: list.byAnyItem };
      }}
      onApply={({ list, chosen, byAnyItem }) => onApply(list, chosen, byAnyItem)}
    >
      {(value, change) => {
        const { list, chosen, byAnyItem } = value;
        /** Takes a filter out of the list. Its button is gone then, so the focus goes to the one after it, or to the list. */
        const remove = (identifier: string) => {
          const at = chosen.indexOf(identifier);
          change({ ...value, chosen: chosen.filter((other) => other !== identifier) });
          requestAnimationFrame(() => {
            const buttons = items.current?.querySelectorAll("button");
            (buttons?.[Math.min(at, buttons.length - 1)] ?? items.current)?.focus();
          });
        };
        return (
          <Stack spacing={Spacing.XL}>
            <ul ref={items} tabIndex={-1} aria-label={text("filters.headline")} className="rp-managed">
              {chosen.map((identifier) => {
                const filter = list.filters.find((item) => item.identifier === identifier);
                return filter && (
                  <li key={identifier}>
                    <div><b>{filter.displayName}</b><span>{usageText(filter, list.tileCount)}</span></div>
                    <button type="button" className="rp-ib" aria-label={text("managefilters.remove", { filter: filter.displayName })} title={text("managefilters.remove", { filter: filter.displayName })}
                      onClick={() => remove(identifier)}>
                      <SolidIcon name="remove" />
                    </button>
                  </li>
                );
              })}
              {chosen.length === 0 && <li>{text("managefilters.none")}</li>}
            </ul>
            <MultiSelect label={text("managefilters.add")} options={addableFilters(list, chosen)} chosen={[]} none={text("managefilters.add.placeholder")}
              onChange={(added) => change({ ...value, chosen: [...chosen, ...added] })} />
            <Checkbox label={text("managefilters.byanyitem")} explanationText={text("managefilters.byanyitem.explanation")} checked={byAnyItem}
              onChange={(_, checked) => change({ ...value, byAnyItem: checked })} />
          </Stack>
        );
      }}
    </DraftPanel>
  );
};
