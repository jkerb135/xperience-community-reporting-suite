using CMS.DataEngine;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The kinds of content items for the Kind setting.</summary>
internal sealed class ContentKindOptions : IDropDownOptionsProvider
{
    /// <summary>Gives one option per kind.</summary>
    /// <returns>The options.</returns>
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() => Task.FromResult<IEnumerable<DropDownOptionItem>>(
    [
        new() { Value = ClassContentTypeType.WEBSITE, Text = ReportingText.Get("sources.contentitems.kinds.pages") },
        new() { Value = ClassContentTypeType.REUSABLE, Text = ReportingText.Get("sources.contentitems.kinds.reusableitems") },
        new() { Value = ClassContentTypeType.EMAIL, Text = ReportingText.Get("sources.contentitems.kinds.emails") },
        new() { Value = ClassContentTypeType.HEADLESS, Text = ReportingText.Get("sources.contentitems.kinds.headlessitems") },
    ]);
}
