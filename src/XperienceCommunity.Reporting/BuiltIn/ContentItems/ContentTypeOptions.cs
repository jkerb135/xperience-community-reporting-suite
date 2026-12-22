using CMS.DataEngine;

namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>Lists the content types for the Content types setting.</summary>
/// <param name="types">Reads content types and other classes.</param>
internal sealed class ContentTypeOptions(IInfoProvider<DataClassInfo> types) : CodeNameOptions<DataClassInfo>(types)
{
    /// <summary>Leaves out the classes that aren't content types.</summary>
    /// <param name="all">Every class.</param>
    /// <returns>The content types.</returns>
    protected override Task<List<DataClassInfo>> Offered(List<DataClassInfo> all) =>
        Task.FromResult(all.Where(type => !string.IsNullOrEmpty(type.ClassContentTypeType)).ToList());
}
