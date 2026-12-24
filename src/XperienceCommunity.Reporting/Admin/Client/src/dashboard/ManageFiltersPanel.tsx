import { useEffect, useRef, useState } from "react";
import { Checkbox, Spacing, Stack } from "@kentico/xperience-admin-components";
import { optionsOf } from "./choices.ts";
import { DraftPanel } from "./DraftPanel.tsx";
import { addableFilters, usageText } from "./managedFilters.ts";
import { MultiSelect } from "./MultiSelect.tsx";
import type { FilterValues } from "./range.ts";
import { SolidIcon } from "./SolidIcon.tsx";
import { text } from "./texts.ts";
import type { DashboardFilter, ManagedFilter, ManagedFilterList } from "./types.ts";

interface ManageFiltersPanelProps {
  readonly isOpen: boolean;
  /** Reads the filters the dashboard has and can have, with the user's changes; undefined when they can't be read. */
  readonly onLoad: () => Promise<ManagedFilterList | undefined>;
  /** Stores the filters in the user's draft. Gives why they were refused, or null once the page shows them. */
  readonly onApply: (list: ManagedFilterList, chosen: readonly string[], byAnyItem: boolean, values: FilterValues) => Promise<string | null>;
  /** Reads the choices of a filter; undefined when they can't be read. */
  readonly onLoadValues: (identifier: string) => Promise<DashboardFilter | undefined>;
  readonly onClose: () => void;
}

interface StartingValuesProps {
  readonly filter: ManagedFilter;
  /** The values chosen; none is "All". */
  readonly chosen: readonly string[];
  readonly onLoad: (identifier: string) => Promise<DashboardFilter | undefined>;
  readonly onChange: (values: readonly string[]) => void;
}

/** The field for the values the dashboard opens with in one filter. It reads its choices when it appears, so a filter can get values as soon as it is added. */
const StartingValues = ({ filter, chosen, onLoad, onChange }: StartingValuesProps) => {
  const [read, setRead] = useState<DashboardFilter | null | undefined>(null);
  useEffect(() => {
    let current = true;
    void onLoad(filter.identifier).then((answer) => current && setRead(answer));
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter.identifier]);
  if (read === null) {
    return <span>{text("managefilters.values.loading")}</span>;
  }
  return read === undefined ? <span>{text("managefilters.values.failed")}</span>
    : <MultiSelect label={text("managefilters.values", { filter: filter.displayName })} options={optionsOf(read, chosen)} chosen={chosen} none={text("filters.all")} onChange={onChange} />;
};

/** The side panel of edit mode where filters are added to the whole dashboard and removed from it, and get the values it opens with. */
export const ManageFiltersPanel = ({ isOpen, onLoad, onLoadValues, onApply, onClose }: ManageFiltersPanelProps) => {
  const items = useRef<HTMLUListElement>(null);
  return (
    <DraftPanel isOpen={isOpen} headline={text("managefilters.headline")} explanation={text("managefilters.explanation")} loadFailed={text("managefilters.loadfailed")} onClose={onClose}
      onLoad={async () => {
        const list = await onLoad();
        return list && { list, chosen: list.chosen, byAnyItem: list.byAnyItem, values: list.values };
      }}
      onApply={({ list, chosen, byAnyItem, values }) => onApply(list, chosen, byAnyItem, Object.fromEntries(Object.entries(values).filter(([id]) => chosen.includes(id))))}
    >
      {(value, change) => {
        const { list, chosen, byAnyItem, values } = value;
        /** Takes a filter out of the list. Its button is gone then, so the focus goes to the one after it, or to the list. */
        const remove = (identifier: string) => {
          const at = chosen.indexOf(identifier);
          change({ ...value, chosen: chosen.filter((other) => other !== identifier) });
          requestAnimationFrame(() => {
            const buttons = items.current?.querySelectorAll<HTMLElement>(".rp-ib");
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
                    <div>
                      <b>{filter.displayName}</b><span>{usageText(filter, list.tileCount)}</span>
                      <StartingValues filter={filter} chosen={values[identifier] ?? []} onLoad={onLoadValues}
                        onChange={(next) => change({ ...value, values: { ...values, [identifier]: next } })} />
                    </div>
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
