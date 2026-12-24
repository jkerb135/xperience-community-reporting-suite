import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Input, MenuItem, NotificationBarAlert, RadioButton, RadioGroup, Select, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
import { MultiSelect } from "./MultiSelect.tsx";
import { text } from "./texts.ts";
import type { ChangeResult, DashboardTile, DashboardView, SaveViewResult, ViewFilters, ViewPeople } from "./types.ts";

interface ViewPanelProps {
  /** The view to change; null adds a view, undefined closes the panel. */
  readonly edited: DashboardView | null | undefined;
  /** What a new view starts with; null for nothing. */
  readonly start: ViewStart | null;
  /** Every view, in its order. */
  readonly views: readonly DashboardView[];
  /** Whether the user can choose who can see a new view. */
  readonly canManageAccess: boolean;
  readonly onClose: () => void;
  /**
   * Called after a change was stored in the user's draft, with the ID of what to show, 0 for the whole dashboard, what to tell a screen reader, and
   * whether to go on to the view's filters.
   */
  readonly onChanged: (viewId: number, said: string, toFilters?: boolean) => void;
}

/** The tiles and filters a new view starts with. */
export interface ViewStart {
  readonly tileIds: readonly number[];
  readonly filters: ViewFilters;
  /** The view the filters come from; 0 for the whole dashboard. */
  readonly startedFrom: number;
  /** Names the filters in use with their values. */
  readonly described: readonly string[];
}

/** What the panel's fields hold. */
interface Fields {
  readonly name: string;
  readonly tileIds: readonly number[];
  readonly isRestricted: boolean;
  readonly roleIds: readonly number[];
  readonly userIds: readonly number[];
  readonly position: number;
}

/**
 * The side panel where a view is added, changed or deleted: its name and its tiles, and until it is saved also who can see it; after that, the
 * dashboard's General page has it. Its filters have a panel of their own. Everything goes to the user's draft.
 */
