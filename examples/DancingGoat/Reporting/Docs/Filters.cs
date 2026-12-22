#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Commerce;
using CMS.DataEngine;

using DancingGoat.Reporting.Docs;

using XperienceCommunity.Reporting;

// docs:start payment-method-registration
[assembly: RegisterReportFilter<PaymentMethodFilter>(PaymentMethodFilter.Identifier, "Payment method")]
// docs:end payment-method-registration

namespace DancingGoat.Reporting.Docs;

// docs:start payment-method-filter
/// <summary>A list of choices in the dashboard's Filters panel that narrows order tiles to one payment method.</summary>
/// <param name="paymentMethods">Reads the store's payment methods.</param>
public sealed class PaymentMethodFilter(IInfoProvider<PaymentMethodInfo> paymentMethods) : ReportFilter
{
    /// <summary>The filter's identifier, which data sources and widgets name in their <c>Filters</c>.</summary>
    public const string Identifier = "DancingGoat.PaymentMethod";

    /// <summary>Gives one choice per payment method; the library adds "All". Reads the database.</summary>
    /// <param name="context">Not used: everyone gets the same choices.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The choices by display name; each value is the payment method's ID.</returns>
    public override async Task<IReadOnlyList<ReportFilterOption>> GetOptions(ReportFilterContext context, CancellationToken cancellationToken) =>
        [.. (await paymentMethods.Get()
                .OrderBy(nameof(PaymentMethodInfo.PaymentMethodDisplayName))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Select(method => new ReportFilterOption(method.PaymentMethodID.ToString(CultureInfo.InvariantCulture), method.PaymentMethodDisplayName))];
}
// docs:end payment-method-filter
