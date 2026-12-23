using CMS.Localization;
using CMS.Localization.Internal;

using XperienceCommunity.Reporting.Localization;

[assembly: RegisterSystemLocalizationResource<ReportingResources>(LocalizationTarget.Server)]

namespace XperienceCommunity.Reporting.Localization;

/// <summary>
/// Stands for ReportingResources.resx, the English texts the server shows. Registered as system texts, so that a site's own resource file with the
/// same keys replaces them, and a file for another language translates them.
/// </summary>
internal sealed class ReportingResources;
