import { useEffect, useMemo, useState } from "react";
import { usePageCommandProvider } from "@kentico/xperience-admin-base";
import { Callout, CalloutPlacementType, CalloutType, SidePanel, SidePanelSize, Spinner } from "@kentico/xperience-admin-components";
import { focusOnMount } from "./focus.ts";
import { describeRecords } from "./records.ts";
import { RecordsTable } from "./RecordsTable.tsx";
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

  // Kept between drawings, so the table sorts again only when the records change.
  const table = useMemo(() => answer?.result ? JSON.parse(answer.result) as Extract<ReportResult, { shape: "table" }> : null, [answer]);
  const note = answer && describeRecords(answer, table?.rows.length ?? 0);
  return (
    <SidePanel headline={request?.title ?? ""} size={SidePanelSize.Stackable} isVisible={request !== null} tooltips={{ close: text("common.close") }} onClose={onClose}>
      {request && (
        <div ref={focusOnMount} tabIndex={-1} className="rp-access rp-records">
          <div role="status" className="rp-records-note">
            {note?.notice && (
              <Callout type={CalloutType.FriendlyWarning} placement={CalloutPlacementType.OnPaper} subheadline={note.notice.title}>{note.notice.body}</Callout>
            )}
            {(!note || note.status) && <p>{note ? note.status : text("tile.loading")}</p>}
          </div>
          {!answer && <Spinner />}
          {table && <RecordsTable title={request.title} table={table} />}
        </div>
      )}
    </SidePanel>
  );
};
