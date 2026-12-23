import { useId, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { Icon } from "@kentico/xperience-admin-components";
import { spotBelow, type Spot } from "./links.ts";
import { text } from "./texts.ts";

interface FilterNoteProps {
  /** What the tile doesn't follow or always uses, one line each; at least one. */
  readonly lines: readonly string[];
  /** How many filters in use the tile doesn't apply; the icon says so when there are any. */
  readonly ignored: number;
}

/** The icon with its label, without a button; what the title row shows while the tile's bar has the button. */
export const FilterNoteLabel = ({ ignored }: Pick<FilterNoteProps, "ignored">) => (
  <><Icon name="xp-i-circle" />{ignored > 0 && <span>{text("tile.ignored", { count: ignored })}</span>}</>
);

/** An icon that lists what a tile doesn't filter by, on hover, focus, click and tap. The list stays while the pointer is over it, and Escape closes it. */
export const FilterNote = ({ lines, ignored }: FilterNoteProps) => {
  const button = useRef<HTMLButtonElement>(null);
  const [at, setAt] = useState<Spot | null>(null);
  const id = useId();

  const open = () => setAt({ x: button.current!.getBoundingClientRect().right, y: spotBelow(button.current).y });
  return (
    <span className="rp-note" onMouseEnter={open}
      // A list opened with the keyboard or a click stays until the focus leaves.
      onMouseLeave={() => document.activeElement !== button.current && setAt(null)}
      onKeyDown={(event) => {
        if (event.key === "Escape" && at) {
          event.stopPropagation();
          setAt(null);
        }
      }}>
      <button ref={button} type="button" className="rp-note-button" aria-label={ignored > 0 ? undefined : text("tile.filterinfo")} aria-describedby={id}
        onFocus={open} onBlur={() => setAt(null)} onClick={open}>
        <FilterNoteLabel ignored={ignored} />
      </button>
      {/* Read out with the button, also while the list is closed. */}
      <span id={id} hidden>{lines.join(". ")}</span>
      {at && createPortal(
        // Drawn outside the tile, which cuts off what reaches past its edge.
        <div className="rp-note-list" aria-hidden="true" style={{ right: Math.max(8, document.documentElement.clientWidth - at.x), top: at.y }}>
          <ul>{lines.map((line) => <li key={line}>{line}</li>)}</ul>
        </div>,
        document.querySelector(".rp-page")!,
      )}
    </span>
  );
};
