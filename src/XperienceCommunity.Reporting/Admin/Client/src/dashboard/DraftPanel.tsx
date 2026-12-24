import { type ReactNode, useEffect, useState } from "react";
import { Button, ButtonColor, Inline, NotificationBarAlert, SidePanel, SidePanelSize, Spacing, Spinner } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
import { text } from "./texts.ts";

interface DraftPanelProps<T> {
  readonly isOpen: boolean;
  readonly headline: string;
  /** Says what the panel is for. */
  readonly explanation: string;
  /** Reads what the panel changes; undefined when it can't be read. */
  readonly onLoad: () => Promise<T | undefined>;
  /** Shown when it can't be read. */
  readonly loadFailed: string;
  /** Whether it can be stored as it is; by default always. */
  readonly isComplete?: (value: T) => boolean;
  /** Stores it in the user's draft. Gives why it was refused, or null once the page shows it. */
  readonly onApply: (value: T) => Promise<string | null>;
  readonly onClose: () => void;
  /** Draws the fields. */
  readonly children: (value: T, change: (value: T) => void) => ReactNode;
}

/** A side panel of edit mode that reads something on opening and stores it in the user's draft with Apply. A refusal shows in it, and it stays open. */
export const DraftPanel = <T,>({ isOpen, headline, explanation, onLoad, loadFailed, isComplete, onApply, onClose, children }: DraftPanelProps<T>) => {
  const [value, setValue] = useState<T | null>(null);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);

  // Only on opening, so nothing chosen is overwritten.
  useEffect(() => {
    setValue(null);
    setProblem(null);
    if (!isOpen) {
      return undefined;
    }
    let current = true;
    void onLoad().then((read) => {
      if (!current) {
        return;
      }
      if (read === undefined) {
        setProblem(loadFailed);
      } else {
        setValue(read);
      }
    });
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isOpen]);

  const apply = async () => {
    if (value === null) {
      return;
    }
    setBusy(true);
    setProblem(null);
    setProblem(await onApply(value));
    setBusy(false);
  };

  return (
    <SidePanel
      headline={headline}
      size={SidePanelSize.Stackable}
      isVisible={isOpen}
      tooltips={{ close: text("common.close") }}
      onClose={onClose}
      notificationBar={problem ? <NotificationBarAlert>{problem}</NotificationBarAlert> : undefined}
      footer={
        <div style={{ display: "flex", justifyContent: "flex-end", width: "100%" }}>
          <Inline spacingX={Spacing.S}>
            <Button label={text("common.cancel")} color={ButtonColor.Secondary} disabled={busy} onClick={onClose} />
            <Button label={text("common.apply")} color={ButtonColor.Primary} disabled={value === null || busy || isComplete?.(value) === false} inProgress={busy} onClick={() => void apply()} />
          </Inline>
        </div>
      }
    >
      {isOpen && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access">
          <p>{explanation}</p>
          {value === null && !problem && <Spinner />}
          {value !== null && children(value, setValue)}
        </div>
      )}
    </SidePanel>
  );
};
