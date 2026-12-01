using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace SkathIO.Rogue.Generator.Tests;

/// <summary>
/// The 3.0.0 release notes and its readiness. 3.0.0 is a major release because it removes the
/// net8.0 build. What was under [Unreleased] sits in a dated "## [3.0.0]" section directly below an
/// empty [Unreleased] and above 2.0.0, with compare links in the Keep a Changelog form. Each
/// "old→new" dependency claim names 2.0.0's pin on the left and this branch's pin on the right. The
/// runtime packages target what the notes say. The newest committed benchmark run is newer than
/// 2.0.0 and ran on .NET 11.
/// </summary>
public sealed class Release300RulesTests
{
    private const string Changelog = "CHANGELOG.md";
    private const string PreparedOn = "2026-12-01";
    private const string Released200On = "2026-11-22";
    private const string Repo = "https://github.com/skathio/rogue";

    // What 2.0.0 pinned in Directory.Packages.props (tag v2.0.0), for the left side of each claim.
    private static readonly Dictionary<string, string> _pins200 = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Microsoft.Extensions.DependencyInjection.Abstractions"] = "10.0.14",
        ["Microsoft.Extensions.Logging.Abstractions"] = "10.0.14",
        ["Microsoft.Extensions.Hosting.Abstractions"] = "10.0.14",
        ["Microsoft.Data.SqlClient"] = "7.1.2",
        ["Npgsql"] = "10.0.3",
        ["RabbitMQ.Client"] = "7.2.2",
    };

    // The Microsoft.Extensions packages the runtime packages depend on: what "Microsoft.Extensions.*" stands for.
    private static readonly string[] _extensionsDependencies =
    {
        "Microsoft.Extensions.DependencyInjection.Abstractions",
        "Microsoft.Extensions.Logging.Abstractions",
        "Microsoft.Extensions.Hosting.Abstractions",
    };

    // ── Section layout ────────────────────────────────────────────────────────────────

    [Fact]
    public void Unreleased_IsEmpty_And300_IsTheNextRelease_Above200()
    {
        string[] headings = ReleaseHeadings();

        Assert.Equal("## [Unreleased]", headings[0]);
        Assert.Matches(@"^## \[3\.0\.0\] - \d{4}-\d{2}-\d{2}$", headings[1]);
        Assert.StartsWith("## [2.0.0] - ", headings[2], StringComparison.Ordinal);
        Match unreleased = Regex.Match(Text(), @"(?ms)^## \[Unreleased\]\s*$(?<body>.*?)(?=^## \[)");
        Assert.True(unreleased.Success && unreleased.Groups["body"].Value.Trim().Length == 0, "[Unreleased] is not empty.");
    }

    [Theory]
    [InlineData("[Unreleased]: " + Repo + "/compare/v3.0.0...HEAD")]
    [InlineData("[3.0.0]: " + Repo + "/compare/v2.0.0...v3.0.0")]
    public void TheCompareLink_IsPresent(string link)
    {
        Assert.Contains(link, Lines(Text()));
    }

    [Fact]
    public void TheReleaseDate_IsNotBeforeThePrep_NorAfterTheCommitThatHoldsIt()
    {
        DateOnly date = ReleaseDate();
        Assert.True(date >= Day(PreparedOn), "The 3.0.0 date is before the release was prepared.");

        string committed = Git("log", "-1", "--format=%cs", "--", Changelog).Trim();
        Assert.False(committed.Length == 0, "CHANGELOG.md has no commit.");
        Assert.True(date <= Day(committed), "The 3.0.0 date is after the commit date " + committed + ".");
    }

    [Fact]
    public void The300Section_CarriesNoPlanningIds()
    {
        string[] found = Regex.Matches(Release(), @"\b(?:PD|NFR|FR|D)-[A-Z]*-?\d+\b|\.somi\b").Select(static m => m.Value).ToArray();

        Assert.True(found.Length == 0, "The 3.0.0 section cites local planning ids: " + string.Join(", ", found));
    }

    // ── The breaking change ───────────────────────────────────────────────────────────

    [Fact]
    public void The300Section_RecordsTheNet8DropAsBreaking_AndUnderRemoved()
    {
        string release = Release();

        Assert.Matches(@"\*\*Breaking:\*\* every runtime package now targets `net10\.0` and `net11\.0`", release);
        Assert.Contains("`net8.0`", Section(release, "### Removed"), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryPackableProject_TargetsWhatTheNotesSay()
    {
        string[] wrong = RepoFiles.PackableProjects()
            .Select(static p => (Project: Path.GetFileName(p), Targets: Targets(File.ReadAllText(p))))
            .Where(static p => !p.Targets.SequenceEqual(new[] { "net10.0", "net11.0" }))
            .Select(static p => p.Project + ": " + string.Join(";", p.Targets))
            .ToArray();

        Assert.True(wrong.Length == 0, "Packable projects that do not target net10.0;net11.0: " + string.Join(", ", wrong));
    }

    // ── Claims against the branch ─────────────────────────────────────────────────────

    [Fact]
    public void EveryUpgradeClaim_NamesThe200PinThenThisBranchsPin()
    {
        string release = Release().Replace("**", string.Empty, StringComparison.Ordinal);
        Dictionary<string, string> pins = Pins();
        MatchCollection claims = Regex.Matches(release, @"`?(?<id>[A-Z][\w.]*[\w*])`?\s+(?<from>\d+(?:\.\d+)+)→(?<to>\d+(?:\.\d+)+)");
        string[] wrong = claims.SelectMany(claim => Mismatches(claim, pins)).ToArray();

        Assert.True(claims.Count >= 4, "The 3.0.0 section has fewer upgrade claims than expected.");
        Assert.True(wrong.Length == 0, "Upgrade claims that do not match the pins:\n" + string.Join("\n", wrong));
    }

    [Theory]
    [InlineData("Microsoft.CodeAnalysis.CSharp", @"`Microsoft\.CodeAnalysis\.CSharp` stays at (?<v>[\d.]*\d)")]
    [InlineData("BenchmarkDotNet", @"BenchmarkDotNet (?<v>\d+\.\d+\.\d+(?:-[\w.]*\w)?)")]
    public void TheVersionStatedFor_MatchesItsPin(string package, string pattern)
    {
        Match stated = Regex.Match(Release(), pattern);

        Assert.True(stated.Success, "The 3.0.0 section states no version for " + package + ".");
        Assert.Equal(Pins()[package], stated.Groups["v"].Value);
    }

    // ── Release readiness ─────────────────────────────────────────────────────────────

    [Fact]
    public void TheNewestBenchmarkRun_IsNewerThan200_Committed_AndRanOnDotNet11()
    {
        string[] files = Git("ls-files", "--", "bench/results").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        string newest = files
            .Select(static p => p.Split('/'))
            .Where(static parts => parts.Length > 3 && Regex.IsMatch(parts[2], @"^\d{4}-\d{2}-\d{2}-[0-9a-f]{7,}$"))
            .Select(static parts => parts[2])
            .OrderByDescending(static d => d, StringComparer.Ordinal)
            .First();

        Assert.True(string.CompareOrdinal(newest, Released200On + "-~") > 0, "The newest committed run " + newest + " is not newer than 2.0.0.");
        Assert.Contains("!bench/results/" + newest + "/", Lines(RepoFiles.Read(".gitignore")));
        string[] reports = files.Where(f => f.StartsWith("bench/results/" + newest + "/", StringComparison.Ordinal) && f.EndsWith("-report-github.md", StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(reports);
        Assert.All(reports, r => Assert.Contains(".NET 11.0", RepoFiles.Read(r), StringComparison.Ordinal));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────────────

    private static string Text() => RepoFiles.Read(Changelog).Replace("\r\n", "\n", StringComparison.Ordinal);

    private static string[] Lines(string text) => text.Split('\n').Select(static l => l.TrimEnd('\r', ' ')).ToArray();

    private static string[] ReleaseHeadings() => Lines(Text()).Where(static l => l.StartsWith("## [", StringComparison.Ordinal)).ToArray();

    private static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Release()
    {
        Match release = Regex.Match(Text(), @"(?ms)^## \[3\.0\.0\][^\n]*\n(?<body>.*?)(?=^## \[|^\[Unreleased\]:|\z)");
        Assert.True(release.Success, "CHANGELOG.md has no [3.0.0] section.");
        return release.Groups["body"].Value;
    }

    private static string Section(string text, string heading)
    {
        Match section = Regex.Match(text, @"(?ms)^" + Regex.Escape(heading) + @"\s*$(?<body>.*?)(?=^### |\z)");
        Assert.True(section.Success, "The 3.0.0 section has no " + heading + " subsection.");
        return section.Groups["body"].Value;
    }

    private static DateOnly ReleaseDate()
    {
        Match heading = Regex.Match(Text(), @"(?m)^## \[3\.0\.0\] - (?<date>\S+)\s*$");
        Assert.True(heading.Success, "CHANGELOG.md has no dated [3.0.0] heading.");
        bool parsed = DateOnly.TryParseExact(heading.Groups["date"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date);
        Assert.True(parsed, "\"" + heading.Groups["date"].Value + "\" is not a YYYY-MM-DD date.");
        return date;
    }

    // The packages one "old→new" claim covers whose 2.0.0 pin or branch pin differs from it.
    private static IEnumerable<string> Mismatches(Match claim, Dictionary<string, string> pins)
    {
        string id = claim.Groups["id"].Value;
        string[] packages = id == "Microsoft.Extensions.*" ? _extensionsDependencies : new[] { id };
        foreach (string package in packages)
        {
            Assert.True(_pins200.ContainsKey(package), "No 2.0.0 pin is recorded for " + package + ".");
            Assert.True(pins.ContainsKey(package), "Directory.Packages.props does not pin " + package + ".");
            if (_pins200[package] != claim.Groups["from"].Value || pins[package] != claim.Groups["to"].Value)
            {
                yield return claim.Value + " (2.0.0 pinned " + _pins200[package] + ", the branch pins " + pins[package] + ")";
            }
        }
    }

    private static Dictionary<string, string> Pins() =>
        Regex.Matches(RepoFiles.Read("Directory.Packages.props"), @"<PackageVersion\s+Include=""(?<id>[^""]+)""\s+Version=""(?<version>[^""]+)""")
            .ToDictionary(static m => m.Groups["id"].Value, static m => m.Groups["version"].Value, StringComparer.Ordinal);

    private static string[] Targets(string project)
    {
        Match tfms = Regex.Match(project, @"<TargetFrameworks?>(?<value>[^<]+)</TargetFrameworks?>");
        Assert.True(tfms.Success, "A packable project has no target framework.");
        return tfms.Groups["value"].Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .OrderBy(static t => t, StringComparer.Ordinal)
            .ToArray();
    }

    private static string Git(params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = RepoFiles.Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process git = Process.Start(start)!;
        string output = git.StandardOutput.ReadToEnd();
        string error = git.StandardError.ReadToEnd();
        git.WaitForExit();
        Assert.True(git.ExitCode == 0, "git " + string.Join(" ", arguments) + " failed: " + error);
        return output;
    }
}
