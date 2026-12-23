using System.Net;
using System.Text;

namespace XperienceCommunity.Reporting.EmailReports;

/// <summary>Writes the HTML and plain text of an emailed dashboard.</summary>
internal static class EmailReportBody
{
    private static string LinkText => ReportingText.Get("email.opendashboard");

    /// <summary>Tells the reader why they get the email and how to stop it.</summary>
    /// <param name="addedBy">The name of the person who subscribed the reader; null when they asked for it themselves.</param>
    /// <returns>The last line of the email.</returns>
    public static string Reason(string? addedBy) =>
        addedBy is null ? ReportingText.Get("email.reason.own") : ReportingText.Get("email.reason.addedby", addedBy);

    /// <summary>Writes the HTML. Every text is encoded, because labels can hold what website visitors typed.</summary>
    /// <param name="name">The dashboard's name.</param>
    /// <param name="intro">The lines under the name: the days it covers and its filters.</param>
    /// <param name="blocks">The tiles in reading order.</param>
    /// <param name="link">The dashboard's address; null leaves the link out.</param>
    /// <param name="reason">Why the reader gets the email.</param>
    /// <returns>A complete HTML document with inline styles, as email clients need.</returns>
    public static string Html(string name, IReadOnlyList<string> intro, IReadOnlyList<EmailReportBlock> blocks, string? link, string reason)
    {
        const string Cell = "padding:6px 12px 6px 0;border-bottom:1px solid #ddd;";
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"").Append(ReportingText.Get("email.language")).Append("\"><head><meta charset=\"utf-8\"><title>").Append(Encode(name))
            .Append("</title></head><body style=\"margin:0;padding:24px;font-family:Arial,Helvetica,sans-serif;font-size:14px;line-height:1.5;color:#222;background:#fff;\">")
            .Append("<h1 style=\"margin:0;font-size:22px;\">").Append(Encode(name)).Append("</h1>");
        foreach (string line in intro)
        {
            html.Append("<p style=\"margin:0;color:#595959;\">").Append(Encode(line)).Append("</p>");
        }

        foreach (var block in blocks)
        {
            html.Append("<h2 style=\"margin:28px 0 4px;font-size:16px;\">").Append(Encode(block.Title)).Append("</h2>");
            if (block.Text is not null)
            {
                // Breaks as tags, because many email programs ignore the CSS that would keep them.
                html.Append("<p style=\"margin:0;font-size:").Append(block.IsProse ? 14 : 18).Append("px;\">")
                    .Append(Encode(block.Text).ReplaceLineEndings("<br>")).Append("</p>");
            }

            if (block.Table is { } table)
            {
                html.Append("<table style=\"border-collapse:collapse;font-size:14px;\"><thead><tr>");
                foreach (var column in table.Columns)
                {
                    html.Append("<th scope=\"col\" style=\"").Append(Cell).Append(Align(column)).Append("\">").Append(Encode(column.Header)).Append("</th>");
                }

                html.Append("</tr></thead><tbody>");
                foreach (var row in table.Rows)
                {
                    html.Append("<tr>");
                    for (int index = 0; index < row.Count; index++)
                    {
                        html.Append("<td style=\"").Append(Cell).Append(Align(table.Columns[index])).Append("\">").Append(Encode(row[index])).Append("</td>");
                    }

                    html.Append("</tr>");
                }

                html.Append("</tbody></table>");
            }

            foreach (string note in block.Notes)
            {
                html.Append("<p style=\"margin:4px 0 0;color:#595959;\">").Append(Encode(note)).Append("</p>");
            }
        }

        if (link is not null)
        {
            html.Append("<p style=\"margin:32px 0 0;\"><a href=\"").Append(Encode(link)).Append("\">").Append(LinkText).Append("</a></p>");
        }

        return html.Append("<p style=\"margin:32px 0 0;color:#595959;font-size:12px;\">").Append(Encode(reason)).Append("</p></body></html>").ToString();
    }

    /// <summary>Writes the plain text.</summary>
    /// <param name="name">The dashboard's name.</param>
    /// <param name="intro">The lines under the name: the days it covers and its filters.</param>
    /// <param name="blocks">The tiles in reading order.</param>
    /// <param name="link">The dashboard's address; null leaves the link out.</param>
    /// <param name="reason">Why the reader gets the email.</param>
    /// <returns>The text.</returns>
    public static string PlainText(string name, IReadOnlyList<string> intro, IReadOnlyList<EmailReportBlock> blocks, string? link, string reason)
    {
        var text = new StringBuilder().AppendLine(name);
        foreach (string line in intro)
        {
            text.AppendLine(line);
        }

        foreach (var block in blocks)
        {
            text.AppendLine().AppendLine(block.Title);
            if (block.Text is not null)
            {
                text.AppendLine(block.Text);
            }

            if (block.Table is { } table)
            {
                text.AppendJoin(" | ", table.Columns.Select(column => column.Header)).AppendLine();
                foreach (var row in table.Rows)
                {
                    text.AppendJoin(" | ", row).AppendLine();
                }
            }

            foreach (string note in block.Notes)
            {
                text.AppendLine(note);
            }
        }

        if (link is not null)
        {
            text.AppendLine().Append(LinkText).Append(": ").AppendLine(link);
        }

        return text.AppendLine().AppendLine(reason).ToString();
    }

    /// <summary>Encodes a text for HTML, also inside an attribute.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The encoded text.</returns>
    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    /// <summary>Gives the style that aligns a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The style.</returns>
    private static string Align(EmailReportColumn column) => column.Numeric ? "text-align:right;" : "text-align:left;";
}
