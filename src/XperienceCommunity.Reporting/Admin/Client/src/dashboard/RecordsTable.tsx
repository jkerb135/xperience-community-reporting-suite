import { useEffect, useMemo, useRef, useState } from "react";
import { CellType, ColumnContentType, Pagination, SortType, Table, type SortModel, type StringCell } from "@kentico/xperience-admin-components";
import { formatValue } from "./format.ts";
import { pageOf, sortRecords } from "./records.ts";
import { text } from "./texts.ts";
import type { ReportResult } from "./types.ts";

/** Starts the name of a column of numbers, which the styles align right: Kentico's table has no setting for it. */
const numberColumn = "number-";

/**
 * Lists records in Kentico's table, a page at a time. Sorting by a header and paging happen in the browser, over the records it was given.
 * @param title Names the table for screen readers.
 * @param table The records, in the order the data source gave them.
 */
export const RecordsTable = ({ title, table }: { readonly title: string; readonly table: Extract<ReportResult, { shape: "table" }> }) => {
  const [sort, setSort] = useState<SortModel | undefined>(undefined);
  const [page, setPage] = useState(1);
  const area = useRef<HTMLDivElement>(null);

  // Another page or order starts at its first record. What scrolls is inside Kentico's table, so every element down to a record goes to its top.
  useEffect(() => {
    for (let element = area.current?.querySelector("[role=cell]"); element && element !== area.current; element = element.parentElement) {
      element.scrollTop = 0;
    }
  }, [page, sort]);

  const columns = table.columns.map((column, index) => ({
    name: `${column.format.kind === "Text" ? "text-" : numberColumn}${index}`,
    caption: column.header,
    visible: true,
    minWidth: 0,
    maxWidth: 1000,
    contentType: ColumnContentType.Text,
    sortable: true,
    searchable: false,
  }));
  const sorted = useMemo(
    () => sort ? sortRecords(table.rows, Number(sort.sortBy.split("-")[1]), sort.sortType === SortType.Desc) : table.rows,
    [table, sort],
  );
  const { first, last, pages } = pageOf(sorted.length, page);
  return (
    <div className="rp-records-list">
      <div ref={area} className="rp-records-table" role="region" aria-label={text("table.label", { title })}>
        <Table
          columns={columns}
          rows={sorted.slice(first - 1, last).map((row, index) => ({
            identifier: first + index,
            disabled: false,
            cells: row.map((cell, column): StringCell => ({ type: CellType.String, columnName: columns[column].name, value: formatValue(cell, table.columns[column].format) })),
          }))}
          sortModel={sort}
          onSortChange={(changed) => {
            setSort(changed);
            setPage(1);
          }}
        />
      </div>
      {pages > 1 && (
        <div className="rp-records-pages">
          <span role="status">{text("records.page", { first, last, total: sorted.length })}</span>
          <Pagination selectedPage={page} totalPages={pages} onPageChange={setPage} />
        </div>
      )}
    </div>
  );
};
