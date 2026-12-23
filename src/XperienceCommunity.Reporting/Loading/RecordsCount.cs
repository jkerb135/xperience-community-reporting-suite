namespace XperienceCommunity.Reporting.Loading;

/// <summary>How many records there are behind something a tile shows.</summary>
/// <param name="Visible">How many the person may see, also those past the end of the list.</param>
/// <param name="Hidden">How many the person may not see.</param>
internal sealed record RecordsCount(int Visible, int Hidden);
