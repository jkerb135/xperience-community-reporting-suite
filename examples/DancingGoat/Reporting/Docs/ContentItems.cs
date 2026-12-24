#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using CMS.ContentEngine;

using DancingGoat.Models;
using DancingGoat.Reporting.Docs;

using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.Websites.UIPages;

using XperienceCommunity.Reporting;

// docs:start articles-registration
[assembly: RegisterReportDataSource<ArticlesSource>(
    "DancingGoat.Articles",
    "Articles",
    Description = "This data source reports published English articles by publish date, with or without a description for search engines.",
    IconName = Icons.Newspaper)]
// docs:end articles-registration

namespace DancingGoat.Reporting.Docs;

// docs:start articles-source
/// <summary>The site's published articles, read with Kentico's content item query; the library groups and counts them as each tile's view asks.</summary>
/// <param name="executor">Runs content item queries.</param>
[RecordsPermission(WebPagesApplication.IDENTIFIER)]
public sealed class ArticlesSource(IContentQueryExecutor executor) : RowReportDataSource<ArticlePage>
{
    /// <summary>Offers the publish date, whether the article has a description for search engines, a count, and the titles as detail rows.</summary>
    /// <param name="source">Collects the fields.</param>
    public override void Describe(RowReportDataSourceBuilder<ArticlePage> source) => source
        .TimeDimension("Published", "Published", article => article.ArticlePagePublishDate)
        .Dimension("HasDescription", "Has a search description", article => !string.IsNullOrWhiteSpace(article.SEOFieldsDescription), ReportDimensionType.Boolean)
        .Count("Articles", "Articles")
        .Column("Title", "Title", article => article.ArticleTitle)
        .Column("Published", "Published", article => article.ArticlePagePublishDate);

    /// <summary>Loads every published English article, those only signed-in members can read included. Reads the database.</summary>
    /// <param name="context">The range; not used, because the library leaves out the articles outside it.</param>
    /// <param name="settings">The tile's settings; there are none.</param>
    /// <param name="cancellationToken">Canceled when the tile times out or the request ends.</param>
    /// <returns>The articles, with only the columns that <see cref="Describe"/> reads.</returns>
    public override Task<IEnumerable<ArticlePage>> Load(ReportContext context, NoReportSettings settings, CancellationToken cancellationToken)
    {
        var query = new ContentItemQueryBuilder()
            .ForContentType(ArticlePage.CONTENT_TYPE_NAME, parameters => parameters
                .Columns(nameof(ArticlePage.ArticleTitle), nameof(ArticlePage.ArticlePagePublishDate), nameof(ArticlePage.SEOFieldsDescription))
                .TopN(MaxRows + 1))
            .InLanguage("en", useLanguageFallbacks: false);

        // Tiles also load in the scheduled email task, where there is no request to take the language or preview mode from, so the query states them.
        return executor.GetMappedResult<ArticlePage>(query, new ContentQueryExecutionOptions { ForPreview = false, IncludeSecuredItems = true }, cancellationToken);
    }
}
// docs:end articles-source
