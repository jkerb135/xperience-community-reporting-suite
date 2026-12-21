import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, NotificationBarWarning, SidePanel, SidePanelSize } from "@kentico/xperience-admin-components";
import type { DashboardTile, MissingAccessResult } from "./types.ts";

interface MissingAccessProps {
  /** The dashboard's tiles; the warning is worked out again when one is added, removed or saved. */
  readonly tiles: readonly DashboardTile[];
}

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts.
const focusOnMount = (element: HTMLElement | null) => element?.focus();

/**
 * The editors' warning that some people can't see all tiles, with a side panel that lists who is missing what. Shows nothing while
 * everyone sees everything, and no button when the editor may not know the names.
 */
export const MissingAccess = ({ tiles }: MissingAccessProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [result, setResult] = useState<MissingAccessResult | null>(null);
  const [open, setOpen] = useState(false);
  const version = tiles.map((tile) => `${tile.id}:${tile.lastModified}`).sort().join();

  useEffect(() => {
    let current = true;
    void executeCommand<MissingAccessResult>("ListMissingAccess").catch(() => undefined).then((answer) => current && setResult(answer ?? null));
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [version]);

  if (!result?.userCount) {
    return null;
  }
  const { userCount, users, uncheckedTiles } = result;
  return (
    <>
      <NotificationBarWarning
        actions={users && <span className="rp-access-open"><Button label="View users" size={ButtonSize.S} color={ButtonColor.Quinary} onClick={() => setOpen(true)} /></span>}
      >
        {userCount === 1 ? "1 user doesn't" : `${userCount} users don't`} have permission to see all tiles on this dashboard.
        {!users && " Someone who can open the Users application can see who."}
      </NotificationBarWarning>
      {users && (
        <SidePanel headline="Users without access" size={SidePanelSize.Stackable} isVisible={open} tooltips={{ close: "Close" }} onClose={() => setOpen(false)}>
          {open && (
            <div ref={focusOnMount} tabIndex={-1} className="rp-access">
              <p>These users can open the dashboard, but some tiles show them “You don't have permission to see this report.” An administrator can grant the missing permissions in Role management.</p>
              {users.map((user, index) => (
                <section key={index} aria-labelledby={`rp-access-${index}`}>
                  <h3 id={`rp-access-${index}`}>{user.name}</h3>
                  <ul>
                    {user.tiles.map((tile, position) => (
                      <li key={position}><b>{tile.title}</b><span>Missing: {tile.missing.join(" and ")}</span></li>
                    ))}
                  </ul>
                </section>
              ))}
              {uncheckedTiles.length > 0 && <p>Workspace access couldn't be checked for: {uncheckedTiles.join(", ")}.</p>}
            </div>
          )}
        </SidePanel>
      )}
    </>
  );
};