export const ViewPanel = ({ edited, start, views, canManageAccess, onClose, onChanged }: ViewPanelProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [fields, setFields] = useState<Fields | null>(null);
  const [tiles, setTiles] = useState<readonly DashboardTile[] | null>(null);
  const [people, setPeople] = useState<ViewPeople | null>(null);
  const [busy, setBusy] = useState<"save" | "delete" | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const open = edited !== undefined;
  // An ID below 0 is that of a view that isn't saved yet.
  const isNew = !edited || edited.id < 0;
  const choosesPeople = isNew && canManageAccess;

  // Only on opening, so nothing typed is overwritten. Reads the tiles of the whole dashboard, because the page may show another view.
  useEffect(() => {
    setProblem(null);
    setTiles(null);
    setPeople(null);
    if (!open) {
      setFields(null);
      return undefined;
    }
    setFields({
      name: edited?.name ?? "", tileIds: edited?.tileIds ?? start?.tileIds ?? [], isRestricted: edited?.isRestricted ?? false, roleIds: edited?.roleIds ?? [], userIds: edited?.userIds ?? [],
      position: edited ? views.findIndex((view) => view.id === edited.id) : views.length,
    });
    let current = true;
    void Promise.all([
      executeCommand<{ tiles: readonly DashboardTile[] }, object>("ListTiles", { draft: true, viewId: 0 }),
      choosesPeople ? executeCommand<ViewPeople>("ListViewPeople") : undefined,
    ]).then(([list, found]) => {
      if (!current) {
        return;
      }
      setTiles(list?.tiles ?? null);
      if (start && list) {
        // The page may have shown the saved dashboard, with a tile the user's changes no longer have.
        setFields((current) => current && { ...current, tileIds: current.tileIds.filter((id) => list.tiles.some((tile) => tile.id === id)) });
      }
      setPeople(found ?? null);
      if (!list || (choosesPeople && !found)) {
        setProblem(text("views.loadfailed"));
      }
    }).catch(() => current && setProblem(text("views.loadfailed")));
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [edited]);

  /**
   * Stores the view in the user's draft.
   * @param toFilters Whether to go on to its filters.
   */
  const save = async (toFilters = false) => {
    if (!fields) {
      return;
    }
    setBusy("save");
    setProblem(null);
    const { isRestricted, roleIds, userIds, ...rest } = fields;
    // Someone listed before stays listed for as long as the panel is open, but only counts while the choice is "only these".
    const people = { isRestricted, ...(isRestricted ? { roleIds, userIds } : {}) };
    const answer = await executeCommand<SaveViewResult, object>("SaveView",
      { viewId: edited?.id ?? 0, ...rest, ...(start ? { filters: start.filters, startedFrom: start.startedFrom } : {}), ...(choosesPeople ? people : {}) }).catch(() => undefined);
    setBusy(null);
    if (answer?.viewId) {
      onChanged(answer.viewId, text("views.viewapplied"), toFilters);
    } else {
      setProblem(answer?.message ?? text("views.savefailed"));
    }
  };

  const remove = async () => {
    setBusy("delete");
    setProblem(null);
    const answer = await executeCommand<ChangeResult, object>("RemoveView", { viewId: edited!.id }).catch(() => undefined);
    setBusy(null);
    if (answer?.saved) {
      onChanged(0, text("views.deleted"));
    } else {
      setProblem(answer?.message ?? text("views.deletefailed"));
    }
  };

  const change = (part: Partial<Fields>) => setFields((current) => current && { ...current, ...part });

  /**
   * A multi-select, left out when there is nothing to choose.
   * @param label Its label.
   * @param field The IDs it changes.
   * @param items What can be chosen.
   */
  const choices = (label: string, field: "tileIds" | "roleIds" | "userIds", items: readonly { readonly id: number; readonly name: string }[]) => fields && items.length > 0 && (
    <MultiSelect label={label} options={items.map(({ id, name }) => ({ value: String(id), label: name }))} chosen={fields[field].map(String)} none={text("views.nonechosen")}
      onChange={(chosen) => change({ [field]: chosen.map(Number) })} />
  );

  const ready = fields !== null && tiles !== null && (!choosesPeople || people !== null) && busy === null;
  const complete = ready && fields.name.trim() !== "" && fields.tileIds.length > 0;
  const places = views.length + (edited ? 0 : 1);
  return (
    <SidePanel
      headline={edited ? text("views.headline", { name: edited.name }) : text("views.new")}
      size={SidePanelSize.Stackable}
      isVisible={open}
      tooltips={{ close: text("common.close") }}
      onClose={onClose}
      notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
      footer={
        <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
          {edited ? <Button label={text("views.delete")} color={ButtonColor.Secondary} disabled={busy !== null} inProgress={busy === "delete"} onClick={() => void remove()} /> : <span />}
          <Button label={text("common.apply")} color={ButtonColor.Primary} disabled={!complete} inProgress={busy === "save"} onClick={() => void save()} />
        </div>
      }
    >
      {open && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access">
          {fields && (
            <Stack spacing={Spacing.XL}>
              <div><p>{text("views.explanation")}</p></div>
              <Input label={text("views.name")} markAsRequired value={fields.name} onChange={(event) => change({ name: event.target.value })} />
              {tiles && choices(text("views.tiles"), "tileIds", tiles.map((tile) => ({ id: tile.id, name: tile.title })))}
              {start && Object.keys(start.filters).length > 0 && (
                <div>
                  <p>{start.described.length > 0 ? text("views.startfilters", { filters: start.described.join("; ") }) : text("views.startfilters.excluded")}</p>
                  <button type="button" className="rp-link" disabled={!complete} onClick={() => void save(true)}>{text("views.startfilters.change")}</button>
                </div>
              )}
              {people && (
                <RadioGroup name="rp-audience" label={text("views.audience")} value={String(fields.isRestricted)} onChange={(value) => change({ isRestricted: value === "true" })}>
                  <RadioButton value="false">{text("views.audience.everyone")}</RadioButton>
                  <RadioButton value="true">{text("views.audience.restricted")}</RadioButton>
                </RadioGroup>
              )}
              {people && <div><p>{fields.isRestricted
                ? text("views.audience.restricted.explanation")
                : text("views.audience.everyone.explanation")}</p></div>}
              {people && fields.isRestricted && choices(text("views.roles"), "roleIds", people.roles)}
              {people && fields.isRestricted && choices(text("views.users"), "userIds", people.users)}
              {people && fields.isRestricted && fields.roleIds.length + fields.userIds.length === 0 && <div><p>{text("views.audience.nobody")}</p></div>}
              {people && <div><p>{text("views.audience.data")}</p></div>}
              {isNew && !canManageAccess && <div><p>{text("views.audience.denied")}</p></div>}
              {!isNew && <div><p>{text("views.audience.saved")}</p></div>}
              {places > 1 && (
                <Select label={text("views.order")} value={String(fields.position)} explanationText={text("views.order.explanation")}
                  onChange={(value) => value && change({ position: Number(value) })}>
                  {Array.from({ length: places }, (_, index) => (
                    <MenuItem key={index} primaryLabel={text("views.position", { position: index + 1, total: places })} value={String(index)} selected={fields.position === index} />
                  ))}
                </Select>
              )}
            </Stack>
          )}
        </div>
      )}
    </SidePanel>
  );
};
