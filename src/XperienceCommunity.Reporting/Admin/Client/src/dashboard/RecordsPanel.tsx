import { useEffect, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Callout, CalloutPlacementType, CalloutType, SidePanel, SidePanelSize, Spinner } from "@kentico/xperience-admin-components";
import { DataTable } from "./DataTable.tsx";
import { focusOnMount } from "./focus.ts";
import { formatValue } from "./format.ts";
import { text } from "./texts.ts";
import type { ListRecordsResult, ReportResult } from "./types.ts";

/** The records to show. */
export interface RecordsRequest {
  /** What was selected and the range, for the headline. */
  readonly title: string;
  /** What the ListRecords command reads. */
  readonly values: object;
}

/** The side panel with the records behind a number, bar, slice, country or point. They are read each time it opens. */
export const RecordsPanel = ({ request, onClose }: { readonly request: RecordsRequest | null; readonly onClose: () => void }) => {
  const { executeCommand } = usePageCommandProvider();
  const [answer, setAnswer] = useState<ListRecordsResult | null>(null);

  useEffect(() => {
    setAnswer(null);
    if (!request) {
      return undefined;
    }
    const controller = new AbortController();
    void executeCommand<ListRecordsResult, object>("ListRecords", request.values, undefined, controller).catch(() => undefined).then((read) => {
      if (!controller.signal.aborted) {
        setAnswer(read ?? { message: text("common.failed"), result: null, hasMore: false, isFiltered: false });
      }
    });
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [request]);

  const table = answer?.result ? JSON.parse(answer.result) as Extract<ReportResult, { shape: "table" }> : null;
  return (
    <SidePanel headline={request?.title ?? ""} size={SidePanelSize.Stackable} isVisible={request !== null} tooltips={{ close: text("common.close") }} onClose={onClose}>
      {request && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access rp-records">
          {answer?.isFiltered && (
            <Callout type={CalloutType.FriendlyWarning} placement={CalloutPlacementType.OnPaper} subheadline={text("records.filtered.title")}>{text("records.filtered")}</Callout>
          )}
          <p role="status">
            {!answer ? text("tile.loading") : !table ? answer.message : answer.hasMore ? text("records.more", { count: table.rows.length }) : text("records.count", { count: table.rows.length })}
          </p>
          {!answer && <Spinner />}
          {table && (
            <DataTable
              title={request.title}
              headers={table.columns.map((column) => ({ text: column.header, numeric: column.format.kind !== "Text" }))}
              rows={table.rows.map((row) => row.map((cell, index) => formatValue(cell, table.columns[index].format)))}
            />
          )}
        </div>
      )}
    </SidePanel>
  );
};
