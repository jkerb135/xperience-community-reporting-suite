/** Solid shapes on a 16 × 16 grid, as heavy as the icons of Page Builder's widget bar. Kentico's icon set for the admin has only outlines. */
const SHAPES = {
  move: "M4.6 2a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM8.6 2a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM4.6 6a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM8.6 6a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM4.6 10a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM8.6 10a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM4.6 14a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0ZM8.6 14a1.4 1.4 0 1 0 2.8 0a1.4 1.4 0 1 0-2.8 0Z",
  table: "M2 2h12a1 1 0 0 1 1 1v2H1V3a1 1 0 0 1 1-1ZM1 6h6.5v3H1ZM8.5 6H15v3H8.5ZM1 10h6.5v4H2a1 1 0 0 1-1-1ZM8.5 10H15v3a1 1 0 0 1-1 1H8.5Z",
  properties: "M6.5 2.6L6.9 0.3L9.1 0.3L9.5 2.6L10.8 3.1L12.7 1.8L14.2 3.3L12.9 5.2L13.4 6.5L15.7 6.9L15.7 9.1L13.4 9.5L12.9 10.8L14.2 12.7L12.7 14.2L10.8 12.9L9.5 13.4L9.1 15.7L6.9 15.7L6.5 13.4L5.2 12.9L3.3 14.2L1.8 12.7L3.1 10.8L2.6 9.5L0.3 9.1L0.3 6.9L2.6 6.5L3.1 5.2L1.8 3.3L3.3 1.8L5.2 3.1ZM8 10.7a2.7 2.7 0 1 0 0-5.4 2.7 2.7 0 0 0 0 5.4Z",
  filter: "M1.5 1h13a1 1 0 0 1 .8 1.6L10.5 8.8V13.2L5.5 15.7V8.8L.7 2.6A1 1 0 0 1 1.5 1Z",
  export: "M7 1h2v5h3L8 10.5 4 6h3ZM2 11.5h1.5v2h9v-2H14V14a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1Z",
  remove: "M5.5 0h5v1H14v2H2V1h3.5ZM3 4h10v11a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1Z",
} as const;

/** A solid icon in the color of the text around it, as large as that text. Decorative: its button has the name. */
export const SolidIcon = ({ name }: { readonly name: keyof typeof SHAPES }) => (
  <svg width="1em" height="1em" viewBox="0 0 16 16" fill="currentColor" aria-hidden="true" style={{ display: "block" }}>
    <path fillRule="evenodd" d={SHAPES[name]} />
  </svg>
);
