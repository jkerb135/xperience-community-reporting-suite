import { useLayoutEffect, useRef, useState, type KeyboardEvent } from "react";
import type { Spot } from "./links.ts";

interface ItemMenuProps {
  /** Where the item was selected. */
  readonly at: Spot;
  /** The item's name, which names the menu. */
  readonly label: string;
  readonly actions: readonly { readonly label: string; readonly run: () => void }[];
  /** Closes the menu; the focus goes back to the item when the user left with the keyboard. */
  readonly onClose: (refocus: boolean) => void;
}

/**
 * The menu of a chart item that offers more than one thing. Kentico's drop-downs open from an element of their own, which a part of a drawn
 * chart isn't, so this one opens at a place in the window. Arrow keys move, Escape and Tab close.
 */
export const ItemMenu = ({ at, label, actions, onClose }: ItemMenuProps) => {
  const element = useRef<HTMLDivElement>(null);
  const [place, setPlace] = useState(at);

  // Keeps the menu inside the window, and starts on its first action.
  useLayoutEffect(() => {
    const box = element.current!.getBoundingClientRect();
    setPlace({ x: Math.max(8, Math.min(at.x, window.innerWidth - box.width - 8)), y: Math.max(8, Math.min(at.y, window.innerHeight - box.height - 8)) });
    element.current!.querySelector("button")?.focus({ preventScroll: true });
  }, [at]);

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === "Escape" || event.key === "Tab") {
      event.preventDefault();
      event.stopPropagation();
      onClose(true);
    } else if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      const items = [...event.currentTarget.querySelectorAll("button")];
      const next = items.indexOf(document.activeElement as HTMLButtonElement) + (event.key === "ArrowDown" ? 1 : -1);
      items[(next + items.length) % items.length].focus();
    }
  };

  return (
    <div ref={element} role="menu" tabIndex={-1} aria-label={label} className="rp-menu" style={{ left: place.x, top: place.y }} onKeyDown={onKeyDown}
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget)) {
          onClose(false);
        }
      }}>
      {actions.map((action) => <button key={action.label} type="button" role="menuitem" tabIndex={-1} onClick={action.run}>{action.label}</button>)}
    </div>
  );
};
