/** Columns of the dashboard grid; the server refuses a layout outside them. */
export const COLUMNS = 12;

/** Most rows a tile may span; the server refuses a taller one. */
export const MAX_HEIGHT = 24;

/** Where a tile sits on the grid, with the smallest size its data source or widget allows. All values are in grid cells. */
export interface Place {
  readonly id: number;
  readonly x: number;
  readonly y: number;
  readonly w: number;
  readonly h: number;
  readonly minW: number;
  readonly minH: number;
}

/** What one key press does to the focused tile: move or resize by one cell, cancel the unfinished keyboard change, or nothing. */
export type KeyAction = { readonly kind: "move" | "resize"; readonly dx: number; readonly dy: number } | { readonly kind: "cancel" } | null;

const STEPS: Record<string, readonly [number, number]> = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };

/**
 * Reads a key press on a tile's move handle: arrow keys move the tile, Shift+arrow keys resize it, Escape cancels.
 * @param key The KeyboardEvent key.
 * @param shift Whether Shift was held.
 * @returns The action, or null for any other key.
 */
export const keyAction = (key: string, shift: boolean): KeyAction => {
  if (key === "Escape") {
    return { kind: "cancel" };
  }
  const step = STEPS[key];
  return step ? { kind: shift ? "resize" : "move", dx: step[0], dy: step[1] } : null;
};

/**
 * Whether two tiles cover a common cell.
 * @param a One tile.
 * @param b The other tile.
 * @returns True when they overlap.
 */
const overlaps = (a: Place, b: Place) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;

/**
 * Settles a layout after one tile was placed: that tile keeps its place, and every tile it now covers moves straight down until it
 * covers nothing, pushing the tiles below it in turn. Nothing moves up: there is no compaction.
 * @param layout The layout with the changed tile already at its new place.
 * @param fixedId The changed tile.
 * @returns A new layout without overlaps, in the input's order.
 */
export const pushDown = (layout: readonly Place[], fixedId: number): Place[] => {
  const settled = layout.filter((tile) => tile.id === fixedId);
  const rest = layout.filter((tile) => tile.id !== fixedId).sort((a, b) => a.y - b.y || a.x - b.x);
  for (const tile of rest) {
    let placed = tile;
    for (let hit = settled.find((other) => overlaps(other, placed)); hit; hit = settled.find((other) => overlaps(other, placed))) {
      placed = { ...placed, y: hit.y + hit.h };
    }
    settled.push(placed);
  }
  const byId = new Map(settled.map((tile) => [tile.id, tile]));
  return layout.map((tile) => byId.get(tile.id)!);
};

/**
 * Puts one tile at a new place or size, kept inside the grid and its minimum size, and pushes the tiles it lands on down.
 * @param layout The current layout.
 * @param id The tile.
 * @param to The wanted column, row, width and height.
 * @returns The settled layout, or null when the tile is unknown or the clamped place equals the current one.
 */
export const place = (layout: readonly Place[], id: number, to: Pick<Place, "x" | "y" | "w" | "h">): Place[] | null => {
  const tile = layout.find((item) => item.id === id);
  if (!tile) {
    return null;
  }
  const w = Math.min(Math.max(to.w, tile.minW, 1), COLUMNS);
  const h = Math.min(Math.max(to.h, tile.minH, 1), MAX_HEIGHT);
  const x = Math.min(Math.max(to.x, 0), COLUMNS - w);
  const y = Math.max(to.y, 0);
  if (x === tile.x && y === tile.y && w === tile.w && h === tile.h) {
    return null;
  }
  return pushDown(layout.map((item) => (item.id === id ? { ...item, x, y, w, h } : item)), id);
};

/**
 * Applies one arrow key to a tile: a move shifts it one cell, a resize grows or shrinks its width or height by one cell.
 * @param layout The current layout.
 * @param id The focused tile.
 * @param action A move or resize action.
 * @returns The settled layout, or null when the tile can't go further that way.
 */
export const step = (layout: readonly Place[], id: number, action: { readonly kind: "move" | "resize"; readonly dx: number; readonly dy: number }) => {
  const tile = layout.find((item) => item.id === id);
  if (!tile) {
    return null;
  }
  return action.kind === "move"
    ? place(layout, id, { x: tile.x + action.dx, y: tile.y + action.dy, w: tile.w, h: tile.h })
    : // A resize keeps the tile's left edge, so its width stops at the grid's right edge.
      place(layout, id, { x: tile.x, y: tile.y, w: Math.min(tile.w + action.dx, COLUMNS - tile.x), h: tile.h + action.dy });
};

/**
 * Whether two layouts put every tile at the same place and size.
 * @param a One layout.
 * @param b The other layout.
 * @returns True when nothing differs.
 */
export const sameLayout = (a: readonly Place[], b: readonly Place[]) =>
  a.length === b.length && a.every((tile) => b.some((other) => other.id === tile.id && other.x === tile.x && other.y === tile.y && other.w === tile.w && other.h === tile.h));

/**
 * The tiles in reading order: by row, then by column. The narrow layout stacks them in this order.
 * @param layout The layout.
 * @returns A new array in reading order.
 */
export const readingOrder = <T extends Pick<Place, "x" | "y">>(layout: readonly T[]) => [...layout].sort((a, b) => a.y - b.y || a.x - b.x);

/**
 * The live region text after a tile moved; columns and rows count from 1.
 * @param title The tile's title.
 * @param tile Its new place.
 * @returns The announcement.
 */
export const movedText = (title: string, tile: Place) => `Moved ${title} to column ${tile.x + 1}, row ${tile.y + 1}`;

/**
 * The live region text after a tile was resized.
 * @param title The tile's title.
 * @param tile Its new size.
 * @returns The announcement.
 */
export const resizedText = (title: string, tile: Place) =>
  `Resized ${title} to ${tile.w} ${tile.w === 1 ? "column" : "columns"}, ${tile.h} ${tile.h === 1 ? "row" : "rows"}`;

/**
 * The live region text after Escape put a tile back where the keyboard change started.
 * @param title The tile's title.
 * @returns The announcement.
 */
export const canceledText = (title: string) => `Canceled the change to ${title}`;
