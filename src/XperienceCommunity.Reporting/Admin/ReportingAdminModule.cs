using CMS;

using Kentico.Xperience.Admin.Base;

using XperienceCommunity.Reporting.Admin;

[assembly: RegisterModule(typeof(ReportingAdminModule))]

namespace XperienceCommunity.Reporting.Admin;

/// <summary>Registers the Dashboards application's client bundle with the admin.</summary>
internal sealed class ReportingAdminModule : AdminModule
{
    /// <summary>Creates the module under its code name.</summary>
    public ReportingAdminModule()
        : base("XperienceCommunity.Reporting.Admin")
    {
    }

    /// <inheritdoc />
    protected override void OnInit()
    {
        base.OnInit();

        // Must match the client's webpack orgName and projectName.
        RegisterClientModule("xperience-community", "reporting");
    }
}
