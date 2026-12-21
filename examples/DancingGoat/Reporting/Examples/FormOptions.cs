#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using CMS.DataEngine;
using CMS.OnlineForms;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace DancingGoat.Reporting.Examples;

/// <summary>Lists the site's Form Builder forms for a Form drop-down.</summary>
/// <param name="forms">Reads Form Builder forms.</param>
public sealed class FormOptions(IInfoProvider<BizFormInfo> forms) : IDropDownOptionsProvider
{
    /// <summary>Gives one option per form, by display name. Reads the database.</summary>
    /// <returns>The options; each value is the form's ID.</returns>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        (await forms.Get().OrderBy(nameof(BizFormInfo.FormDisplayName)).GetEnumerableTypedResultAsync())
            .Select(form => new DropDownOptionItem { Value = form.FormID.ToString(CultureInfo.InvariantCulture), Text = form.FormDisplayName });
}
