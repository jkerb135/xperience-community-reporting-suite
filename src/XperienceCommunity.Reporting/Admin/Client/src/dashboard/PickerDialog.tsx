import { useMemo, useState } from "react";
import { Dialog, Icon, Input, NotificationBarAlert, Spinner } from "@kentico/xperience-admin-components";
import type { PickerItem } from "./types.ts";

interface PickerDialogProps {
  readonly isOpen: boolean;
  /** The data sources and widgets this user may add; null while they load. */
  readonly items: readonly PickerItem[] | null;
  /** Why the list or the add failed. */
  readonly error: string | null;
  readonly busy: boolean;
  readonly onAdd: (identifier: string) => void;
  readonly onClose: () => void;
}

/**
 * The Add tile dialog in Page Builder's Add widget style: a search box and cards grouped as data sources and custom widgets. Clicking
 * a card selects it and a double click adds it; Add tile adds the selected card.
 */
export const PickerDialog = ({ isOpen, items, error, busy, onAdd, onClose }: PickerDialogProps) => {
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<string | null>(null);
  const shown = useMemo(() => {
    const words = search.trim().toLowerCase();
    return (items ?? []).filter((item) => !words || `${item.name} ${item.description ?? ""}`.toLowerCase().includes(words));
  }, [items, search]);

  const group = (heading: string, id: string, widgets: boolean) => {
    const cards = shown.filter((item) => item.isWidget === widgets);
    return cards.length === 0 ? null : (
      <section aria-labelledby={id}>
        <h3 id={id}>{heading}</h3>
        <div className="rp-cards">
          {cards.map((item) => (
            <button key={item.identifier} type="button" className="rp-card" aria-pressed={selected === item.identifier}
              style={selected === item.identifier ? { borderColor: "var(--color-product)" } : undefined}
              onClick={() => setSelected(item.identifier)} onDoubleClick={() => onAdd(item.identifier)}>
              <span className="rp-cardic" aria-hidden="true"><Icon name={(item.icon ?? (widgets ? "xp-graph" : "xp-database")) as never} /></span>
              <span><b>{item.name}</b>{item.description && <span className="rp-desc">{item.description}</span>}</span>
            </button>
          ))}
        </div>
      </section>
    );
  };

  return (
    <Dialog
      isOpen={isOpen}
      headline="Add tile"
      width={880}
      headerCloseButton={{ tooltipText: "Close" }}
      isDismissable={!busy}
      actionInProgress={busy}
      onClose={onClose}
      notificationBar={error ? <NotificationBarAlert>{error}</NotificationBarAlert> : undefined}
      cancelAction={{ label: "Cancel", onClick: onClose, disabled: busy }}
      confirmAction={{ label: "Add tile", disabled: !selected || busy, inProgress: busy, onClick: () => selected && onAdd(selected) }}
    >
      <div className="rp-pick">
        <Input aria-label="Search data sources and widgets" placeholder="Search" value={search} onChange={(event) => setSearch(event.target.value)} />
        {items === null && !error ? <Spinner /> : (
          <>
            {group("Data sources", "rp-pick-sources", false)}
            {group("Custom widgets", "rp-pick-widgets", true)}
            {shown.length === 0 && <p className="rp-hint">{items?.length ? "Nothing matches your search." : "There is nothing you can add."}</p>}
          </>
        )}
      </div>
    </Dialog>
  );
};
