import { useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Button, ButtonColor, Inline, MenuItem, NotificationBarAlert, Select, SidePanel, SidePanelSize, Spacing, Spinner, Stack } from "@kentico/xperience-admin-components";
import { FilterSelects } from "./FiltersPanel.tsx";
import type { ChangeResult, DashboardFilter, SubscriptionChoice, SubscriptionResult } from "./types.ts";

interface EmailPanelProps {
  readonly filters: readonly DashboardFilter[];
  /** The filter values chosen on the dashboard; a new subscription starts with them. */
  readonly chosen: Readonly<Record<string, string>>;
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

// Module-level so the callback ref is stable: it focuses the panel content once, when it mounts.
const focusOnMount = (element: HTMLElement | null) => element?.focus();

/** The Email me button and its side panel, where the signed-in user gets this dashboard by email, changes when, or stops it. */
export const EmailPanel = ({ filters, chosen }: EmailPanelProps) => {
  const { executeCommand } = usePageCommandProvider();
  const [open, setOpen] = useState(false);
  const [stored, setStored] = useState<SubscriptionResult | null>(null);
  const [draft, setDraft] = useState<SubscriptionChoice | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  /** Opens the panel with the user's subscription, or with a weekly email of what the dashboard shows now. */
  const show = async () => {
    setOpen(true);
    setStored(null);
    setDraft(null);
    setProblem(null);
    const answer = await executeCommand<SubscriptionResult>("GetSubscription").catch(() => undefined);
    if (!answer) {
      setProblem("Your email settings couldn't be loaded. Close this panel and try again.");
      return;
    }
    setStored(answer);
    setDraft(answer.saved ?? { frequency: "Weekly", weekday: 1, hour: 8, filters: chosen });
  };

  /**
   * Runs one of the panel's commands and shows why it was refused.
   * @param command The command's name.
   * @param close Whether the panel closes when it is done.
   */
  const run = async (command: string, close: boolean) => {
    setBusy(command);
    setProblem(null);
    const answer = await executeCommand<ChangeResult, object>(command, draft ?? {}).catch(() => undefined);
    setBusy(null);
    if (!answer?.saved) {
      setProblem(answer?.message ?? "That didn't work. Try again.");
    } else if (close) {
      setOpen(false);
    }
  };

  const change = (part: Partial<SubscriptionChoice>) => draft && setDraft({ ...draft, ...part });
  const ready = draft !== null && !!stored?.email && busy === null;
  return (
    <>
      <Button label="Email me" icon="xp-message" color={ButtonColor.Secondary} aria-expanded={open} onClick={() => void show()} />
      <SidePanel
        headline="Email me this dashboard"
        size={SidePanelSize.Stackable}
        isVisible={open}
        tooltips={{ close: "Close" }}
        onClose={() => setOpen(false)}
        notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
        footer={
          <div style={{ display: "flex", justifyContent: "space-between", width: "100%" }}>
            {/* Stays usable without an address, so an old subscription can always be ended. */}
            {stored?.saved ? <Button label="Stop emails" color={ButtonColor.Secondary} disabled={busy !== null} inProgress={busy === "StopSubscription"} onClick={() => void run("StopSubscription", true)} /> : <span />}
            <Inline spacingX={Spacing.S}>
              <Button label="Send one now" color={ButtonColor.Secondary} disabled={!ready} inProgress={busy === "SendReportNow"} onClick={() => void run("SendReportNow", false)} />
              <Button label="Save" color={ButtonColor.Primary} disabled={!ready} inProgress={busy === "SaveSubscription"} onClick={() => void run("SaveSubscription", true)} />
            </Inline>
          </div>
        }
      >
        {open && (
          <div ref={focusOnMount} tabIndex={-1} className="rp-access">
            {!draft || !stored ? !problem && <Spinner /> : (
              <Stack spacing={Spacing.XL}>
                <p>
                  {stored.email
                    ? <>Goes to {stored.email}, with what you are allowed to see. Lists of single records stay out of the email.</>
                    : "Your user has no email address. Ask an administrator to add one."}
                </p>
                <Select label="How often" value={draft.frequency} explanationText={FREQUENCIES.find((item) => item.value === draft.frequency)?.covers}
                  onChange={(value) => value && change({ frequency: value })}>
                  {FREQUENCIES.map((item) => <MenuItem key={item.value} primaryLabel={item.label} value={item.value} selected={draft.frequency === item.value} />)}
                </Select>
                {draft.frequency === "Weekly" && (
                  <Select label="Day" value={String(draft.weekday)} onChange={(value) => value && change({ weekday: Number(value) })}>
                    {WEEKDAYS.map((name, day) => <MenuItem key={day} primaryLabel={name} value={String(day)} selected={draft.weekday === day} />)}
                  </Select>
                )}
                <Select label="Time" value={String(draft.hour)} explanationText={`Server time, where it is now ${stored.serverTime}.`}
                  onChange={(value) => value && change({ hour: Number(value) })}>
                  {HOURS.map((name, hour) => <MenuItem key={hour} primaryLabel={name} value={String(hour)} selected={draft.hour === hour} />)}
                </Select>
                <FilterSelects filters={filters} values={draft.filters} onChange={(values) => change({ filters: values })} />
              </Stack>
            )}
          </div>
        )}
      </SidePanel>
    </>
  );
};
