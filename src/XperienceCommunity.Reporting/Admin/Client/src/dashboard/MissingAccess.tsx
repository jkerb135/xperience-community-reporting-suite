import { useEffect, useId, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, NotificationBarWarning, SidePanel, SidePanelSize } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
import { text } from "./texts.ts";
import type { DashboardTile, DashboardView, MissingAccessPeople, MissingAccessResult } from "./types.ts";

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

/** The editors' warnings that some people can't see all tiles, and that some see totals of data they can't view. Shows nothing while nobody misses access. */
export const MissingAccess = ({ tiles, views, whole, draft }: MissingAccessProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [result, setResult] = useState<MissingAccessResult | null>(null);
  const version = tiles.map((tile) => `${tile.id}:${tile.version}`).sort().join() + JSON.stringify([views, whole]);

  useEffect(() => {
    let current = true;
    void executeCommand<MissingAccessResult, object>("ListMissingAccess", { draft }).catch(() => undefined).then((answer) => current && setResult(answer ?? null));
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [version]);

  return result && (
    <>
      <AccessWarning
        people={result.hiddenTiles}
        warning={text("access.warning", { count: result.hiddenTiles.userCount })}
        headline={text("access.headline")}
        explanation={text("access.explanation")}
      />
      <AccessWarning
        people={result.totals}
        warning={text("access.totals.warning", { count: result.totals.userCount })}
        headline={text("access.totals.headline")}
        explanation={text("access.totals.explanation")}
      />
    </>
  );
};

interface AccessWarningProps {
  /** The people it is about. */
  readonly people: MissingAccessPeople;
  /** What the warning says. */
  readonly warning: string;
  /** The side panel's headline. */
  readonly headline: string;
  /** What the side panel says above the list. */
  readonly explanation: string;
}

/** One warning, with a side panel that lists each person's tiles. Shows nothing without people, and no button when the editor may not know the names. */
const AccessWarning = ({ people: { userCount, users }, warning, headline, explanation }: AccessWarningProps) => {
  const [open, setOpen] = useState(false);
  const id = useId();
  if (!userCount) {
    return null;
  }
  return (
    <>
      <NotificationBarWarning
        actions={users && <span className="rp-access-open"><Button label={text("access.viewusers")} size={ButtonSize.S} color={ButtonColor.Quinary} onClick={() => setOpen(true)} /></span>}
      >
        {warning}
        {!users && ` ${text("access.whocansee")}`}
      </NotificationBarWarning>
      {users && (
        <SidePanel headline={headline} size={SidePanelSize.Stackable} isVisible={open} tooltips={{ close: text("common.close") }} onClose={() => setOpen(false)}>
          {open && (
            <div ref={focusOnMount} tabIndex={-1} className="rp-access">
              <p>{explanation}</p>
              {users.map((user, index) => (
                <section key={index} aria-labelledby={`${id}-${index}`}>
                  <h3 id={`${id}-${index}`}>{user.name}</h3>
                  <ul>
                    {user.tiles.map((tile, position) => (
                      <li key={position}><b>{tile.title}</b>{tile.missing && <span>{text("access.missing", { permission: tile.missing })}</span>}</li>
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
