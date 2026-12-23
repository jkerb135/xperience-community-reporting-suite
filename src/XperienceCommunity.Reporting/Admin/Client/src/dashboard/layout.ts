import { text } from "./texts.ts";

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

/** A block of grid cells: column, row, width and height. */
export type Area = Pick<Place, "x" | "y" | "w" | "h">;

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
 * Whether two areas cover a common cell.
 * @param a One area.
 * @param b The other area.
 * @returns True when they overlap.
 */
const overlaps = (a: Area, b: Area) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;

/**
 * Fits a new tile into the free space around a cell: the largest free area that covers the cell, up to the wanted size, starting as
 * close to the cell as it can. Leaves every other tile where it is.
 * @param layout The current layout.
 * @param cell The cell the tile must cover.
 * @param size The wanted size and the least the tile allows.
 * @param rows The row the area must end above; none by default.
 * @returns The area, or null when the cell is taken or the space around it is too small.
 */
export const fitAround = (layout: readonly Area[], cell: Pick<Area, "x" | "y">, size: Pick<Place, "w" | "h" | "minW" | "minH">, rows = Infinity): Area | null => {
  let best: Area | null = null;
  const shift = (area: Area) => cell.x - area.x + cell.y - area.y;
  for (let w = Math.min(size.w, COLUMNS); w >= size.minW; w--) {
    for (let h = Math.min(size.h, MAX_HEIGHT); h >= size.minH; h--) {
      for (let x = Math.max(0, cell.x - w + 1); x <= Math.min(cell.x, COLUMNS - w); x++) {
        for (let y = Math.max(0, cell.y - h + 1); y <= Math.min(cell.y, rows - h); y++) {
          const area = { x, y, w, h };
          const better = !best || w * h > best.w * best.h || (w * h === best.w * best.h && shift(area) < shift(best));
          if (better && !layout.some((tile) => overlaps(tile, area))) {
            best = area;
          }
        }
      }
    }
  }
  return best;
};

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
export const place = (layout: readonly Place[], id: number, to: Area): Place[] | null => {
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
 * Moves tiles up over the rows that hidden tiles leave empty. Rows without any tile, and the space beside a shown tile, stay. The server
 * does the same for people who can't edit, because it doesn't tell them about hidden tiles.
 * @param shown The places of the tiles to show.
 * @param hidden The places of the hidden tiles.
 * @returns The places of the shown tiles, in the same order.
 */
export const closeRows = (shown: readonly Place[], hidden: readonly Area[]): Place[] => {
  const covers = (tiles: readonly Area[], row: number) => tiles.some((tile) => row >= tile.y && row < tile.y + tile.h);
  const last = Math.max(0, ...hidden.map((tile) => tile.y + tile.h));
  const empty = Array.from({ length: last }, (_, row) => row).filter((row) => covers(hidden, row) && !covers(shown, row));
  return shown.map((tile) => ({ ...tile, y: tile.y - empty.filter((row) => row < tile.y).length }));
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
export const movedText = (title: string, tile: Place) => text("layout.moved", { title, column: tile.x + 1, row: tile.y + 1 });

/**
 * The live region text after a tile was resized.
 * @param title The tile's title.
 * @param tile Its new size.
 * @returns The announcement.
 */
export const resizedText = (title: string, tile: Place) =>
  text("layout.resized", { title, columns: text("layout.columns", { count: tile.w }), rows: text("layout.rows", { count: tile.h }) });

/**
 * The live region text after Escape put a tile back where the keyboard change started.
 * @param title The tile's title.
 * @returns The announcement.
 */
export const canceledText = (title: string) => text("layout.canceled", { title });
