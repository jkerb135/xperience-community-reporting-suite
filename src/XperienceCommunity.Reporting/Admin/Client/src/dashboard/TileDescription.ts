import { createElement } from "react";

/**
 * The text under a tile's title, as plain text cut after two lines; hovering shows all of it.
 * @param id The element's id, for the tile's aria-describedby.
 * @param text The description.
 */
export const TileDescription = ({ id, text }: { readonly id: string; readonly text: string }) =>
  createElement("p", { id, className: "rp-tdesc", title: text }, text);
