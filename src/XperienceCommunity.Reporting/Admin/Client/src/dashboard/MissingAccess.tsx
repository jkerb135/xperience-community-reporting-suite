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

/** One kind of missing access, with the people it is about. */
interface AccessIssue {
  readonly people: MissingAccessPeople;
  /** What the warning says about it. */
  readonly warning: string;
  /** Its heading in the side panel. */
  readonly headline: string;
  /** What the side panel says above its people. */
  readonly explanation: string;
}

/**
 * The editors' warning that some people can't see all tiles, or see totals of data they can't view: one bar for all issues, with a side panel that lists each person's tiles.
 * Shows nothing while nobody misses access, and no button when the editor may not know the names.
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

  const issues = result ? issuesOf(result) : [];
  if (!issues.length) {
    return null;
  }
  const namesKnown = issues.some((issue) => issue.people.users);
  return (
    <>
      <NotificationBarWarning
        actions={namesKnown && <span className="rp-bar-actions"><Button label={text("access.viewissues")} size={ButtonSize.S} color={ButtonColor.Secondary} onClick={() => setOpen(true)} /></span>}
      >
        <ul className="rp-issues">
          {issues.map((issue) => <li key={issue.headline}>{issue.warning}</li>)}
          {!namesKnown && <li>{text("access.whocansee")}</li>}
        </ul>
      </NotificationBarWarning>
      {namesKnown && (
        <SidePanel headline={text("access.issues")} size={SidePanelSize.Stackable} isVisible={open} tooltips={{ close: text("common.close") }} onClose={() => setOpen(false)}>
          {open && (
            <div ref={focusOnMount} tabIndex={-1} className="rp-access">
              {issues.map((issue) => <IssueDetails key={issue.headline} issue={issue} />)}
            </div>
          )}
        </SidePanel>
      )}
    </>
  );
};

/** Returns the kinds of missing access that concern someone, in the order to show them. */
const issuesOf = ({ hiddenTiles, totals }: MissingAccessResult): readonly AccessIssue[] => [
  {
    people: hiddenTiles,
    warning: text("access.warning", { count: hiddenTiles.userCount }),
    headline: text("access.headline"),
    explanation: text("access.explanation"),
  },
  {
    people: totals,
    warning: text("access.totals.warning", { count: totals.userCount }),
    headline: text("access.totals.headline"),
    explanation: text("access.totals.explanation"),
  },
].filter((issue) => issue.people.userCount > 0);

/** One issue in the side panel: what it means, and the tiles it concerns for each person. */
const IssueDetails = ({ issue: { people, headline, explanation } }: { readonly issue: AccessIssue }) => {
  const id = useId();
  return (
    <section aria-labelledby={id} className="rp-access-issue">
      <h3 id={id}>{headline}</h3>
      <p>{explanation}</p>
      {people.users?.map((user, index) => (
        <section key={index} aria-labelledby={`${id}-${index}`}>
          <h4 id={`${id}-${index}`}>{user.name}</h4>
          <ul>
            {user.tiles.map((tile, position) => (
              <li key={position}><b>{tile.title}</b>{tile.missing && <span>{text("access.missing", { permission: tile.missing })}</span>}</li>
            ))}
          </ul>
        </section>
      ))}
    </section>
  );
};
