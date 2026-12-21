import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Checkbox, Input, MenuItem, NotificationBarAlert, Select, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import type { ChangeResult, DashboardTile, DashboardView, SaveViewResult, ViewPeople } from "./types.ts";

interface ViewPanelProps {
  /** The view to change; null adds one, undefined closes the panel. */
  readonly edited: DashboardView | null | undefined;
  /** Every view, in its order. */
  readonly views: readonly DashboardView[];
  /** Whether only the people of the views can open the dashboard, which opens the tiles of their views to them. */
  readonly viewsOnly: boolean;
  /** Whether the user can choose who a view is for. */
  readonly canManageAccess: boolean;
  readonly onClose: () => void;
  /** Called after the view was stored in the user's draft, with its ID; 0 when it was deleted. */
  readonly onChanged: (viewId: number) => void;
}

/** What the panel's fields hold. */
interface Fields {
  readonly name: string;
  readonly tileIds: readonly number[];
  readonly roleIds: readonly number[];
  readonly userIds: readonly number[];
  readonly position: number;
}

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts.
const focusOnMount = (element: HTMLElement | null) => element?.focus();

/** The side panel where a view is added, changed or deleted: its name, its tiles and who it is for. Everything goes to the user's draft. */
export const ViewPanel = ({ edited, views, viewsOnly, canManageAccess, onClose, onChanged }: ViewPanelProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [fields, setFields] = useState<Fields | null>(null);
  const [tiles, setTiles] = useState<readonly DashboardTile[] | null>(null);
  const [people, setPeople] = useState<ViewPeople | null>(null);
  const [busy, setBusy] = useState<"save" | "delete" | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const open = edited !== undefined;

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
      name: edited?.name ?? "", tileIds: edited?.tileIds ?? [], roleIds: edited?.roleIds ?? [], userIds: edited?.userIds ?? [],
      position: edited ? views.findIndex((view) => view.id === edited.id) : views.length,
    });
    let current = true;
    void Promise.all([
      executeCommand<{ tiles: readonly DashboardTile[] }, object>("ListTiles", { draft: true, viewId: 0 }),
      canManageAccess ? executeCommand<ViewPeople>("ListViewPeople") : undefined,
    ]).then(([list, found]) => {
      if (!current) {
        return;
      }
      setTiles(list?.tiles ?? null);
      setPeople(found ?? null);
      if (!list || (canManageAccess && !found)) {
        setProblem("The tiles and people couldn't be loaded. Close this panel and try again.");
      }
    }).catch(() => current && setProblem("The tiles and people couldn't be loaded. Close this panel and try again."));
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
    const { roleIds, userIds, ...rest } = fields;
    const answer = await executeCommand<SaveViewResult, object>("SaveView",
      { viewId: edited?.id ?? 0, ...rest, ...(canManageAccess ? { roleIds, userIds } : {}) }).catch(() => undefined);
    setBusy(null);
    if (answer?.viewId) {
      onChanged(answer.viewId);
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
      onChanged(0);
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

  const ready = fields !== null && tiles !== null && (!canManageAccess || people !== null) && busy === null;
  const places = views.length + (edited ? 0 : 1);
  return (
    <SidePanel
      headline={edited ? `View “${edited.name}”` : "New view"}
      size={SidePanelSize.Stackable}
      isVisible={open}
      tooltips={{ close: "Close" }}
      onClose={onClose}
      notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
      footer={
        <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
          {edited ? <Button label="Delete view" color={ButtonColor.Secondary} disabled={busy !== null} inProgress={busy === "delete"} onClick={() => void remove()} /> : <span />}
          <Button label="Apply" color={ButtonColor.Primary} disabled={!ready || !fields.name.trim() || fields.tileIds.length === 0} inProgress={busy === "save"} onClick={() => void save()} />
        </div>
      }
    >
      {open && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access">
          {fields && (
            <Stack spacing={Spacing.XL}>
              <div><p>A view shows some people only the tiles you choose, in an arrangement of its own. {viewsOnly ? "Someone in no view can't open this dashboard." : "Someone in no view sees the whole dashboard."}</p></div>
              <Input label="Name" markAsRequired value={fields.name} onChange={(event) => change({ name: event.target.value })} />
              {tiles && choices("Tiles", "tileIds", tiles.map((tile) => ({ id: tile.id, name: tile.title })))}
              {people && choices("Roles", "roleIds", people.roles)}
              {people && choices("Users", "userIds", people.users)}
              {people && <div><p>{viewsOnly
                ? "These people see the view's tiles even without permission to see their data. You can only share tiles whose data you can see yourself. Administrators can open every dashboard, so they aren't listed under Users."
                : "People who can edit this dashboard always see all of it, so they aren't listed under Users."}</p></div>}
              {!canManageAccess && <div><p>You don't have permission to choose who this view is for. Someone with the Manage access permission can.</p></div>}
              {canManageAccess && fields.roleIds.length + fields.userIds.length === 0 && (
                <div><p>Without roles or users, only {viewsOnly ? "administrators" : "people who can edit this dashboard"} can open this view.</p></div>
              )}
              {places > 1 && (
                <Select label="Order" value={String(fields.position)} explanationText="Someone in more than one view starts on the first of them."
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
