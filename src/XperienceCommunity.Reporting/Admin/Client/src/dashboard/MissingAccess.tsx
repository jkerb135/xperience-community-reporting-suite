import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, NotificationBarWarning, SidePanel, SidePanelSize } from "@kentico/xperience-admin-components";
import type { DashboardTile, DashboardView, MissingAccessResult } from "./types.ts";

interface MissingAccessProps {
  /** The dashboard's tiles; the warning is worked out again when one is added, removed or saved. */
  readonly tiles: readonly DashboardTile[];
  /** The dashboard's views; someone who can only see a view misses only what is in it. */
  readonly views: readonly DashboardView[];
  /** The whole dashboard, with who can see it. */
  readonly whole: DashboardView | null;
  /** Whether the tiles are those of the user's unsaved changes. */
  readonly draft: boolean;
}

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts.
const focusOnMount = (element: HTMLElement | null) => element?.focus();

/**
 * The editors' warning that some people can't see all tiles, with a side panel that lists who is missing what. Shows nothing while
 * everyone sees everything, and no button when the editor may not know the names.
 */
export const MissingAccess = ({ tiles, views, whole, draft }: MissingAccessProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [result, setResult] = useState<MissingAccessResult | null>(null);
  const [open, setOpen] = useState(false);
  const version = tiles.map((tile) => `${tile.id}:${tile.lastModified}`).sort().join() + JSON.stringify([views, whole]);

  useEffect(() => {
    let current = true;
    void executeCommand<MissingAccessResult, object>("ListMissingAccess", { draft }).catch(() => undefined).then((answer) => current && setResult(answer ?? null));
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [version]);

  if (!result?.userCount) {
    return null;
  }
  const { userCount, users } = result;
  return (
    <>
      <NotificationBarWarning
        actions={users && <span className="rp-access-open"><Button label="View users" size={ButtonSize.S} color={ButtonColor.Quinary} onClick={() => setOpen(true)} /></span>}
      >
        Some tiles are hidden from {userCount === 1 ? "1 user" : `${userCount} users`} who can open this dashboard, because these tiles need a permission they don't have.
        {!users && " Someone who can open the Users application can see who."}
      </NotificationBarWarning>
      {users && (
        <SidePanel headline="Users who don't see every tile" size={SidePanelSize.Stackable} isVisible={open} tooltips={{ close: "Close" }} onClose={() => setOpen(false)}>
          {open && (
            <div ref={focusOnMount} tabIndex={-1} className="rp-access">
              <p>These users can see the dashboard or a view of it, but the tiles below need a permission they don't have, so the tiles are hidden from them. An administrator can grant the missing permissions in Role management.</p>
              {users.map((user, index) => (
                <section key={index} aria-labelledby={`rp-access-${index}`}>
                  <h3 id={`rp-access-${index}`}>{user.name}</h3>
                  <ul>
                    {user.tiles.map((tile, position) => (
                      <li key={position}><b>{tile.title}</b><span>Missing: {tile.missing}</span></li>
                    ))}
                  </ul>
                </section>
              ))}
            </div>
          )}
        </SidePanel>
      )}
    </>
  );
};
