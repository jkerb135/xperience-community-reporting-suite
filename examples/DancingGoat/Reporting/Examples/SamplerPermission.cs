#nullable enable

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Admin;

namespace DancingGoat.Reporting.Examples;

/// <summary>Declares a permission of this site's own on the Dashboards application; the Coffee sampler funnel widget needs it.</summary>
[UIPermission(SamplerPermission.Name, "Coffee sampler data")]
public sealed class SamplerPermission : PageExtender<DashboardsApplication>
{
    /// <summary>The permission's name.</summary>
    public const string Name = "DancingGoat.SamplerData";
}
