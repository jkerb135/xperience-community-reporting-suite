import { useRef, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, NotificationBarAlert, NotificationBarWarning } from "@kentico/xperience-admin-components";
import { STYLES } from "./styles.ts";
import { scheduleText, SubscriptionPanel } from "./SubscriptionPanel.tsx";
import type { DashboardFilter, SubscriptionList, SubscriptionRow } from "./types.ts";

/** What the server passes to the Subscriptions template. */
interface SubscriptionsProperties {
  readonly list: SubscriptionList;
}

/**
 * Names the chosen filter values.
 * @param values The chosen values by filter identifier.
 * @param filters The filters the dashboard offers; a value for any other, such as a hidden one, isn't used and isn't named.
 * @returns "Channel: Web, Country: France", or "None". A value that no longer exists shows as stored.
 */
const filterText = (values: SubscriptionRow["filters"], filters: readonly DashboardFilter[]) =>
  filters.filter((filter) => values[filter.identifier])
    .map((filter) => `${filter.displayName}: ${filter.options.find((option) => option.value === values[filter.identifier])?.label ?? values[filter.identifier]}`)
    .join(", ") || "None";

/** The Subscriptions page of a dashboard: who gets it by email, and the panel that adds, changes and ends a subscription. */
export const SubscriptionsTemplate = (props: SubscriptionsProperties) => {
  const { executeCommand } = usePageCommandProvider();
  const [list, setList] = useState(props.list);
  // The subscription in the panel; null while adding one, undefined while the panel is closed.
  const [edited, setEdited] = useState<SubscriptionRow | null>();
  const [stale, setStale] = useState(false);
  const heading = useRef<HTMLHeadingElement>(null);
  const opener = useRef<Element | null>(null);

  /**
   * Opens the panel.
   * @param row The subscription to change; null adds one.
   */
  const show = (row: SubscriptionRow | null) => {
    opener.current = document.activeElement;
    setEdited(row);
  };

  /** Closes the panel and reads the list again, which someone else may have changed too. */
  const close = async () => {
    setEdited(undefined);
    const answer = await executeCommand<SubscriptionList>("ListSubscriptions").catch(() => undefined);
    setStale(!answer);
    if (answer) {
      setList(answer);
    }
    // After the list is drawn: the button that opened the panel is gone when its subscription was ended.
    setTimeout(() => (opener.current instanceof HTMLElement && opener.current.isConnected ? opener.current : heading.current)?.focus());
  };

  const { rows, isOn, canManage } = list;
  const canAdd = isOn && (canManage || rows.length === 0);
  return (
    <div className="rp-page">
      <style>{STYLES}</style>
      <div className="rp-head">
        <h1 ref={heading} tabIndex={-1}>Subscriptions</h1>
        {canAdd && <Button label="Add subscription" icon="xp-plus" color={ButtonColor.Primary} onClick={() => show(null)} />}
      </div>
      {!isOn && <NotificationBarWarning>This site doesn't send dashboards by email at the moment.</NotificationBarWarning>}
      {stale && <NotificationBarAlert>The list couldn't be read again. Reload the page to see the current subscriptions.</NotificationBarAlert>}
      {rows.length === 0 ? (
        <div className="rp-empty">
          <strong>{canManage ? "Nobody gets this dashboard by email." : "You don't get this dashboard by email."}</strong>
        </div>
      ) : (
        <div className="rp-subs">
          <table className="rp-dt">
            <caption className="rp-sr">Who gets this dashboard by email</caption>
            <thead>
              <tr>
                <th scope="col">Recipient</th>
                <th scope="col">How often</th>
                <th scope="col">Filters</th>
                <th scope="col">Added by</th>
                <th scope="col"><span className="rp-sr">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.userId}>
                  <td>
                    {row.name}{row.isMe && " (you)"}
                    {row.problem && <span className="rp-subs-problem">Gets no email: {row.problem}</span>}
                  </td>
                  <td>{scheduleText(row)}</td>
                  <td>{filterText(row.filters, list.filters)}</td>
                  <td>{row.addedBy ?? (row.isMe ? "You" : row.name)}</td>
                  <td className="rp-n">
                    <Button label="Change" size={ButtonSize.S} color={ButtonColor.Secondary} aria-label={`Change the subscription of ${row.name}`} onClick={() => show(row)} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <SubscriptionPanel list={list} edited={edited} onClose={() => void close()} />
    </div>
  );
};
