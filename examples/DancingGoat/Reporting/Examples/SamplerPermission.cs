#nullable enable

using Kentico.Xperience.Admin.Base;

using DancingGoat.Reporting.Examples;

using XperienceCommunity.Reporting.Admin;

// docs:start sampler-permission-registration
// Kentico loads a page extender only when it is registered.
[assembly: PageExtender(typeof(SamplerPermission))]
// docs:end sampler-permission-registration

namespace DancingGoat.Reporting.Examples;

// docs:start sampler-permission
/// <summary>Declares a permission of this site's own on the Dashboards application; the Coffee sampler funnel widget needs it.</summary>
[UIPermission(SamplerPermission.Name, "Coffee sampler data")]
public sealed class SamplerPermission : PageExtender<DashboardsApplication>
{
    /// <summary>The permission's name.</summary>
    public const string Name = "DancingGoat.SamplerData";
}
// docs:end sampler-permission
