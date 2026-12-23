import { useMemo, useState } from "react";
import { Dialog, Icon, Input, NotificationBarAlert, Spinner } from "@kentico/xperience-admin-components";
import { text } from "./texts.ts";
import type { PickerItem } from "./types.ts";

interface PickerDialogProps {
  readonly isOpen: boolean;
  /** The ready-made tiles, data sources and widgets this user may add; null while they load. */
  readonly items: readonly PickerItem[] | null;
  /** Why the list or the add failed. */
  readonly error: string | null;
  readonly busy: boolean;
  readonly onAdd: (item: PickerItem) => void;
  readonly onClose: () => void;
}

/**
 * The Add tile dialog in Page Builder's Add widget style: a search box and cards, the finished tiles first, under their own headings and
 * Widgets, then the data sources to build a tile from. Clicking a card selects it and a double click adds it; Add tile adds the selected card.
 */
export const PickerDialog = ({ isOpen, items, error, busy, onAdd, onClose }: PickerDialogProps) => {
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<PickerItem | null>(null);
  const shown = useMemo(() => {
    const words = search.trim().toLowerCase();
    return (items ?? []).filter((item) => !words || `${item.name} ${item.description ?? ""} ${item.group ?? ""}`.toLowerCase().includes(words));
  }, [items, search]);

  const headings = [...new Set(shown.flatMap((item) => item.group ?? []))];

  const group = (heading: string, id: string, cards: readonly PickerItem[]) =>
    cards.length === 0 ? null : (
      <section key={id} aria-labelledby={id}>
        <h3 id={id}>{heading}</h3>
        <div className="rp-cards">
          {cards.map((item) => (
            <button key={item.identifier} type="button" className="rp-card" aria-pressed={selected === item}
              style={selected === item ? { borderColor: "var(--color-product)" } : undefined}
              onClick={() => setSelected(item)} onDoubleClick={() => onAdd(item)}>
              <span className="rp-cardic" aria-hidden="true"><Icon name={(item.icon ?? (item.isWidget ? "xp-graph" : "xp-database")) as never} /></span>
              <span><b>{item.name}</b>{item.description && <span className="rp-desc">{item.description}</span>}</span>
            </button>
          ))}
        </div>
      </section>
    );

  return (
    <Dialog
      isOpen={isOpen}
      headline={text("picker.add")}
      width={880}
      headerCloseButton={{ tooltipText: text("common.close") }}
      isDismissable={!busy}
      actionInProgress={busy}
      onClose={onClose}
      notificationBar={error ? <NotificationBarAlert>{error}</NotificationBarAlert> : undefined}
      cancelAction={{ label: text("common.cancel"), onClick: onClose, disabled: busy }}
      confirmAction={{ label: text("picker.add"), disabled: !selected || busy, inProgress: busy, onClick: () => selected && onAdd(selected) }}
    >
      <div className="rp-pick">
        <Input aria-label={text("picker.search.label")} placeholder={text("picker.search")} value={search} onChange={(event) => setSearch(event.target.value)} />
        {items === null && !error ? <Spinner /> : (
          <>
            {headings.map((heading, index) => group(heading, `rp-pick-ready-${index}`, shown.filter((item) => item.group === heading)))}
            {group(text("picker.widgets"), "rp-pick-widgets", shown.filter((item) => item.group === null && item.isWidget))}
            {group(text("picker.sources"), "rp-pick-sources", shown.filter((item) => item.group === null && !item.isWidget))}
            {shown.length === 0 && <p className="rp-hint">{items?.length ? text("select.nomatch") : text("picker.empty")}</p>}
          </>
        )}
      </div>
    </Dialog>
  );
};
