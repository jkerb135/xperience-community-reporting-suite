import type { ReactNode } from "react";
import { text } from "./texts.ts";

/** A table of values in a focusable, labeled area that scrolls sideways and down; cells never wrap. */
export const DataTable = ({ title, headers, rows }: { readonly title: string; readonly headers: readonly { readonly text: string; readonly numeric: boolean }[]; readonly rows: readonly (readonly ReactNode[])[] }) => (
  // The area is focusable so keyboard users can scroll it.
  // eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex
  <div className="rp-scroll" tabIndex={0} role="region" aria-label={text("table.label", { title })}>
    <table className="rp-dt">
      <caption className="rp-sr">{title}</caption>
      <thead>
        <tr>{headers.map((header, index) => <th key={index} scope="col" className={header.numeric ? "rp-n" : undefined}>{header.text}</th>)}</tr>
      </thead>
      <tbody>
        {rows.map((row, index) => (
          <tr key={index}>{row.map((cell, column) => <td key={column} className={headers[column]?.numeric ? "rp-n" : undefined}>{cell}</td>)}</tr>
        ))}
      </tbody>
    </table>
  </div>
);
