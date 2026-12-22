import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Checkbox, Inline, MenuItem, NotificationBarAlert, Select, SidePanel, SidePanelSize, Spacing, Stack } from "@kentico/xperience-admin-components";
import { FilterChoices } from "./FiltersPanel.tsx";
import type { ChangeResult, SubscriptionList, SubscriptionRequest, SubscriptionRow } from "./types.ts";

interface SubscriptionPanelProps {
  readonly list: SubscriptionList;
  /** The subscription to change; null adds one, undefined closes the panel. */
  readonly edited: SubscriptionRow | null | undefined;
  readonly onClose: () => void;
}

/** What each frequency sends, by its name on the server. */
const FREQUENCIES = [
  { value: "Daily", label: "Every day", covers: "Each email covers the day before." },
  { value: "Weekly", label: "Every week", covers: "Each email covers the 7 days before." },
  { value: "Monthly", label: "Every month, on the 1st", covers: "Each email covers the month before." },
] as const;

// Any week will do for the names; 4 January 2026 is a Sunday, which is 0 on the server.
const WEEKDAYS = Array.from({ length: 7 }, (_, day) => new Intl.DateTimeFormat(undefined, { weekday: "long", timeZone: "UTC" }).format(Date.UTC(2026, 0, 4 + day)));
const HOURS = Array.from({ length: 24 }, (_, hour) => new Intl.DateTimeFormat(undefined, { hour: "numeric", minute: "2-digit", timeZone: "UTC" }).format(Date.UTC(2026, 0, 4, hour)));

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts, without scrolling past its top.
const focusOnMount = (element: HTMLElement | null) => element?.focus({ preventScroll: true });

/**
 * Says when a subscription is sent.
 * @param row The subscription.
 * @returns For example "Every week, Monday, 8:00 AM".
 */
export const scheduleText = ({ frequency, weekday, hour }: SubscriptionRow) =>
  [FREQUENCIES.find((item) => item.value === frequency)?.label ?? frequency, ...(frequency === "Weekly" ? [WEEKDAYS[weekday]] : []), HOURS[hour]].join(", ");

/** The side panel where subscriptions to this dashboard are added, and one is changed or ended. */
export const SubscriptionPanel = ({ list, edited, onClose }: SubscriptionPanelProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [draft, setDraft] = useState<SubscriptionRequest | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const open = edited !== undefined;

  // Starts from the subscription, or from a weekly one. Only on opening, so a new list never overwrites what was typed.
  useEffect(() => {
    setProblem(null);
    if (edited) {
      setDraft({ isNew: false, recipients: [edited.userId], frequency: edited.frequency, weekday: edited.weekday, hour: edited.hour, filters: edited.filters });
    } else if (open) {
      setDraft({ isNew: true, recipients: list.canManage ? [] : [list.userId], frequency: "Weekly", weekday: 1, hour: 8, filters: {} });
    } else {
      setDraft(null);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [edited]);

  /**
   * Runs one of the panel's commands and shows why it was refused.
   * @param command The command's name.
   * @param values What it is sent.
   * @param close Whether the panel closes when it is done.
   */
  const run = async (command: string, values: object | null, close: boolean) => {
    setBusy(command);
    setProblem(null);
    const answer = await executeCommand<ChangeResult, object>(command, values ?? {}).catch(() => undefined);
    setBusy(null);
    if (!answer?.saved) {
      setProblem(answer?.message ?? "That didn't work. Try again.");
    } else if (close) {
      onClose();
    }
  };

  const change = (part: Partial<SubscriptionRequest>) => draft && setDraft({ ...draft, ...part });
  const ready = draft !== null && list.isOn && busy === null;
  const taken = new Set(list.rows.map((row) => row.userId));
  const offered = [...(list.email ? [{ userId: list.userId, name: "Me" }] : []), ...list.people].filter((person) => !taken.has(person.userId));
  return (
      <SidePanel
        headline={!edited ? "Add subscription" : edited.isMe ? "Your subscription" : `Subscription of ${edited.name}`}
        size={SidePanelSize.Stackable}
        isVisible={open}
        tooltips={{ close: "Close" }}
        onClose={onClose}
        notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
        footer={
          <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
            {/* Works even when nothing can be sent, so a subscription can always be ended. */}
            {edited ? <Button label="End subscription" color={ButtonColor.Secondary} disabled={busy !== null} inProgress={busy === "StopSubscription"} onClick={() => void run("StopSubscription", { userId: edited.userId }, true)} /> : <span />}
            <Inline spacingX={Spacing.S}>
              <Button label="Send me one now" color={ButtonColor.Secondary} disabled={!ready || !list.email} inProgress={busy === "SendReportNow"} onClick={() => void run("SendReportNow", draft, false)} />
              <Button label="Save" color={ButtonColor.Primary} disabled={!ready || draft.recipients.length === 0} inProgress={busy === "SaveSubscription"} onClick={() => void run("SaveSubscription", draft, true)} />
            </Inline>
          </div>
        }
      >
        {open && (
          <div ref={focusOnMount} tabIndex={-1} className="rp-access">
            {draft && (
              <Stack spacing={Spacing.XL}>
                <div><p>Everyone gets what they are allowed to see. Lists of single records stay out of the email.</p></div>
                {!edited && list.canManage && (
                  <div><fieldset className="rp-people">
                    <legend>Who gets it</legend>
                    {offered.length === 0 && <p>Everyone who can open this dashboard and has an email address already gets it.</p>}
                    {offered.map((person) => (
                      <Checkbox
                        key={person.userId}
                        label={person.name}
                        checked={draft.recipients.includes(person.userId)}
                        onChange={(_, checked) => change({ recipients: checked ? [...draft.recipients, person.userId] : draft.recipients.filter((id) => id !== person.userId) })}
                      />
                    ))}
                  </fieldset></div>
                )}
                {(edited ? edited.isMe : !list.canManage) && (
                  <div><p>{list.email ? <>Goes to {list.email}.</> : "Your user has no email address. Ask an administrator to add one."}</p></div>
                )}
                <Select label="How often" value={draft.frequency} explanationText={FREQUENCIES.find((item) => item.value === draft.frequency)?.covers}
                  onChange={(value) => value && change({ frequency: value })}>
                  {FREQUENCIES.map((item) => <MenuItem key={item.value} primaryLabel={item.label} value={item.value} selected={draft.frequency === item.value} />)}
                </Select>
                {draft.frequency === "Weekly" && (
                  <Select label="Day" value={String(draft.weekday)} onChange={(value) => value && change({ weekday: Number(value) })}>
                    {WEEKDAYS.map((name, day) => <MenuItem key={day} primaryLabel={name} value={String(day)} selected={draft.weekday === day} />)}
                  </Select>
                )}
                <Select label="Time" value={String(draft.hour)} explanationText={`Server time, where it is now ${list.serverTime}.`}
                  onChange={(value) => value && change({ hour: Number(value) })}>
                  {HOURS.map((name, hour) => <MenuItem key={hour} primaryLabel={name} value={String(hour)} selected={draft.hour === hour} />)}
                </Select>
                {list.filters.map((filter) => <FilterChoices key={filter.identifier} filter={filter} values={draft.filters} none="All, or what the reader's view opens with"
                  onChange={(values) => change({ filters: values })} />)}
              </Stack>
            )}
          </div>
        )}
      </SidePanel>
  );
};
