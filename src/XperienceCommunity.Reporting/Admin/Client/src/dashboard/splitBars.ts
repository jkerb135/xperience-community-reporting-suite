/** The share of a place on the axis that its side-by-side bars fill; the rest is the gap to the next place. */
export const CLUSTER_SHARE = 0.8;

/**
 * Places side-by-side bars around the middle of their place on the axis, without a slot for a part that has no value there.
 * @param parts For each part, its values by place; null where it has none.
 * @returns The most bars any place has, at least 1, and for each part and place how far to move the bar from the slot amCharts gives it, as a share of the place.
 */
export const centerBars = (parts: readonly (readonly (number | null)[])[]) => {
  const present = (parts[0] ?? []).map((_, place) => parts.flatMap((values, part) => values[place] === null ? [] : [part]));
  const most = Math.max(1, ...present.map((bars) => bars.length));
  return {
    most,
    shifts: parts.map((values, part) => values.map((value, place) => {
      if (value === null) {
        return 0;
      }
      const bars = present[place];
      const wanted = (bars.indexOf(part) - (bars.length - 1) / 2) / most;
      const given = (part - (parts.length - 1) / 2) / parts.length;
      return (wanted - given) * CLUSTER_SHARE;
    })),
  };
};

/**
 * Makes the parts of one place that are too small to see large enough. What stacked parts gain is taken from the largest part on the same side of 0, so the bar keeps its length.
 * @param values The parts' values; null where a part has none.
 * @param least The smallest size to draw, in the unit of the values.
 * @param isStacked Whether the parts are stacked.
 * @returns The values to draw. 0 and null stay as they are, and so do all parts of a side whose largest part has too little to give.
 */
export const visibleParts = (values: readonly (number | null)[], least: number, isStacked: boolean): readonly (number | null)[] => {
  const drawn = values.map((value) => value !== null && value !== 0 && Math.abs(value) < least ? Math.sign(value) * least : value);
  if (!isStacked) {
    return drawn;
  }
  for (const side of [1, -1]) {
    const own = values.flatMap((value, index) => value !== null && Math.sign(value) === side ? [index] : []);
    if (own.length > 1) {
      const largest = own.reduce((best, index) => Math.abs(values[index]!) > Math.abs(values[best]!) ? index : best);
      const left = Math.abs(values[largest]!) - own.reduce((sum, index) => sum + Math.abs(drawn[index]!) - Math.abs(values[index]!), 0);
      if (left >= least) {
        drawn[largest] = side * left;
      } else {
        own.forEach((index) => {
          drawn[index] = values[index];
        });
      }
    }
  }
  return drawn;
};
