import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Checkbox, Input, MenuItem, NotificationBarAlert, RadioButton, RadioGroup, Select, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import { ViewFilterRules } from "./ViewFilterRules.tsx";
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

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts.
const focusOnMount = (element: HTMLElement | null) => element?.focus();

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
        setProblem("The tiles, filters and people couldn't be loaded. Close this panel and try again.");
      }
    }).catch(() => current && setProblem("The tiles, filters and people couldn't be loaded. Close this panel and try again."));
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
        onChanged(0, "Applied");
      } else {
        setProblem(answer?.message ?? "Who can see this couldn't be changed. Try again.");
      }
      return;
    }
    const answer = await executeCommand<SaveViewResult, object>("SaveView",
      { viewId: edited?.id ?? 0, ...rest, ...(canManageAccess ? people : {}) }).catch(() => undefined);
    setBusy(null);
    if (answer?.viewId) {
      onChanged(answer.viewId, "View applied");
    } else {
      setProblem(answer?.message ?? "The view couldn't be changed. Try again.");
    }
  };

  const remove = async () => {
    setBusy("delete");
    setProblem(null);
    const answer = await executeCommand<ChangeResult, object>("RemoveView", { viewId: edited!.id }).catch(() => undefined);
    setBusy(null);
    if (answer?.saved) {
      onChanged(0, "View deleted");
    } else {
      setProblem(answer?.message ?? "The view couldn't be deleted. Try again.");
    }
  };

  const change = (part: Partial<Fields>) => setFields((current) => current && { ...current, ...part });

  /**
   * A group of checkboxes.
   * @param legend Its heading.
   * @param field The IDs it changes.
   * @param items What can be chosen.
   */
  const choices = (legend: string, field: "tileIds" | "roleIds" | "userIds", items: readonly { readonly id: number; readonly name: string }[]) => fields && items.length > 0 && (
    <div><fieldset className="rp-people">
      <legend>{legend}</legend>
      {items.map(({ id, name }) => (
        <Checkbox key={id} label={name} checked={fields[field].includes(id)}
          onChange={(_, checked) => change({ [field]: checked ? [...fields[field], id] : fields[field].filter((other) => other !== id) })} />
      ))}
    </fieldset></div>
  );

  const ready = fields !== null && tiles !== null && filters !== null && (!canManageAccess || people !== null) && busy === null;
  const places = views.length + (edited ? 0 : 1);
  return (
    <SidePanel
      headline={isWhole ? "Who can see the whole dashboard" : edited ? `View “${edited.name}”` : "New view"}
      size={SidePanelSize.Stackable}
      isVisible={open}
      tooltips={{ close: "Close" }}
      onClose={onClose}
      notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
      footer={
        <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
          {edited && !isWhole ? <Button label="Delete view" color={ButtonColor.Secondary} disabled={busy !== null} inProgress={busy === "delete"} onClick={() => void remove()} /> : <span />}
          <Button label="Apply" color={ButtonColor.Primary} disabled={!ready || (!isWhole && (!fields.name.trim() || fields.tileIds.length === 0 || Object.values(fields.filters).some((rule) => rule.values.length === 0)))} inProgress={busy === "save"} onClick={() => void save()} />
        </div>
      }
    >
      {open && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access">
          {fields && (
            <Stack spacing={Spacing.XL}>
              {!isWhole && <div><p>A view shows the tiles you choose, in an arrangement of its own.</p></div>}
              {!isWhole && <Input label="Name" markAsRequired value={fields.name} onChange={(event) => change({ name: event.target.value })} />}
              {!isWhole && tiles && choices("Tiles", "tileIds", tiles.map((tile) => ({ id: tile.id, name: tile.title })))}
              {!isWhole && filters && filters.length > 0 && (
                <ViewFilterRules filters={filters} rules={fields.filters} onChange={(rules) => change({ filters: rules })} />
              )}
              {people && (
                <RadioGroup name="rp-audience" label="Who can see this" value={String(fields.isRestricted)} onChange={(value) => change({ isRestricted: value === "true" })}>
                  <RadioButton value="false">Everyone with View</RadioButton>
                  <RadioButton value="true">Only these roles and users</RadioButton>
                </RadioGroup>
              )}
              {people && <div><p>{fields.isRestricted
                ? "Administrators always can, so they aren't listed under Users."
                : "Everyone with the View permission for Dashboards. If the dashboard belongs to a workspace, they need access to that workspace too."}</p></div>}
              {people && fields.isRestricted && choices("Roles", "roleIds", people.roles)}
              {people && fields.isRestricted && choices("Users", "userIds", people.users)}
              {people && fields.isRestricted && fields.roleIds.length + fields.userIds.length === 0 && <div><p>Without roles or users, only administrators can see this.</p></div>}
              {people && <div><p>Whoever can see this sees the data of its tiles, also without permission for marketing data or forms.</p></div>}
              {!canManageAccess && <div><p>You don't have permission to choose who can see this view. Someone with the Manage access permission can.{!edited && " Until then only administrators can."}</p></div>}
              {!isWhole && places > 1 && (
                <Select label="Order" value={String(fields.position)} explanationText="Someone listed on more than one view starts on the first of them."
                  onChange={(value) => value && change({ position: Number(value) })}>
                  {Array.from({ length: places }, (_, index) => (
                    <MenuItem key={index} primaryLabel={`${index + 1} of ${places}`} value={String(index)} selected={fields.position === index} />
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
