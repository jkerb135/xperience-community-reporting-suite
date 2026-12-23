using CMS.DataEngine;
using CMS.FormEngine;
using CMS.Membership;

using Kentico.Xperience.Admin.Base.Forms;

using XperienceCommunity.Reporting.Admin.Dashboard;
using XperienceCommunity.Reporting.Admin.TileProperties;
using XperienceCommunity.Reporting.Loading;

namespace XperienceCommunity.Reporting.Admin.DashboardSettings;

/// <summary>
/// The part of a dashboard's settings form that tells who can see it: a category for the whole dashboard and one for each view, each with a
/// choice between everyone and only some roles and users. Whether the user may choose is checked by the page.
/// </summary>
/// <param name="components">Creates Kentico's form fields. Only fields made this way can have a name of their own, which a field for each view needs.</param>
/// <param name="choices">Tells who can be chosen.</param>
internal sealed class AccessFields(IFormComponentMapper components, AudienceChoices choices)
{
    /// <summary>The ID the whole dashboard has among the views.</summary>
    public const int Whole = 0;

    /// <summary>The value of the choice for only some roles and users.</summary>
    private const string Restricted = "restricted";

    /// <summary>The value of the choice for everyone.</summary>
    private const string Everyone = "everyone";

    /// <summary>Builds the fields.</summary>
    /// <param name="whole">Who can see the whole dashboard.</param>
    /// <param name="views">The dashboard's saved views, in their order; none for a new dashboard.</param>
    /// <param name="cancellationToken">Cancels reading who can be chosen.</param>
    /// <returns>The categories, each followed by its fields.</returns>
    public async Task<IReadOnlyList<IFormItem>> Build(SheetAudience whole, IReadOnlyList<StoredView> views, CancellationToken cancellationToken)
    {
        var people = await choices.List(cancellationToken);
        return
        [
            .. Sheet(Whole, ReportingText.Get("settings.access.whole"), whole, people),
            .. views.SelectMany(view => Sheet(view.Id, ReportingText.Get("settings.access.view", view.Name), view.Audience, people)),
        ];
    }

    /// <summary>Reads what was chosen from a submitted form.</summary>
    /// <param name="items">The form's items with their submitted values.</param>
    /// <param name="viewIds">The IDs of the dashboard's views as saved now, so a view deleted since is left out.</param>
    /// <param name="cancellationToken">Cancels reading who can be chosen.</param>
    /// <returns>Who can see each of them, by ID, with <see cref="Whole"/> for the whole dashboard; without those the form has no fields for.</returns>
    public async Task<IReadOnlyDictionary<int, SheetAudience>> Read(IEnumerable<IFormItem> items, IEnumerable<int> viewIds, CancellationToken cancellationToken)
    {
        var fields = items.OfType<IFormComponent>().ToDictionary(field => field.Name);
        var chosen = new Dictionary<int, SheetAudience>();
        foreach (int id in viewIds.Prepend(Whole))
        {
            if (fields.TryGetValue(NameOf(id, "Choice"), out var choice))
            {
                IReadOnlyList<int> Ids(string part) => [.. fields[NameOf(id, part)].GetObjectValue() as IEnumerable<int> ?? []];
                chosen[id] = await choices.Check(new SheetAudience((choice.GetObjectValue() as string) == Restricted, Ids("Roles"), Ids("Users")), cancellationToken);
            }
        }

        return chosen;
    }

    /// <summary>Tells whether a form item is one of these fields, which aren't properties of the page's model.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when it is.</returns>
    public static bool Owns(IFormItem item) => item is IFormComponent { Name: { } name } && name.StartsWith("Access_", StringComparison.Ordinal);

    /// <summary>Names a field, as the browser sends it back.</summary>
    /// <param name="id">The view's ID, or <see cref="Whole"/>.</param>
    /// <param name="part">Which of its fields.</param>
    /// <returns>The name.</returns>
    internal static string NameOf(int id, string part) => $"Access_{id}_{part}";

