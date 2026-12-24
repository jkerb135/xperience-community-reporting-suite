#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.Activities;
using CMS.Base;
using CMS.Commerce;
using CMS.ContactManagement;
using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.DataEngine.Query;
using CMS.EmailLibrary;
using CMS.FormEngine;
using CMS.Globalization;
using CMS.Membership;
using CMS.OnlineForms;
using CMS.Websites;
using CMS.Websites.Internal;

using DancingGoat.AdminComponents;
using DancingGoat.Commerce;
using DancingGoat.Helpers;
using DancingGoat.Helpers.Generator;
using DancingGoat.Reporting.SampleData;

using Kentico.Xperience.Admin.Base;

using Microsoft.Extensions.Logging;

using XperienceCommunity.Reporting;

[assembly: PageExtender(typeof(ReportingSampleDataExtender))]

namespace DancingGoat.Reporting.SampleData;

/// <summary>
/// Adds a "Generate reporting sample data" card to Kentico's sample data generator. It fills what the reporting examples read and Kentico's
/// digital marketing generator leaves out: form records with their activities, contact countries, a Coffee samples funnel over 180 days,
/// store customers, orders and carts, email statistics, members, and sample dashboards over that data.
/// </summary>
/// <param name="contacts">Reads and updates contacts.</param>
/// <param name="activities">Writes activities.</param>
/// <param name="countries">Reads countries.</param>
/// <param name="states">Reads the states of the USA.</param>
/// <param name="forms">Reads Form Builder forms.</param>
/// <param name="classes">Reads the classes of the forms.</param>
/// <param name="webPages">Reads web pages.</param>
/// <param name="websiteChannels">Reads website channels.</param>
/// <param name="languages">Reads content languages.</param>
/// <param name="webPageUrls">Gives the URLs of web pages.</param>
/// <param name="customers">Reads and writes store customers.</param>
/// <param name="orders">Reads and writes orders.</param>
/// <param name="orderItems">Writes order items.</param>
/// <param name="orderAddresses">Writes order addresses.</param>
/// <param name="orderStatuses">Reads order statuses.</param>
/// <param name="paymentMethods">Reads payment methods.</param>
/// <param name="shippingMethods">Reads shipping methods.</param>
/// <param name="carts">Reads and writes shopping carts.</param>
/// <param name="emailConfigurations">Reads the site's emails.</param>
/// <param name="emailHits">Reads and writes email statistics records.</param>
/// <param name="members">Reads and writes members.</param>
/// <param name="dashboards">Creates the sample dashboards.</param>
/// <param name="logger">Logs a failed run.</param>
public sealed class ReportingSampleDataExtender(
    IInfoProvider<ContactInfo> contacts,
    IInfoProvider<ActivityInfo> activities,
    IInfoProvider<CountryInfo> countries,
    IInfoProvider<StateInfo> states,
    IInfoProvider<BizFormInfo> forms,
    IInfoProvider<DataClassInfo> classes,
    IInfoProvider<WebPageItemInfo> webPages,
    IInfoProvider<WebsiteChannelInfo> websiteChannels,
    IInfoProvider<ContentLanguageInfo> languages,
    IWebPageUrlRetriever webPageUrls,
    IInfoProvider<CustomerInfo> customers,
    IInfoProvider<OrderInfo> orders,
    IInfoProvider<OrderItemInfo> orderItems,
    IInfoProvider<OrderAddressInfo> orderAddresses,
    IInfoProvider<OrderStatusInfo> orderStatuses,
    IInfoProvider<PaymentMethodInfo> paymentMethods,
    IInfoProvider<ShippingMethodInfo> shippingMethods,
    IInfoProvider<ShoppingCartInfo> carts,
    IInfoProvider<EmailConfigurationInfo> emailConfigurations,
    IInfoProvider<EmailStatisticsHitsInfo> emailHits,
    IInfoProvider<MemberInfo> members,
    DashboardProvisioner dashboards,
    ILogger<ReportingSampleDataExtender> logger) : PageExtender<SampleDataGeneratorApplication>
{
    /// <summary>How many days back the generated data reaches.</summary>
    private const int MAX_DAYS_AGO = 180;

    /// <summary>Marks the activities this generator logs, so a second run can find them.</summary>
    private const string MARKER = "Reporting sample data";

    /// <summary>Starts the order numbers and cart identifiers this generator creates, so a second run can find them.</summary>
    private const string PREFIX = "SAMPLE-";

    /// <summary>The Dancing Goat Contacts page, where the Contact Us form is.</summary>
    private const string CONTACTS_PAGE_GUID = "1936f468-5f93-427a-9c62-0da5b0a7a094";

    /// <summary>How many records each form is topped up to.</summary>
    private const int SUBMISSIONS_PER_FORM = 100;

    /// <summary>How many recipients each regular email is sent to.</summary>
    private const int REGULAR_RECIPIENTS = 400;

    /// <summary>How many sample members there are.</summary>
    private const int SAMPLE_MEMBERS = 150;

    /// <summary>Ends the email addresses of the sample members, so a second run can find them. The domain is reserved for examples.</summary>
    private const string MEMBER_EMAIL_DOMAIN = "@members.example.com";

    /// <summary>What happens to a regular email: bounces, opens, and of the opened ones, clicks and unsubscriptions.</summary>
    private static readonly EmailRates regularRates = new(Bounce: 0.025, Open: 0.38, Click: 0.22, Unsubscribe: 0.02);

    /// <summary>What happens to an email a visitor triggers, such as an autoresponder: opened more often, never unsubscribed from.</summary>
    private static readonly EmailRates triggeredRates = new(Bounce: 0.01, Open: 0.6, Click: 0.25, Unsubscribe: 0);

    /// <summary>The countries contacts and order addresses get, by code name, with their relative weights.</summary>
    private static readonly (string Name, int Weight)[] weightedCountries =
        [("USA", 40), ("UnitedKingdom", 18), ("Germany", 14), ("CzechRepublic", 10), ("Canada", 10), ("Australia", 8)];

    /// <summary>The states contacts in the USA get, by code name, with their relative weights.</summary>
    private static readonly (string Name, int Weight)[] weightedStates =
        [("Pennsylvania", 25), ("Ohio", 20), ("Virginia", 15), ("NewYork", 15), ("Texas", 15), ("California", 10)];

    /// <summary>The products orders contain: name, SKU and unit price.</summary>
    private static readonly (string Name, string Sku, decimal Price)[] products =
    [
        ("Colombia Carlos Imbachi, 250 g", "DG-COL-250", 14.90m),
        ("Brazil Natural Barra Grande, 250 g", "DG-BRA-250", 12.50m),
        ("Kenya Gakuyuni AA, 250 g", "DG-KEN-250", 16.40m),
        ("Espresso blend, 1 kg", "DG-ESP-1000", 39.00m),
        ("Hario V60 dripper", "DG-V60", 24.00m),
        ("Chemex 6-cup", "DG-CHX-6", 48.50m),
    ];

    /// <summary>Street names for addresses.</summary>
    private static readonly string[] streets = ["Main Street", "Oak Avenue", "High Street", "Park Lane", "Station Road", "Elm Street"];

    /// <summary>City names for addresses.</summary>
    private static readonly string[] cities = ["Springfield", "Riverside", "Fairview", "Kingston", "Brookfield", "Ashford"];

    /// <summary>Messages for message fields.</summary>
    private static readonly string[] messages =
    [
        "Do you ship to my country?",
        "I'd like to order beans for our office.",
        "Can I visit the roastery?",
        "Which grind should I choose for a French press?",
        "Please tell me more about your wholesale prices.",
    ];

    /// <summary>Fixed seed, so a second run on a fresh database looks the same; not used for security.</summary>
    private readonly Random random = new(20261220);


    /// <summary>Adds the card below Kentico's cards.</summary>
    /// <returns>A task that completes when the card is added.</returns>
    public override Task ConfigurePage()
    {
        Page.PageConfiguration.CardGroups.AddCardGroup().AddCard(new OverviewCard
        {
            Headline = "Generate reporting sample data",
            Actions =
            [
                new Kentico.Xperience.Admin.Base.Action(ActionType.Command)
                {
                    Label = "Generate",
                    Parameter = nameof(GenerateReportingSampleData),
                    ButtonColor = ButtonColor.Secondary,
                },
            ],
            Components =
            [
                new StringContentCardComponent
                {
                    Content = @"Run ""Generate digital marketing sample data"" first. Then this fills what the Dashboards examples read over the last 180 days:
                        form submissions with their activities, contact countries, Coffee samples page visits, store customers, orders and carts,
                        email statistics and members.
                        It also creates sample dashboards over that data. Running it again only tops up what is missing; it never deletes or changes data.",
                },
            ],
        });

        return base.ConfigurePage();
    }


    /// <summary>
    /// Generates the reporting sample data: gives the sample contacts countries, logs Coffee samples page visits, tops up each form's records with
    /// matching activities, creates store customers, orders and carts, email statistics and members, and creates the sample dashboards. Each step skips or tops up what an earlier
    /// run made. Writes to the database.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>A success message stating what was made, or an error message when the sample contacts are missing or a step fails.</returns>
    [PageCommand(Permission = SystemPermissions.VIEW)]
    public async Task<ICommandResponse> GenerateReportingSampleData(CancellationToken cancellationToken)
    {
        try
        {
            var sampleContacts = (await contacts.Get()
                .WhereEndsWith(nameof(ContactInfo.ContactEmail), DigitalMarketingGeneratorConstants.SAMPLE_CONTACTS_EMAIL_DOMAIN)
                .OrderBy(nameof(ContactInfo.ContactID))
                .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
                .ToList();

            if (sampleContacts.Count == 0)
            {
                return Response().AddErrorMessage(@"No sample contacts found. Run ""Generate digital marketing sample data"" first.");
            }

            var countryList = weightedCountries
                .Select(country => (Country: countries.Get(country.Name)!, country.Weight))
                .Where(country => country.Country is not null)
                .ToList();

            // The Coffee samples page gives the Dancing Goat website channel and language that the activities belong to.
            var coffeePageGuid = Guid.Parse(DigitalMarketingGeneratorConstants.COFFEE_SAMPLES_PAGE_GUID);
            var coffeePage = await webPages.GetAsync(coffeePageGuid, cancellationToken)
                ?? throw new InvalidOperationException("The Coffee samples page doesn't exist.");
            int channelId = (await websiteChannels.GetAsync(coffeePage.WebPageItemWebsiteChannelID, cancellationToken)).WebsiteChannelChannelID;
            int languageId = (await languages.GetAsync(DigitalMarketingGeneratorConstants.DEFAULT_LANGUAGE_NAME, cancellationToken)).ContentLanguageID;

            var summary = new List<string>
            {
                GiveCountries(sampleContacts, countryList),
                GiveStates(sampleContacts),
                await LogCoffeePageVisits(sampleContacts, coffeePageGuid, channelId, languageId, cancellationToken),
                await CreateFormSubmissions(sampleContacts, coffeePageGuid, channelId, cancellationToken),
                await CreateOrders(sampleContacts, countryList, cancellationToken),
                await CreateCarts(cancellationToken),
                await CreateEmailStatistics(cancellationToken),
                await CreateMembers(cancellationToken),
                await new ReportingSampleDashboards(dashboards, forms).Create(channelId, cancellationToken),
            };

            return Response().AddSuccessMessage(string.Join(" ", summary));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reporting sample data generation failed.");

            return Response().AddErrorMessage("Reporting sample data generator failed. See the event log for details.");
        }
    }


    /// <summary>Gives each sample contact without a country one from the weighted list. Writes to the database.</summary>
    /// <param name="sampleContacts">The sample contacts.</param>
    /// <param name="countryList">The countries found, with their weights.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private string GiveCountries(List<ContactInfo> sampleContacts, List<(CountryInfo Country, int Weight)> countryList)
    {
        var withoutCountry = sampleContacts.Where(contact => contact.ContactCountryID <= 0).ToList();
        if (countryList.Count == 0 || withoutCountry.Count == 0)
        {
            return "Contact countries: already set.";
        }

        foreach (var contact in withoutCountry)
        {
            contact.ContactCountryID = Pick(countryList).CountryID;
            contacts.Set(contact);
        }

        return $"Gave {withoutCountry.Count} contacts a country.";
    }


    /// <summary>Gives each sample contact in the USA without a state one of a few. Writes to the database.</summary>
    /// <param name="sampleContacts">The sample contacts, with their countries.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private string GiveStates(List<ContactInfo> sampleContacts)
    {
        int usa = countries.Get("USA")?.CountryID ?? 0;
        var stateList = weightedStates
            .Select(state => (State: states.Get(state.Name)!, state.Weight))
            .Where(state => state.State is not null)
            .ToList();
        var withoutState = sampleContacts.Where(contact => contact.ContactCountryID == usa && contact.ContactStateID <= 0).ToList();
        if (stateList.Count == 0 || withoutState.Count == 0)
        {
            return "Contact states: already set.";
        }

        foreach (var contact in withoutState)
        {
            contact.ContactStateID = Pick(stateList).StateID;
            contacts.Set(contact);
        }

        return $"Gave {withoutState.Count} contacts a state.";
    }


    /// <summary>
    /// Logs 1 to 3 visits of the Coffee samples page for 60% of the sample contacts, spread over the past 180 days. Skipped when an earlier run
    /// logged them. Writes to the database.
    /// </summary>
    /// <param name="sampleContacts">The sample contacts.</param>
    /// <param name="pageGuid">The Coffee samples page.</param>
    /// <param name="channelId">The Dancing Goat website channel's channel ID.</param>
    /// <param name="languageId">The English language's ID.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private async Task<string> LogCoffeePageVisits(List<ContactInfo> sampleContacts, Guid pageGuid, int channelId, int languageId, CancellationToken cancellationToken)
    {
        bool alreadyLogged = (await activities.Get()
            .TopN(1)
            .WhereEquals(nameof(ActivityInfo.ActivityType), PredefinedActivityType.PAGE_VISIT)
            .WhereEquals(nameof(ActivityInfo.ActivityComment), MARKER)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Any();
        if (alreadyLogged)
        {
            return "Coffee samples page visits: already logged.";
        }

        string url = (await webPageUrls.Retrieve(pageGuid, DigitalMarketingGeneratorConstants.DEFAULT_LANGUAGE_NAME, cancellationToken: cancellationToken)).AbsoluteUrl;
        var visitors = Shuffled(sampleContacts).Take(sampleContacts.Count * 6 / 10);
        var visits = visitors
            .SelectMany(contact => Enumerable.Range(0, random.Next(1, 4)).Select(_ => new ActivityInfo
            {
                ActivityContactID = contact.ContactID,
                ActivityType = PredefinedActivityType.PAGE_VISIT,
                ActivityTitle = "Page visit 'Coffee Samples'",
                ActivityWebPageItemGUID = pageGuid,
                ActivityURL = url,
                ActivityCreated = PastMoment(),
                ActivityLanguageID = languageId,
                ActivityChannelID = channelId,
                ActivityComment = MARKER,
            }))
            .ToList();

        // Bulk insert, as Kentico's generator does: it skips activity processing, so no automation reacts to sample data.
        activities.BulkInsert(visits);

        return $"Logged {visits.Count} Coffee samples page visits.";
    }


    /// <summary>
    /// Tops up every form to <see cref="SUBMISSIONS_PER_FORM"/> records, each with a matching form submission activity. About one submitter in
    /// five submits the same form 2 to 6 times. The Coffee sample list is submitted only by visitors of the Coffee samples page, after their
    /// first visit. Writes to the database.
    /// </summary>
    /// <param name="sampleContacts">The sample contacts.</param>
    /// <param name="coffeePageGuid">The Coffee samples page.</param>
    /// <param name="channelId">The Dancing Goat website channel's channel ID.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private async Task<string> CreateFormSubmissions(List<ContactInfo> sampleContacts, Guid coffeePageGuid, int channelId, CancellationToken cancellationToken)
    {
        var countryNames = (await countries.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(country => country.CountryID, country => country.CountryDisplayName);
        var created = new List<string>();

        foreach (var form in await forms.Get().OrderBy(nameof(BizFormInfo.FormID)).GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
        {
            string className = classes.Get(form.FormClassID).ClassName;
            int missing = SUBMISSIONS_PER_FORM - BizFormItemProvider.GetItems(className).Count;
            if (missing <= 0)
            {
                continue;
            }

            bool isCoffeeForm = form.FormName == DigitalMarketingGeneratorConstants.COFFEE_SAMPLES_FORM_NAME;
            var pageGuid = Guid.Parse(form.FormName switch
            {
                DigitalMarketingGeneratorConstants.COFFEE_SAMPLES_FORM_NAME => DigitalMarketingGeneratorConstants.COFFEE_SAMPLES_PAGE_GUID,
                "DancingGoatContactUs" => CONTACTS_PAGE_GUID,
                _ => DigitalMarketingGeneratorConstants.HOME_PAGE_GUID,
            });
            string? url = null;
            if (await webPages.GetAsync(pageGuid, cancellationToken) is not null)
            {
                url = (await webPageUrls.Retrieve(pageGuid, DigitalMarketingGeneratorConstants.DEFAULT_LANGUAGE_NAME, cancellationToken: cancellationToken)).AbsoluteUrl;
            }

            // Each submitter with the earliest moment they may submit: after their first page visit for the funnel, any time otherwise.
            var submitters = isCoffeeForm ? await CoffeePageVisitors(sampleContacts, coffeePageGuid, cancellationToken) : [];
            if (submitters.Count == 0)
            {
                submitters = [.. Shuffled(sampleContacts).Select(contact => (contact, (DateTime?)null))];
            }

            var fields = FormHelper.GetFormInfo(className, false).GetFields(true, true)
                .Where(field => !field.PrimaryKey && !field.System)
                .ToList();
            var submissionActivities = new List<ActivityInfo>();

            // Form records keep the insert time given here instead of now.
            using (new CMSActionContext { UpdateSystemFields = false, SendEmails = false })
            {
                foreach (var (contact, earliest) in submitters)
                {
                    int times = random.NextDouble() < 0.2 ? random.Next(2, 7) : 1;
                    for (int i = 0; i < times && submissionActivities.Count < missing; i++)
                    {
                        var submitted = earliest is { } after ? MomentAfter(after) : PastMoment();
                        var item = BizFormItem.New(className);
                        foreach (var field in fields)
                        {
                            if (FieldValue(field, contact, countryNames.GetValueOrDefault(contact.ContactCountryID)) is { } value)
                            {
                                item.SetValue(field.Name, value);
                            }
                        }

                        item.FormInserted = submitted;
                        item.FormUpdated = submitted;
                        InsertWithoutActivity(item);

                        submissionActivities.Add(new ActivityInfo
                        {
                            ActivityContactID = contact.ContactID,
                            ActivityType = PredefinedActivityType.BIZFORM_SUBMIT,
                            ActivityItemID = form.FormID,
                            ActivityItemDetailID = item.ItemID,
                            ActivityTitle = $"Form submitted '{form.FormDisplayName}'",
                            ActivityURL = url,
                            ActivityCreated = submitted,
                            ActivityChannelID = channelId,
                            ActivityComment = MARKER,
                        });
                    }

                    if (submissionActivities.Count >= missing)
                    {
                        break;
                    }
                }
            }

            activities.BulkInsert(submissionActivities);
            created.Add($"{submissionActivities.Count} {form.FormDisplayName}");
        }

        return created.Count == 0
            ? "Form submissions: every form already has enough."
            : $"Created form submissions with their activities: {string.Join(", ", created)}.";
    }


    /// <summary>
    /// Inserts a form record without the activity Kentico logs for it, which would be dated now; this generator logs its own, dated in the past.
    /// Writes to the database.
    /// </summary>
    /// <param name="item">The form record.</param>
    private static void InsertWithoutActivity(BizFormItem item)
    {
        // Changed in memory only and put back, because other code may hold the same form object.
        var form = item.BizFormInfo;
        bool logsActivity = form.FormLogActivity;
        form.FormLogActivity = false;
        try
        {
            item.Insert();
        }
        finally
        {
            form.FormLogActivity = logsActivity;
        }
    }


    /// <summary>Finds 40% of the sample contacts who visited the Coffee samples page, each with their first visit. Reads the database.</summary>
    /// <param name="sampleContacts">The sample contacts.</param>
    /// <param name="pageGuid">The Coffee samples page.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>The visitors and the moment of their first visit; empty when nobody visited.</returns>
    private async Task<List<(ContactInfo Contact, DateTime? Earliest)>> CoffeePageVisitors(List<ContactInfo> sampleContacts, Guid pageGuid, CancellationToken cancellationToken)
    {
        var firstVisits = (await activities.Get()
            .Columns(nameof(ActivityInfo.ActivityContactID), nameof(ActivityInfo.ActivityCreated))
            .WhereEquals(nameof(ActivityInfo.ActivityType), PredefinedActivityType.PAGE_VISIT)
            .WhereEquals(nameof(ActivityInfo.ActivityWebPageItemGUID), pageGuid)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .GroupBy(visit => visit.ActivityContactID)
            .ToDictionary(group => group.Key, group => group.Min(visit => visit.ActivityCreated));

        var visitors = Shuffled(sampleContacts).Where(contact => firstVisits.ContainsKey(contact.ContactID)).ToList();

        return [.. visitors.Take(visitors.Count * 4 / 10).Select(contact => (contact, (DateTime?)firstVisits[contact.ContactID]))];
    }


    /// <summary>
    /// Creates store customers from 70 sample contacts, each with 1 to 4 orders over the past 180 days: items, billing address, payment and
    /// shipping method, and a status that depends on the order's age. Skipped when an earlier run created orders, or when the store has no order
    /// statuses, payment or shipping methods. Writes to the database.
    /// </summary>
    /// <param name="sampleContacts">The sample contacts, who become the customers.</param>
    /// <param name="countryList">The countries found, with their weights.</param>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private async Task<string> CreateOrders(List<ContactInfo> sampleContacts, List<(CountryInfo Country, int Weight)> countryList, CancellationToken cancellationToken)
    {
        bool alreadyCreated = (await orders.Get()
            .TopN(1)
            .WhereStartsWith(nameof(OrderInfo.OrderNumber), PREFIX)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Any();
        if (alreadyCreated)
        {
            return "Customers and orders: already created.";
        }

        var statuses = (await orderStatuses.Get().GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToDictionary(status => status.OrderStatusName, status => status.OrderStatusID);
        var payments = (await paymentMethods.Get().WhereTrue(nameof(PaymentMethodInfo.PaymentMethodEnabled)).GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).ToList();
        var shippings = (await shippingMethods.Get().WhereTrue(nameof(ShippingMethodInfo.ShippingMethodEnabled)).GetEnumerableTypedResultAsync(cancellationToken: cancellationToken)).ToList();
        string[] statusNames = ["Pending", "Processing", "PaymentReceived", "PaymentFailed", "Fulfilled"];
        if (countryList.Count == 0 || payments.Count == 0 || shippings.Count == 0 || !statusNames.All(statuses.ContainsKey))
        {
            return "Customers and orders: skipped, the store needs Dancing Goat's order statuses and countries, and an enabled payment and shipping method.";
        }

        int customerCount = 0;
        int orderCount = 0;

        // Orders keep the modified time given here instead of now.
        using (new CMSActionContext { UpdateTimeStamp = false, SendEmails = false })
        {
            foreach (var contact in Shuffled(sampleContacts).Take(70))
            {
                var orderTimes = Enumerable.Range(0, Pick([(1, 50), (2, 30), (3, 13), (4, 7)])).Select(_ => PastMoment()).Order().ToList();
                var customer = new CustomerInfo
                {
                    CustomerGUID = Guid.NewGuid(),
                    CustomerFirstName = contact.ContactFirstName,
                    CustomerLastName = contact.ContactLastName,
                    CustomerEmail = contact.ContactEmail,
                    CustomerCreatedWhen = orderTimes[0].AddMinutes(-random.Next(5, 60)),
                };
                customers.Set(customer);
                customerCount++;

                foreach (var created in orderTimes)
                {
                    orderCount++;
                    CreateOrder(orderCount, created, customer, Pick(countryList), statuses, payments, shippings);
                }
            }
        }

        return $"Created {customerCount} customers with {orderCount} orders.";
    }


    /// <summary>Creates one order with 1 to 3 items and a billing address. Writes to the database.</summary>
    /// <param name="number">The order's sequence number among the sample orders.</param>
    /// <param name="created">When the order was placed.</param>
    /// <param name="customer">The customer who placed it.</param>
    /// <param name="country">The billing country.</param>
    /// <param name="statuses">The order status IDs by code name.</param>
    /// <param name="payments">The enabled payment methods.</param>
    /// <param name="shippings">The enabled shipping methods.</param>
    private void CreateOrder(int number, DateTime created, CustomerInfo customer, CountryInfo country, Dictionary<string, int> statuses,
        List<PaymentMethodInfo> payments, List<ShippingMethodInfo> shippings)
    {
        // Older orders are mostly fulfilled; recent ones are still on their way. A few payments fail at any age.
        string status = (Failed: random.NextDouble() < 0.05, Old: (DateTime.Now - created).TotalDays > 14) switch
        {
            (Failed: true, _) => "PaymentFailed",
            (_, Old: true) => Pick([("Fulfilled", 90), ("PaymentReceived", 10)]),
            _ => Pick([("Pending", 30), ("PaymentReceived", 25), ("Processing", 25), ("Fulfilled", 20)]),
        };
        var payment = payments[random.Next(payments.Count)];
        var shipping = shippings[random.Next(shippings.Count)];
        var items = Enumerable.Range(0, random.Next(1, 4))
            .Select(_ => (Product: products[random.Next(products.Length)], Quantity: random.Next(1, 4)))
            .ToList();
        decimal subtotal = items.Sum(item => item.Product.Price * item.Quantity);
        decimal tax = Math.Round(subtotal * DancingGoatTaxRateConstants.TAX_RATE / 100m, 2);

        var order = new OrderInfo
        {
            OrderGUID = Guid.NewGuid(),
            OrderNumber = $"{PREFIX}{number:D4}",
            OrderCreatedWhen = created,
            OrderModifiedWhen = created,
            OrderOrderStatusID = statuses[status],
            OrderCustomerID = customer.CustomerID,
            OrderPaymentMethodID = payment.PaymentMethodID,
            OrderPaymentMethodDisplayName = payment.PaymentMethodDisplayName,
            OrderShippingMethodID = shipping.ShippingMethodID,
            OrderShippingMethodDisplayName = shipping.ShippingMethodDisplayName,
            OrderShippingMethodPrice = shipping.ShippingMethodPrice,
            OrderTotalPrice = subtotal,
            OrderTotalTax = tax,
            OrderTotalShipping = shipping.ShippingMethodPrice,
            OrderGrandTotal = subtotal + tax + shipping.ShippingMethodPrice,
        };
        orders.Set(order);

        foreach (var (product, quantity) in items)
        {
            orderItems.Set(new OrderItemInfo
            {
                OrderItemGUID = Guid.NewGuid(),
                OrderItemOrderID = order.OrderID,
                OrderItemSKU = product.Sku,
                OrderItemName = product.Name,
                OrderItemQuantity = quantity,
                OrderItemUnitPrice = product.Price,
                OrderItemTotalPrice = product.Price * quantity,
                OrderItemTaxRate = DancingGoatTaxRateConstants.TAX_RATE,
                OrderItemTotalTax = Math.Round(product.Price * quantity * DancingGoatTaxRateConstants.TAX_RATE / 100m, 2),
            });
        }

        orderAddresses.Set(new OrderAddressInfo
        {
            OrderAddressGUID = Guid.NewGuid(),
            OrderAddressOrderID = order.OrderID,
            OrderAddressFirstName = customer.CustomerFirstName,
            OrderAddressLastName = customer.CustomerLastName,
            OrderAddressEmail = customer.CustomerEmail,
            OrderAddressLine1 = $"{random.Next(1, 999)} {streets[random.Next(streets.Length)]}",
            OrderAddressCity = cities[random.Next(cities.Length)],
            OrderAddressZip = random.Next(10000, 99999).ToString(System.Globalization.CultureInfo.InvariantCulture),
            OrderAddressCountryID = country.CountryID,
        });
    }


    /// <summary>
    /// Creates 50 anonymous, empty shopping carts last changed over the past 180 days. Skipped when an earlier run created them. Writes to the database.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private async Task<string> CreateCarts(CancellationToken cancellationToken)
    {
        bool alreadyCreated = (await carts.Get()
            .TopN(1)
            .WhereStartsWith(nameof(ShoppingCartInfo.ShoppingCartUniqueIdentifier), PREFIX)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .Any();
        if (alreadyCreated)
        {
            return "Carts: already created.";
        }

        // Carts keep the modified time given here instead of now.
        using (new CMSActionContext { UpdateTimeStamp = false })
        {
            for (int i = 0; i < 50; i++)
            {
                var cart = new ShoppingCartInfo
                {
                    ShoppingCartGUID = Guid.NewGuid(),
                    ShoppingCartUniqueIdentifier = $"{PREFIX}{Guid.NewGuid():N}",
                    ShoppingCartModifiedWhen = PastMoment(),
                };
                cart.StoreShoppingCartDataModel(new ShoppingCartDataModel());
                carts.Set(cart);
            }
        }

        return "Created 50 carts.";
    }


    /// <summary>
    /// Records what happened to the site's emails over the past 180 days, as Kentico records real sendings: each regular email sent once to
    /// 400 recipients, the other emails a few times a day, with opens, clicks, bounces and unsubscriptions. Kentico's statistics task then counts
    /// them for each email's Statistics page. Skipped when the site has email statistics. Writes to the database.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private async Task<string> CreateEmailStatistics(CancellationToken cancellationToken)
    {
        if (await emailHits.Get().GetCountAsync(cancellationToken) > 0)
        {
            return "Email statistics: already there.";
        }

        var emails = (await emailConfigurations.Get()
            .OrderBy(nameof(EmailConfigurationInfo.EmailConfigurationID))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .ToList();
        var regular = emails.Where(email => email.EmailConfigurationPurpose == EmailPurpose.Regular).ToList();
        var hits = new List<EmailStatisticsHitsInfo>();

        // A regular email goes out once, so the regular emails are spread over the period; the others go out whenever a visitor triggers them.
        for (int index = 0; index < regular.Count; index++)
        {
            var sent = DateTime.Today.AddDays(-MAX_DAYS_AGO * (index + 1) / (regular.Count + 1)).AddHours(9);
            for (int recipient = 0; recipient < REGULAR_RECIPIENTS; recipient++)
            {
                hits.AddRange(Mailout(regular[index].EmailConfigurationID, sent.AddSeconds(recipient), regularRates));
            }
        }

        foreach (var email in emails.Except(regular))
        {
            for (int day = MAX_DAYS_AGO; day >= 0; day--)
            {
                for (int message = random.Next(4); message > 0; message--)
                {
                    var sent = DateTime.Today.AddDays(-day).AddMinutes(random.Next(24 * 60));
                    if (sent <= DateTime.Now)
                    {
                        hits.AddRange(Mailout(email.EmailConfigurationID, sent, triggeredRates));
                    }
                }
            }
        }

        emailHits.BulkInsert(hits);

        return $"Recorded {hits.Count(hit => hit.EmailStatisticsHitsType == EmailStatisticsHitsType.Sent)} sent emails with their opens and clicks.";
    }


    /// <summary>
    /// Gives the records of one email to one recipient: sent, then either bounced, or opened (sometimes twice) and perhaps clicked and
    /// unsubscribed from. Records later than now are left out.
    /// </summary>
    /// <param name="emailId">The email's configuration ID.</param>
    /// <param name="sent">When it was sent.</param>
    /// <param name="rates">How likely each thing is.</param>
    /// <returns>The records, not yet saved.</returns>
    private List<EmailStatisticsHitsInfo> Mailout(int emailId, DateTime sent, EmailRates rates)
    {
        byte[] bytes = new byte[16];
        random.NextBytes(bytes);
        var mailout = new Guid(bytes);
        var hits = new List<EmailStatisticsHitsInfo>();

        void Add(EmailStatisticsHitsType type, DateTime time) => hits.Add(new EmailStatisticsHitsInfo
        {
            EmailStatisticsHitsEmailConfigurationID = emailId,
            EmailStatisticsHitsMailoutGUID = mailout,
            EmailStatisticsHitsType = type,
            EmailStatisticsHitsTime = time,
            EmailStatisticsHitsIsProcessed = false,
        });

        Add(EmailStatisticsHitsType.Sent, sent);
        if (random.NextDouble() < rates.Bounce)
        {
            Add(EmailStatisticsHitsType.HardBounce, sent.AddMinutes(2));
        }
        else if (random.NextDouble() < rates.Open)
        {
            // Most opens come within hours; a few come days later.
            var opened = sent + TimeSpan.FromHours(72 * Math.Pow(random.NextDouble(), 3));
            Add(EmailStatisticsHitsType.Open, opened);
            if (random.NextDouble() < 0.3)
            {
                Add(EmailStatisticsHitsType.Open, opened.AddHours(random.Next(1, 48)));
            }

            if (random.NextDouble() < rates.Click)
            {
                Add(EmailStatisticsHitsType.Click, opened.AddMinutes(random.Next(1, 30)));
            }

            if (random.NextDouble() < rates.Unsubscribe)
            {
                Add(EmailStatisticsHitsType.Unsubscribe, opened.AddMinutes(random.Next(1, 30)));
            }
        }

        hits.RemoveAll(hit => hit.EmailStatisticsHitsTime > DateTime.Now);

        return hits;
    }


    /// <summary>
    /// Tops up the sample members to 150, registered over the past 180 days with more in recent months. One in eight signed up with an outside
    /// account and one in twenty is disabled. They have no password, so nobody can sign in as them. Writes to the database.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the request ends.</param>
    /// <returns>What the step did, as a sentence.</returns>
    private async Task<string> CreateMembers(CancellationToken cancellationToken)
    {
        int existing = await members.Get().WhereEndsWith(nameof(MemberInfo.MemberEmail), MEMBER_EMAIL_DOMAIN).GetCountAsync(cancellationToken);
        if (existing >= SAMPLE_MEMBERS)
        {
            return "Sample members: already created.";
        }

        for (int number = existing + 1; number <= SAMPLE_MEMBERS; number++)
        {
            // 1 - sqrt(u) makes recent days more likely than old ones, so registrations grow over the period.
            double daysAgo = MAX_DAYS_AGO * (1 - Math.Sqrt(random.NextDouble()));
            members.Set(new MemberInfo
            {
                MemberName = $"sample-member-{number:000}",
                MemberEmail = $"member{number:000}{MEMBER_EMAIL_DOMAIN}",
                MemberGuid = Guid.NewGuid(),
                MemberEnabled = random.NextDouble() >= 0.05,
                MemberIsExternal = random.NextDouble() < 0.125,
                MemberCreated = DateTime.Now.AddDays(-daysAgo),
            });
        }

        return $"Created {SAMPLE_MEMBERS - existing} sample members.";
    }


    /// <summary>Gives a plausible value for a form field, chosen by the field's column name.</summary>
    /// <param name="field">The form field.</param>
    /// <param name="contact">The contact who submits the form.</param>
    /// <param name="countryName">The contact's country name, or null.</param>
    /// <returns>The value; null to leave an optional field empty.</returns>
    private object? FieldValue(FormFieldInfo field, ContactInfo contact, string? countryName)
    {
        bool Is(string suffix) => field.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

        return field switch
        {
            _ when Is("FirstName") => contact.ContactFirstName,
            _ when Is("LastName") => contact.ContactLastName,
            _ when Is("Email") => contact.ContactEmail,
            _ when Is("Message") => messages[random.Next(messages.Length)],
            _ when Is("Address") => $"{random.Next(1, 999)} {streets[random.Next(streets.Length)]}",
            _ when Is("City") => cities[random.Next(cities.Length)],
            _ when Is("ZIPCode") || Is("Zip") => random.Next(10000, 99999).ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ when Is("Country") => countryName ?? "USA",
            // Any other required text field gets a placeholder; optional and non-text fields stay empty.
            { AllowEmpty: false, DataType: FieldDataType.Text or FieldDataType.LongText } => "Sample",
            _ => null,
        };
    }


    /// <summary>
    /// Picks a moment in the past 180 days, between 8:00 and 21:00. Recent days are likelier, weekdays carry most of the data, and one week
    /// about seven weeks ago has a campaign peak, so line charts have shape.
    /// </summary>
    /// <returns>The moment, never in the future.</returns>
    private DateTime PastMoment()
    {
        while (true)
        {
            int daysAgo = random.NextDouble() < 0.1
                ? random.Next(45, 52)
                : (int)(MAX_DAYS_AGO * Math.Pow(random.NextDouble(), 1.5));
            var moment = DateTime.Today.AddDays(-daysAgo).AddMinutes(random.Next(8 * 60, 21 * 60));

            // Keep 4 in 10 weekend picks.
            bool isWeekend = moment.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            if (moment < DateTime.Now && (!isWeekend || random.NextDouble() < 0.4))
            {
                return moment;
            }
        }
    }


    /// <summary>Picks a moment between a given moment and now, most likely soon after it.</summary>
    /// <param name="after">The earliest moment.</param>
    /// <returns>The moment.</returns>
    private DateTime MomentAfter(DateTime after) => after + ((DateTime.Now - after) * Math.Pow(random.NextDouble(), 3));


    /// <summary>Picks one item, each as likely as its weight.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="weighted">The items with their weights; must not be empty.</param>
    /// <returns>The picked item.</returns>
    private T Pick<T>(IReadOnlyList<(T Item, int Weight)> weighted)
    {
        int roll = random.Next(weighted.Sum(entry => entry.Weight));
        foreach (var (item, weight) in weighted)
        {
            if ((roll -= weight) < 0)
            {
                return item;
            }
        }

        return weighted[^1].Item;
    }


    /// <summary>Gives the items in a random order, without changing the list.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items.</param>
    /// <returns>A shuffled copy.</returns>
    private T[] Shuffled<T>(IEnumerable<T> items)
    {
        var copy = items.ToArray();
        random.Shuffle(copy);

        return copy;
    }


    /// <summary>How likely each thing is to happen to an email sent to one recipient.</summary>
    /// <param name="Bounce">The share that bounce.</param>
    /// <param name="Open">The share of delivered emails that are opened.</param>
    /// <param name="Click">The share of opened emails that are clicked.</param>
    /// <param name="Unsubscribe">The share of opened emails whose recipient unsubscribes.</param>
    private readonly record struct EmailRates(double Bounce, double Open, double Click, double Unsubscribe);
}
