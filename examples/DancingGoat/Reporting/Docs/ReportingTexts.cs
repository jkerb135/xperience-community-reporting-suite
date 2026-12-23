#nullable enable

// docs:start reporting-texts
using CMS.Base;
using CMS.Localization;

using DancingGoat.Reporting.Docs;

// ReportingTexts.resx holds the English texts, ReportingTexts.de-DE.resx the German ones.
[assembly: RegisterLocalizationResource(typeof(ReportingTexts), LocalizationTarget.Server, SystemContext.SYSTEM_CULTURE_NAME)]
[assembly: RegisterLocalizationResource(typeof(ReportingTexts), LocalizationTarget.Server, "de-DE")]

namespace DancingGoat.Reporting.Docs;

/// <summary>Stands for the site's resource files with its own report names and its changes to the library's texts.</summary>
public sealed class ReportingTexts;
// docs:end reporting-texts
