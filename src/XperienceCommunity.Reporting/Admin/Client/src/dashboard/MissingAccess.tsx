import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, NotificationBarWarning, SidePanel, SidePanelSize } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
import { text } from "./texts.ts";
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

/**
 * The editors' warning that some people can't see all tiles, with a side panel that lists who is missing what. Shows nothing while
 * everyone sees everything, and no button when the editor may not know the names.
 */
export const MissingAccess = ({ tiles, views, whole, draft }: MissingAccessProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [result, setResult] = useState<MissingAccessResult | null>(null);
  const [open, setOpen] = useState(false);
  const version = tiles.map((tile) => `${tile.id}:${tile.version}`).sort().join() + JSON.stringify([views, whole]);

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
        actions={users && <span className="rp-access-open"><Button label={text("access.viewusers")} size={ButtonSize.S} color={ButtonColor.Quinary} onClick={() => setOpen(true)} /></span>}
      >
        {text("access.warning", { count: userCount })}
        {!users && ` ${text("access.whocansee")}`}
      </NotificationBarWarning>
      {users && (
        <SidePanel headline={text("access.headline")} size={SidePanelSize.Stackable} isVisible={open} tooltips={{ close: text("common.close") }} onClose={() => setOpen(false)}>
          {open && (
            <div ref={focusOnMount} tabIndex={-1} className="rp-access">
              <p>{text("access.explanation")}</p>
              {users.map((user, index) => (
                <section key={index} aria-labelledby={`rp-access-${index}`}>
                  <h3 id={`rp-access-${index}`}>{user.name}</h3>
                  <ul>
                    {user.tiles.map((tile, position) => (
                      <li key={position}><b>{tile.title}</b><span>{text("access.missing", { permission: tile.missing })}</span></li>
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
