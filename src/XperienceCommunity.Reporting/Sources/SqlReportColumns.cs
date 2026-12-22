using System.Linq.Expressions;

using CMS.DataEngine;

namespace XperienceCommunity.Reporting;

/// <summary>
/// Writes the columns of the Info classes an SQL data source reads, with the alias each has in the query. An extender uses it to write
/// expressions and conditions without knowing the aliases of the data source it extends:
/// <c>where.WhereNotEmpty(columns.Of&lt;ContactInfo&gt;("ContactIndustry"))</c>.
/// </summary>
public sealed class SqlReportColumns
{
    private readonly Dictionary<Type, string> aliases = [];

    /// <summary>Creates an empty set; a builder fills it as tables are declared.</summary>
    internal SqlReportColumns()
    {
    }

    /// <summary>Writes a column of a declared Info class by its property.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From, a join or Reads.</typeparam>
    /// <param name="column">The property, such as <c>c =&gt; c.ContactCreated</c>.</param>
    /// <returns>For example <c>c.ContactCreated</c>.</returns>
    /// <exception cref="ArgumentException">When the column isn't a property or the class isn't declared.</exception>
    public string Of<TInfo>(Expression<Func<TInfo, object?>> column)
        where TInfo : BaseInfo =>
        Of<TInfo>(PropertyName(column));

    /// <summary>Writes a column of a declared Info class by its name, for a field added to the class in the administration, which has no property.</summary>
    /// <typeparam name="TInfo">The Info class, declared with From, a join or Reads.</typeparam>
    /// <param name="column">The column's name: letters, digits and underscores.</param>
    /// <returns>For example <c>c.ContactIndustry</c>.</returns>
    /// <exception cref="ArgumentException">When the name isn't a plain name or the class isn't declared.</exception>
    public string Of<TInfo>(string column)
        where TInfo : BaseInfo
    {
        if (!IsName(column))
        {
            throw new ArgumentException($"The column '{column}' of {typeof(TInfo).Name} must be letters, digits and underscores, not starting with a digit.", nameof(column));
        }

        return aliases.TryGetValue(typeof(TInfo), out string? alias)
            ? $"{alias}.{column}"
            : throw new ArgumentException($"{typeof(TInfo).Name} isn't declared; add it with From or a join, or name its alias with Reads, before reading its columns.", nameof(column));
    }

    /// <summary>Records the alias a class is read through.</summary>
    /// <typeparam name="TInfo">The Info class.</typeparam>
    /// <param name="alias">The alias.</param>
    /// <exception cref="ArgumentException">When the alias isn't a plain name, or the alias or class is already used.</exception>
    internal void Add<TInfo>(string alias)
        where TInfo : BaseInfo
    {
        if (!IsName(alias))
        {
            throw new ArgumentException($"The alias '{alias}' of {typeof(TInfo).Name} must be letters, digits and underscores, not starting with a digit.", nameof(alias));
        }

        if (aliases.Values.Any(used => string.Equals(used, alias, StringComparison.OrdinalIgnoreCase)) || !aliases.TryAdd(typeof(TInfo), alias))
        {
            throw new ArgumentException($"{typeof(TInfo).Name} or the alias '{alias}' is declared twice; each class is read through one alias. Write a second join of the same table as text.", nameof(alias));
        }
    }

    /// <summary>Tells whether a text is a plain SQL name, which is safe to write into a query.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True for letters, digits and underscores that don't start with a digit.</returns>
    private static bool IsName(string? text) =>
        !string.IsNullOrEmpty(text) && !char.IsAsciiDigit(text[0]) && text.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');

    /// <summary>Reads the property a column lambda names.</summary>
    /// <typeparam name="TInfo">The Info class.</typeparam>
    /// <param name="column">The lambda, such as <c>c =&gt; c.ContactCreated</c>.</param>
    /// <returns>The property's name, which is the column's.</returns>
    /// <exception cref="ArgumentException">When the lambda is anything but one property of its parameter.</exception>
    private static string PropertyName<TInfo>(Expression<Func<TInfo, object?>> column)
    {
        // Value-type properties arrive boxed, inside a conversion to object.
        var body = column.Body is UnaryExpression { NodeType: ExpressionType.Convert } conversion ? conversion.Operand : column.Body;
        return body is MemberExpression { Member: System.Reflection.PropertyInfo property, Expression: ParameterExpression }
            ? property.Name
            : throw new ArgumentException($"The column '{column}' of {typeof(TInfo).Name} must be one of its properties, such as x => x.Name.", nameof(column));
    }
}
