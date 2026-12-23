using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using XperienceCommunity.Reporting.Registration;

namespace XperienceCommunity.Reporting.Tests;

/// <summary>The texts people read come from the resource files, in the reader's language.</summary>
public partial class LocalizationTests
{
    private const string Library = "src/XperienceCommunity.Reporting";

    // Bug: a mistyped key shows people the key instead of a text; a key nothing uses is translated for nothing.
    [Fact]
    public void Every_server_text_exists_and_is_used()
    {
        string code = Read(Library, "*.cs");
        var keys = Keys("ReportingResources.resx");

        Assert.Empty(ServerCalls().Matches(code).Concat(Expressions().Matches(code)).Select(match => match.Groups[1].Value).Except(keys));
        Assert.DoesNotContain(keys, key => !code.Contains($"\"{key}\"", StringComparison.Ordinal) && !code.Contains($"reporting.{key}$", StringComparison.Ordinal));
    }

    // Bug: as above, for the dashboard in the browser; or a counted text lacks its singular or plural.
    [Fact]
    public void Every_browser_text_exists_and_is_used()
    {
        string code = Read($"{Library}/Admin/Client/src", "*.ts*");
        var keys = Keys("ReportingClientResources.resx");
        var plurals = keys.Where(key => key.EndsWith("_other", StringComparison.Ordinal)).Select(key => key[..^"_other".Length]).ToHashSet();
        var calls = ClientCalls().Matches(code).Select(match => match.Groups[1].Value).ToHashSet();

        Assert.DoesNotContain(calls, key => plurals.Contains(key) ? !keys.Contains($"{key}_one") : !keys.Contains(key));
        Assert.Empty(keys.Select(key => Plural().Replace(key, string.Empty)).Except(calls));
    }

    // Bug: a check at startup asks for a translated name before Kentico can give one, and no site with the library starts.
    [Fact]
    public void The_registrations_are_read_before_Kentico_starts() => Assert.Null(StartKentico.BeforeStart);

    // Bug: a site's translation is ignored, for the library's own names or for those a developer registered with a key.
    [Theory]
    [InlineData("{$xperiencecommunity.reporting.sources.members.displayname$}", "Mitglieder")]
    [InlineData("{$tests.city$}", "Stadt")]
    [InlineData("City", "City")]
    public void A_registered_name_shows_in_the_readers_language(string registered, string shown)
    {
        using var german = new Language("de-DE");

        Assert.Equal(shown, new ReportFilterRegistration("Tests.Any", registered, typeof(ChannelFilter)).DisplayName);
    }

    // Bug: a site's own wording for one of the library's English texts is ignored.
    [Fact]
    public void A_sites_own_English_text_replaces_the_librarys() =>
        Assert.Equal("Where visitors came from", ReportingText.Get("sources.activities.referringsite"));

    // Bug: a language a site translated only in part shows keys for the rest.
    [Fact]
    public void A_text_without_a_translation_shows_in_English()
    {
        using var german = new Language("de-DE");

        Assert.Equal("Orders", ReportingText.Get("sources.orders.displayname"));
    }

    // Bug: a translation with a placeholder too many stops the email or page that uses it.
    [Fact]
    public void A_translation_with_wrong_placeholders_falls_back_to_English()
    {
        using var german = new Language("de-DE");

        Assert.Equal("vs previous period (12)", ReportingText.Get("email.change.previous", "12"));
    }

    // Bug: the cache is shared by every user, so someone gets the labels of whoever opened the dashboard first, in another language.
    [Fact]
    public async Task A_cached_result_is_not_shown_to_someone_with_another_language()
    {
        using var harness = new LoaderHarness();
        harness.Tiles.Add(1);
        await harness.Load();

        using (new Language("de-DE"))
        {
            await harness.Load();
        }

        await harness.Load();

        Assert.Equal(2, harness.Probe.Calls);
    }

    /// <summary>Reads the source files of a folder, without build output, packages and tests.</summary>
    /// <param name="folder">The folder, from the repository root.</param>
    /// <param name="pattern">The files to read.</param>
    /// <returns>Their text, one after another.</returns>
    private static string Read(string folder, string pattern) => string.Join('\n', Directory
        .EnumerateFiles(Path.Combine(DocsSampleTests.RepositoryRoot, folder), pattern, SearchOption.AllDirectories)
        .Where(file => !Skipped().IsMatch(file))
        .Select(File.ReadAllText));

    /// <summary>Reads the keys of one of the library's resource files.</summary>
    /// <param name="file">The file's name.</param>
    /// <returns>The keys without the library's prefix.</returns>
    private static HashSet<string> Keys(string file) => XDocument.Load(Path.Combine(DocsSampleTests.RepositoryRoot, Library, "Localization", file))
        .Root!.Elements("data").Select(data => data.Attribute("name")!.Value[ReportingText.Prefix.Length..]).ToHashSet();

    [GeneratedRegex(@"ReportingText\.Get\(\s*""([^""]+)""")]
    private static partial Regex ServerCalls();

    [GeneratedRegex(@"\{\$xperiencecommunity\.reporting\.([\w.-]+)\$\}")]
    private static partial Regex Expressions();

    [GeneratedRegex(@"\b(?:text|keyOf)\(""([^""]+)""")]
    private static partial Regex ClientCalls();

    [GeneratedRegex("_(?:one|other)$")]
    private static partial Regex Plural();

    [GeneratedRegex(@"[\\/](?:bin|obj|node_modules|dist)[\\/]|\.test\.ts$|testTexts\.ts$")]
    private static partial Regex Skipped();

    /// <summary>Makes a language the current one, as the admin does for a user, until it is disposed.</summary>
    private sealed class Language : IDisposable
    {
        private readonly CultureInfo before = CultureInfo.CurrentUICulture;

        /// <summary>Switches to a language.</summary>
        /// <param name="code">Its culture code.</param>
        public Language(string code) => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(code);

        /// <summary>Switches back.</summary>
        public void Dispose() => CultureInfo.CurrentUICulture = before;
    }
}
