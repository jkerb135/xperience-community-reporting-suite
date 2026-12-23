import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Input, MenuItem, NotificationBarAlert, RadioButton, RadioGroup, Select, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
import { MultiSelect } from "./MultiSelect.tsx";
import { ViewFilterRules } from "./ViewFilterRules.tsx";
import { text } from "./texts.ts";
import type { ChangeResult, DashboardFilter, DashboardTile, DashboardView, SaveViewResult, ViewFilters, ViewPeople } from "./types.ts";

interface ViewPanelProps {
  /** The view to change, or the whole dashboard, of which only who can see it changes; null adds a view, undefined closes the panel. */
  readonly edited: DashboardView | null | undefined;
  /** Every view, in its order. */
  readonly views: readonly DashboardView[];
  /** Whether the user can choose who can see it. */
  readonly canManageAccess: boolean;
  readonly onClose: () => void;
  /** Called after a change was stored in the user's draft, with the ID of what to show, 0 for the whole dashboard, and what to tell a screen reader. */
  readonly onChanged: (viewId: number, said: string) => void;
}

/** What the panel's fields hold. */
interface Fields {
  readonly name: string;
  readonly tileIds: readonly number[];
  readonly isRestricted: boolean;
  readonly roleIds: readonly number[];
  readonly userIds: readonly number[];
  readonly position: number;
  readonly filters: ViewFilters;
}

/**
 * The side panel where a view is added, changed or deleted: its name, its tiles, its filters and who can see it. For the whole dashboard it only has who can
 * see it. Everything goes to the user's draft.
 */
export const ViewPanel = ({ edited, views, canManageAccess, onClose, onChanged }: ViewPanelProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [fields, setFields] = useState<Fields | null>(null);
  const [tiles, setTiles] = useState<readonly DashboardTile[] | null>(null);
  const [filters, setFilters] = useState<readonly DashboardFilter[] | null>(null);
  const [people, setPeople] = useState<ViewPeople | null>(null);
  const [busy, setBusy] = useState<"save" | "delete" | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const open = edited !== undefined;
  const isWhole = edited?.id === 0;

  // Only on opening, so nothing typed is overwritten. Reads the tiles of the whole dashboard, because the page may show another view.
  useEffect(() => {
    setProblem(null);
    setTiles(null);
    setFilters(null);
    setPeople(null);
    if (!open) {
      setFields(null);
      return undefined;
    }
    setFields({
      name: edited?.name ?? "", tileIds: edited?.tileIds ?? [], isRestricted: edited?.isRestricted ?? false, roleIds: edited?.roleIds ?? [], userIds: edited?.userIds ?? [],
      position: edited ? views.findIndex((view) => view.id === edited.id) : views.length, filters: edited?.filters ?? {},
    });
    let current = true;
    void Promise.all([
      executeCommand<{ tiles: readonly DashboardTile[] }, object>("ListTiles", { draft: true, viewId: 0 }),
      canManageAccess ? executeCommand<ViewPeople>("ListViewPeople") : undefined,
      executeCommand<{ filters: readonly DashboardFilter[] }>("ListViewFilters"),
    ]).then(([list, found, read]) => {
      if (!current) {
        return;
      }
      setTiles(list?.tiles ?? null);
      setPeople(found ?? null);
      setFilters(read?.filters ?? null);
      if (!list || !read || (canManageAccess && !found)) {
        setProblem(text("views.loadfailed"));
      }
    }).catch(() => current && setProblem(text("views.loadfailed")));
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [edited]);

  const save = async () => {
    if (!fields) {
      return;
    }
    setBusy("save");
    setProblem(null);
    const { isRestricted, roleIds, userIds, ...rest } = fields;
    // Someone listed before stays listed for as long as the panel is open, but only counts while the choice is "only these".
    const people = { isRestricted, ...(isRestricted ? { roleIds, userIds } : {}) };
    if (isWhole) {
      const answer = await executeCommand<ChangeResult, object>("SaveAudience", people).catch(() => undefined);
      setBusy(null);
      if (answer?.saved) {
        onChanged(0, text("views.applied"));
      } else {
        setProblem(answer?.message ?? text("views.audiencefailed"));
      }
      return;
    }
    const answer = await executeCommand<SaveViewResult, object>("SaveView",
      { viewId: edited?.id ?? 0, ...rest, ...(canManageAccess ? people : {}) }).catch(() => undefined);
    setBusy(null);
    if (answer?.viewId) {
      onChanged(answer.viewId, text("views.viewapplied"));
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

  const ready = fields !== null && tiles !== null && filters !== null && (!canManageAccess || people !== null) && busy === null;
  const places = views.length + (edited ? 0 : 1);
  return (
    <SidePanel
      headline={isWhole ? text("views.whole.headline") : edited ? text("views.headline", { name: edited.name }) : text("views.new")}
      size={SidePanelSize.Stackable}
      isVisible={open}
      tooltips={{ close: text("common.close") }}
      onClose={onClose}
      notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
      footer={
        <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
          {edited && !isWhole ? <Button label={text("views.delete")} color={ButtonColor.Secondary} disabled={busy !== null} inProgress={busy === "delete"} onClick={() => void remove()} /> : <span />}
          <Button label={text("common.apply")} color={ButtonColor.Primary} disabled={!ready || (!isWhole && (!fields.name.trim() || fields.tileIds.length === 0 || Object.values(fields.filters).some((rule) => rule.values.length === 0)))} inProgress={busy === "save"} onClick={() => void save()} />
        </div>
      }
    >
      {open && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access">
          {fields && (
            <Stack spacing={Spacing.XL}>
              {!isWhole && <div><p>{text("views.explanation")}</p></div>}
              {!isWhole && <Input label={text("views.name")} markAsRequired value={fields.name} onChange={(event) => change({ name: event.target.value })} />}
              {!isWhole && tiles && choices(text("views.tiles"), "tileIds", tiles.map((tile) => ({ id: tile.id, name: tile.title })))}
              {!isWhole && filters && filters.length > 0 && (
                <ViewFilterRules filters={filters} rules={fields.filters} onChange={(rules) => change({ filters: rules })} />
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
              {!canManageAccess && <div><p>{text("views.audience.denied")}{!edited && ` ${text("views.audience.denied.new")}`}</p></div>}
              {!isWhole && places > 1 && (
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
