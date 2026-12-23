namespace XperienceCommunity.Reporting.BuiltIn;

/// <summary>SQL that names a person.</summary>
internal static class PersonSql
{
    /// <summary>Names a person by name and email address, or by whichever of them is known.</summary>
    /// <param name="firstName">The column of the first name.</param>
    /// <param name="lastName">The column of the last name.</param>
    /// <param name="email">The column of the email address.</param>
    /// <returns>An expression that gives, for example, <c>Ann Lee (ann@example.com)</c>; null when neither is known.</returns>
    public static string Label(string firstName, string lastName, string email)
    {
        string name = $"NULLIF(LTRIM(RTRIM(CONCAT({firstName}, ' ', {lastName}))), '')";
        return $"COALESCE({name} + ' (' + NULLIF({email}, '') + ')', NULLIF({email}, ''), {name})";
    }
}
