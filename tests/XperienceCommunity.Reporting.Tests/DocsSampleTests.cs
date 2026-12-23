using System.Text.RegularExpressions;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>
/// The C# samples of the documentation site against the example site's code, which the build compiles: a page whose sample no longer
/// matches the code fails here.
/// </summary>
public partial class DocsSampleTests
{
    /// <summary>The folder, relative to the repository root, that holds the files the samples are cut from.</summary>
    private const string SamplesFolder = "examples/DancingGoat/Reporting/Docs";

    /// <summary>Gives every sample the documentation shows: the page, the sample file, the region name and the code block.</summary>
    /// <returns>One row per tagged code block.</returns>
    public static TheoryData<string, string, string, string> Samples()
    {
        var samples = new TheoryData<string, string, string, string>();
        foreach (string page in Pages())
        {
            foreach (Match match in TaggedBlock().Matches(File.ReadAllText(page)))
            {
                samples.Add(Path.GetRelativePath(RepositoryRoot, page), match.Groups["file"].Value, match.Groups["name"].Value, Normalize(match.Groups["code"].Value));
            }
        }

        return samples;
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void A_documented_sample_matches_its_region_of_the_compiled_code(string page, string file, string name, string code)
    {
        string path = Path.Combine(RepositoryRoot, SamplesFolder, file);
        Assert.True(File.Exists(path), $"{page}: the sample file {file} doesn't exist.");

        string[] lines = Normalize(File.ReadAllText(path)).Split('\n');
        int start = Array.FindIndex(lines, line => line.Trim() == $"// docs:start {name}");
        int end = Array.FindIndex(lines, line => line.Trim() == $"// docs:end {name}");
        Assert.True(start >= 0 && end > start, $"{page}: {file} has no region '{name}' between '// docs:start {name}' and '// docs:end {name}'.");

        Assert.Equal(Dedent(lines[(start + 1)..end]), code);
    }

    [Fact]
    public void Every_csharp_block_of_the_documentation_is_a_tagged_sample()
    {
        var untagged = Pages()
            .Select(page => (Page: Path.GetRelativePath(RepositoryRoot, page), Text: File.ReadAllText(page)))
            .Where(page => CsharpFence().Matches(page.Text).Count != TaggedBlock().Matches(page.Text).Count)
            .Select(page => page.Page)
            .ToList();

        Assert.Empty(untagged);
    }

    /// <summary>Gets the repository root: the nearest folder above the test's output that holds the solution file.</summary>
    internal static string RepositoryRoot { get; } = FindRepositoryRoot();

    /// <summary>Lists the documentation's Markdown pages.</summary>
    /// <returns>Full paths of every <c>.md</c> file under <c>docs</c>.</returns>
    private static IEnumerable<string> Pages() => Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "docs"), "*.md", SearchOption.AllDirectories);

    /// <summary>Finds the repository root from the test's output folder.</summary>
    /// <returns>The folder that holds <c>XperienceCommunity.Reporting.slnx</c>.</returns>
    /// <exception cref="InvalidOperationException">When no folder above the output holds the solution file.</exception>
    private static string FindRepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "XperienceCommunity.Reporting.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("The repository root wasn't found above the test output folder.");
    }

    /// <summary>Unifies line endings and drops trailing whitespace at the end of the text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with <c>\n</c> line endings.</returns>
    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();

    /// <summary>
    /// Removes the indentation every non-blank line of a region shares, so a region inside a class reads as the page shows it. Preprocessor
    /// directives, which the formatter keeps at the start of the line, don't count.
    /// </summary>
    /// <param name="lines">The region's lines, without its markers.</param>
    /// <returns>The lines joined with <c>\n</c>.</returns>
    private static string Dedent(string[] lines)
    {
        int indent = lines.Where(line => line.Trim().Length > 0 && !line.StartsWith('#')).Select(line => line.Length - line.TrimStart().Length).DefaultIfEmpty(0).Min();
        return string.Join('\n', lines.Select(line => line.Length - line.TrimStart().Length >= indent ? line[indent..] : line.TrimStart())).TrimEnd();
    }

    /// <summary>Matches a sample tag, <c>&lt;!-- sample: File.cs#name --&gt;</c>, and the C# code block right after it.</summary>
    [GeneratedRegex(@"<!-- sample: (?<file>[^#\s]+)#(?<name>[\w-]+) -->\r?\n```csharp\r?\n(?<code>.*?)\r?\n```", RegexOptions.Singleline)]
    private static partial Regex TaggedBlock();

    /// <summary>Matches the opening fence of a C# code block.</summary>
    [GeneratedRegex(@"^```csharp\s*$", RegexOptions.Multiline)]
    private static partial Regex CsharpFence();
}
