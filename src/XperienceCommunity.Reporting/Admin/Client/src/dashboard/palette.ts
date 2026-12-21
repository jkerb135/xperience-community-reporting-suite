/**
 * Series colors, from semantic Kentico tokens because the design system has no chart palette. "Other" is grey. The tokens are read
 * where the chart is, as the admin defines them below the document root.
 */
export const PALETTE = ["--color-product", "--color-info-text", "--color-success-text", "--color-warning-background-high-emphasis", "--color-product-selected-hover"] as const;

/** The token of the "Other" series or slice. */
export const OTHER = "--color-border-default";

/** The label the library gives the series or row that folds the remaining groups. */
export const OTHER_LABEL = "Other";

/**
 * The CSS color of the series or row at an index: "Other" is grey, the rest take the palette in order.
 * @param label The series' or row's label.
 * @param index Its position.
 * @returns A var(...) color for markup.
 */
export const colorOf = (label: string, index: number) => `var(${label === OTHER_LABEL ? OTHER : PALETTE[index % PALETTE.length]})`;
