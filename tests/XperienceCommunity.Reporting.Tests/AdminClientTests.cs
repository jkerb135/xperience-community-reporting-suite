namespace XperienceCommunity.Reporting.Tests;

/// <summary>The library's admin client module can be served by the admin.</summary>
public class AdminClientTests
{
    // Bug: the library registers an admin client module but its assembly has no embedded files manifest, so the admin crashes at start.
    [Fact]
    public void The_library_assembly_carries_the_embedded_files_manifest_the_admin_reads_for_client_modules() =>
        Assert.Contains("Microsoft.Extensions.FileProviders.Embedded.Manifest.xml", typeof(ReportingPermissions).Assembly.GetManifestResourceNames());
}
