using CMS.Base;
using CMS.Localization;

using XperienceCommunity.Reporting.Tests;

[assembly: RegisterLocalizationResource(typeof(SiteTexts), LocalizationTarget.Server, SystemContext.SYSTEM_CULTURE_NAME)]

namespace XperienceCommunity.Reporting.Tests;

/// <summary>Stands for SiteTexts.resx, a site's own English wording for one of the library's texts, registered the way a site does it.</summary>
public sealed class SiteTexts;
