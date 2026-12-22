using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>The settings of an Emails tile.</summary>
public sealed class EmailsSettings : IReportSettings
{
    /// <summary>Gets or sets the purpose of the emails to count, for example <c>Regular</c>; null or empty for every purpose.</summary>
    [DropDownComponent(Label = "Purpose", DataProviderType = typeof(EmailPurposeNames), Placeholder = "All purposes", Order = 1)]
    public string? Purpose { get; set; }
}
