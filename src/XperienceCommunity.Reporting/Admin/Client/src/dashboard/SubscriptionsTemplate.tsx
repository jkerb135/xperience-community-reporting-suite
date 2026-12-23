import { useRef, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, ButtonSize, NotificationBarAlert, NotificationBarWarning } from "@kentico/xperience-admin-components";
import { filterTexts } from "./range.ts";
import { STYLES } from "./styles.ts";
import { scheduleText, SubscriptionPanel } from "./SubscriptionPanel.tsx";
import { text } from "./texts.ts";
import type { SubscriptionList, SubscriptionRow } from "./types.ts";

/** What the server passes to the Subscriptions template. */
interface SubscriptionsProperties {
  readonly list: SubscriptionList;
}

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
        <h1 ref={heading} tabIndex={-1}>{text("subscriptions.headline")}</h1>
        {canAdd && <Button label={text("subscriptions.add")} icon="xp-plus" color={ButtonColor.Primary} onClick={() => show(null)} />}
      </div>
      {!isOn && <NotificationBarWarning>{text("subscriptions.off")}</NotificationBarWarning>}
      {stale && <NotificationBarAlert>{text("subscriptions.stale")}</NotificationBarAlert>}
      {rows.length === 0 ? (
        <div className="rp-empty">
          <strong>{canManage ? text("subscriptions.nobody") : text("subscriptions.notyou")}</strong>
        </div>
      ) : (
        <div className="rp-subs">
          <table className="rp-dt">
            <caption className="rp-sr">{text("subscriptions.caption")}</caption>
            <thead>
              <tr>
                <th scope="col">{text("subscriptions.recipient")}</th>
                <th scope="col">{text("subscriptions.howoften")}</th>
                <th scope="col">{text("subscriptions.filters")}</th>
                <th scope="col">{text("subscriptions.addedby")}</th>
                <th scope="col"><span className="rp-sr">{text("subscriptions.actions")}</span></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.userId}>
                  <td>
                    {row.isMe ? text("subscriptions.nameyou", { name: row.name }) : row.name}
                    {row.problem && <span className="rp-subs-problem">{text("subscriptions.problem", { reason: row.problem })}</span>}
                  </td>
                  <td>{scheduleText(row)}</td>
                  <td>{filterTexts(row.filters, list.filters).join("; ") || text("subscriptions.nofilters")}</td>
                  <td>{row.addedBy ?? (row.isMe ? text("subscriptions.you") : row.name)}</td>
                  <td className="rp-n">
                    <Button label={text("subscriptions.change")} size={ButtonSize.S} color={ButtonColor.Secondary} aria-label={text("subscriptions.change.label", { name: row.name })} onClick={() => show(row)} />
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
