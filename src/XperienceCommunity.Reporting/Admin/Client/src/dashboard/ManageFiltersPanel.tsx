import { useEffect, useRef, useState } from "react";
import { Button, ButtonColor, Checkbox, Inline, NotificationBarAlert, SidePanel, SidePanelSize, Spacing, Spinner, Stack } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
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

/** The side panel of edit mode where filters are added to the dashboard and removed from it. Everything goes to the user's draft with Apply. */
export const ManageFiltersPanel = ({ isOpen, onLoad, onApply, onClose }: ManageFiltersPanelProps) => {
  const [list, setList] = useState<ManagedFilterList | null>(null);
  const [chosen, setChosen] = useState<readonly string[]>([]);
  const [byAnyItem, setByAnyItem] = useState(false);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const items = useRef<HTMLUListElement>(null);

  // Only on opening, so nothing chosen is overwritten.
  useEffect(() => {
    setList(null);
    setProblem(null);
    if (!isOpen) {
      return undefined;
    }
    let current = true;
    void onLoad().then((read) => {
      if (!current) {
        return;
      }
      if (read) {
        setList(read);
        setChosen(read.chosen);
        setByAnyItem(read.byAnyItem);
      } else {
        setProblem(text("managefilters.loadfailed"));
      }
    });
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isOpen]);

  const apply = async () => {
    if (!list) {
      return;
    }
    setBusy(true);
    setProblem(null);
    setProblem(await onApply(list, chosen, byAnyItem));
    setBusy(false);
  };

  /** Takes a filter out of the list. Its button is gone then, so the focus goes to the one after it, or to the list. */
  const remove = (identifier: string) => {
    const at = chosen.indexOf(identifier);
    setChosen(chosen.filter((other) => other !== identifier));
    requestAnimationFrame(() => {
      const buttons = items.current?.querySelectorAll("button");
      (buttons?.[Math.min(at, buttons.length - 1)] ?? items.current)?.focus();
    });
  };

  return (
    <SidePanel
      headline={text("managefilters.headline")}
      size={SidePanelSize.Stackable}
      isVisible={isOpen}
      tooltips={{ close: text("common.close") }}
      onClose={onClose}
      notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
      footer={
        <div style={{ display: "flex", justifyContent: "flex-end", width: "100%" }}>
          <Inline spacingX={Spacing.S}>
            <Button label={text("common.cancel")} color={ButtonColor.Secondary} disabled={busy} onClick={onClose} />
            <Button label={text("common.apply")} color={ButtonColor.Primary} disabled={!list || busy} inProgress={busy} onClick={() => void apply()} />
          </Inline>
        </div>
      }
    >
      {isOpen && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access">
          <p>{text("managefilters.explanation")}</p>
          {!list && !problem && <Spinner />}
          {list && (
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
                onChange={(added) => setChosen([...chosen, ...added])} />
              <Checkbox label={text("managefilters.byanyitem")} explanationText={text("managefilters.byanyitem.explanation")} checked={byAnyItem}
                onChange={(_, checked) => setByAnyItem(checked)} />
            </Stack>
          )}
        </div>
      )}
    </SidePanel>
  );
};