    /// <summary>Builds the category of the whole dashboard or of a view.</summary>
    /// <param name="id">The view's ID, or <see cref="Whole"/>.</param>
    /// <param name="title">The category's heading.</param>
    /// <param name="audience">Who can see it now.</param>
    /// <param name="people">Who can be chosen.</param>
    /// <returns>The category and its fields.</returns>
    private IEnumerable<IFormItem> Sheet(int id, string title, SheetAudience audience, ViewPeople people)
    {
        yield return new FormCategory { Title = title, Collapsible = true, IsCollapsed = false };

        // Not the plain text type: Kentico checks that against a length, which would refuse every value here.
        var choice = Field<RadioGroupComponent>(id, "Choice", ReportingText.Get("settings.access.label"), FieldDataType.LongText, RadioGroupComponent.IDENTIFIER,
            (nameof(RadioGroupProperties.Options), $"{Everyone};{ReportingText.Get("settings.access.everyone")}\r\n{Restricted};{ReportingText.Get("settings.access.restricted")}"));
        choice.Properties.ExplanationText = ReportingText.Get("settings.access.explanation");
        choice.SetValue(audience.IsRestricted ? Restricted : Everyone);
        yield return choice;

        yield return Selector(id, "Roles", ReportingText.Get("settings.access.roles"), RoleInfo.OBJECT_TYPE, nameof(RoleInfo.RoleID), people.Roles, audience.Roles, null);
        yield return Selector(id, "Users", ReportingText.Get("settings.access.users"), UserInfo.OBJECT_TYPE, nameof(UserInfo.UserID), people.Users, audience.Users,
            ReportingText.Get("settings.access.users.explanation"));
    }

    /// <summary>Builds a selector of roles or users, which shows only while the choice is "only these".</summary>
    /// <param name="id">The view's ID, or <see cref="Whole"/>.</param>
    /// <param name="part">Which field it is.</param>
    /// <param name="label">Its label.</param>
    /// <param name="objectType">What it lists.</param>
    /// <param name="idColumn">The column with the ID.</param>
    /// <param name="offered">Who can be chosen.</param>
    /// <param name="chosen">The IDs chosen now.</param>
    /// <param name="explanation">The text below it, or null.</param>
    /// <returns>The field.</returns>
    private ObjectIdSelectorComponent Selector(int id, string part, string label, string objectType, string idColumn, IReadOnlyList<ViewPerson> offered,
        IReadOnlyList<int> chosen, string? explanation)
    {
        var selector = Field<ObjectIdSelectorComponent>(id, part, label, FieldDataType.ObjectIds, ObjectIdSelectorComponent.IDENTIFIER,
            (nameof(ObjectSelectorProperties.ObjectType), objectType), (nameof(ObjectSelectorProperties.MaximumItems), "0"));
        selector.Properties.ExplanationText = explanation;

        // Someone chosen before who can't be chosen anymore stays in the list, so the choice shows them and they can be taken out.
        selector.Properties.WhereCondition = new WhereCondition().WhereIn(idColumn, [.. offered.Select(person => person.Id).Union(chosen)]);
        selector.SetValue(chosen);
        string choice = NameOf(id, "Choice");
        selector.AddVisibilityCondition(new TileFieldCondition([choice], values => values.TryGet<string>(choice, out string? value) && value == Restricted));
        return selector;
    }

    /// <summary>Creates one of Kentico's form fields.</summary>
    /// <typeparam name="T">The field's class.</typeparam>
    /// <param name="id">The view's ID, or <see cref="Whole"/>.</param>
    /// <param name="part">Which field it is.</param>
    /// <param name="label">Its label.</param>
    /// <param name="dataType">The type of its value.</param>
    /// <param name="identifier">The identifier Kentico registers the class with.</param>
    /// <param name="settings">The properties the field's own rules are made from, which happens while it is created: one set later has no effect on them.</param>
    /// <returns>The field, without a value.</returns>
    private T Field<T>(int id, string part, string label, string dataType, string identifier, params (string Name, string Value)[] settings) where T : IFormComponent
    {
        var definition = new FormFieldInfo { Name = NameOf(id, part), DataType = dataType, Caption = label, Visible = true, Enabled = true, AllowEmpty = true };
        definition.Settings["controlname"] = identifier;
        foreach (var (name, value) in settings)
        {
            definition.Settings[name] = value;
        }

        return (T)components.Map([definition]).Single();
    }
}
