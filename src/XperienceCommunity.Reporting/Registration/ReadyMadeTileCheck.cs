using CMS.Helpers;

using Microsoft.Extensions.Options;

using XperienceCommunity.Reporting.Layout;

namespace XperienceCommunity.Reporting.Registration;

/// <summary>Checks the ready-made tiles when the host starts, by the rules of tiles in dashboards that code creates, and the names of excluded data sources and widgets.</summary>
/// <param name="registry">The registered data sources and widgets.</param>
/// <param name="layoutRules">Checks the sizes.</param>
internal sealed class ReadyMadeTileCheck(ReportRegistry registry, TileLayoutRules layoutRules) : IValidateOptions<ReportingOptions>
{
    /// <summary>Checks every ready-made tile and every excluded identifier.</summary>
    /// <param name="name">Not used: the options have no name.</param>
    /// <param name="options">The options with the tiles.</param>
    /// <returns>Success, or every problem, each naming its tile or identifier.</returns>
    public ValidateOptionsResult Validate(string? name, ReportingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var tiles = options.ReadyMadeTiles.Where(tile => tile is not null).ToList();
        List<string> problems =
        [
            .. tiles.SelectMany(tile => FindProblems(tile).Select(problem => $"Ready-made tile '{tile.Identifier}': {problem}")),
            .. tiles.GroupBy(tile => tile.Identifier, StringComparer.OrdinalIgnoreCase)
                .Where(same => same.Count() > 1)
                .Select(same => $"Ready-made tile '{same.Key}': the identifier is used more than once."),
            .. options.Excluded.Where(identifier => registry.FindComponent(identifier) is null)
                .Select(identifier => $"Exclude names '{identifier}', which is not a registered data source or widget."),
        ];
        if (tiles.Count < options.ReadyMadeTiles.Count)
        {
            problems.Add("The list of ready-made tiles holds a null.");
        }

        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }

    /// <summary>Checks one tile.</summary>
    /// <param name="tile">The ready-made tile.</param>
    /// <returns>A description of each problem; none when it can be added to a dashboard.</returns>
    private IEnumerable<string> FindProblems(ReadyMadeTile tile)
    {
        if (string.IsNullOrEmpty(tile.Identifier) || !ValidationHelper.IsCodeName(tile.Identifier, false))
        {
            yield return "The identifier is not a valid code name.";
        }

        if (string.IsNullOrWhiteSpace(tile.Group))
        {
            yield return "The group is empty.";
        }

        var component = string.IsNullOrEmpty(tile.ComponentIdentifier) ? null : registry.FindComponent(tile.ComponentIdentifier);
        var (width, height) = (tile.Width ?? component?.DefaultWidth ?? 1, tile.Height ?? component?.DefaultHeight ?? 1);
        var definition = new TileDefinition(tile.ComponentIdentifier, tile.Title, 0, 0, width, height)
        {
            Description = tile.Description,
            View = tile.View,
            Properties = tile.Properties,
            ExtenderProperties = tile.ExtenderProperties,
        };
        string? problem = DashboardProvisioner.FindProblem(definition, registry)
            ?? DashboardProvisioner.FindProblem(definition with { Title = tile.TitleFor(customerDataPlatform: true) }, registry);
        if (problem is not null)
        {
            yield return problem;
        }

        if (component is null)
        {
            yield break;
        }

        if (component.Schema is not null && tile.View is null)
        {
            yield return "It has no view, so a tile made from it would ask to be configured.";
        }

        if (layoutRules.FindProblem([new TilePlacement(0, 0, 0, width, height)], new Dictionary<int, string> { [0] = component.Identifier },
            _ => $"of {width} × {height}") is { } sizeProblem)
        {
            yield return sizeProblem;
        }
    }
}
