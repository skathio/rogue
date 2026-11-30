using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace SkathIO.Rogue.Generator.Tests;

/// <summary>
/// Dependency pins that Dependabot must not move. Microsoft.CodeAnalysis.CSharp is compiled into the
/// shipped generator, and a consumer's compiler refuses a generator built against a newer one, so it
/// stays at 5.0.0 with its Workspaces companion. Dependabot moves it as a side effect of bumping
/// Microsoft.CodeAnalysis.Analyzers, so that package is ignored too. While the runtime packages
/// target net8.0, major updates of the packages that dropped net8.0 are ignored as well.
/// </summary>
public sealed class DependencyPinRulesTests
{
    private const string DependabotPath = ".github/dependabot.yml";
    private const string MajorOnly = "version-update:semver-major";

    [Theory]
    [InlineData("Microsoft.CodeAnalysis.CSharp")]
    [InlineData("Microsoft.CodeAnalysis.CSharp.Workspaces")]
    public void Roslyn_StaysAt500_SoOlderSdksCanLoadTheGenerator(string package)
    {
        string pins = RepoFiles.Read("Directory.Packages.props");

        Assert.Matches(@"<PackageVersion\s+Include=""" + Regex.Escape(package) + @"""\s+Version=""5\.0\.0""", pins);
    }

    [Theory]
    [InlineData("Microsoft.CodeAnalysis.CSharp")]
    [InlineData("Microsoft.CodeAnalysis.CSharp.Workspaces")]
    [InlineData("Microsoft.CodeAnalysis.Analyzers")]
    public void Dependabot_IgnoresEveryVersion_OfTheRoslynPackagesThatMoveThePin(string package)
    {
        string? entry = IgnoreEntry(package);

        Assert.True(entry is not null, $"{DependabotPath} has no ignore entry for {package}.");
        Assert.DoesNotMatch(@"\b(versions|update-types)\s*:", entry);
    }

    [Theory]
    [InlineData("Microsoft.Extensions.*")]
    [InlineData("Microsoft.Data.SqlClient")]
    [InlineData("Microsoft.SourceLink.GitHub")]
    public void Dependabot_IgnoresMajorUpdatesThatDropNet8_OnlyWhileARuntimePackageTargetsNet8(string package)
    {
        string? entry = IgnoreEntry(package);

        if (!AnySrcProjectTargetsNet8())
        {
            Assert.True(entry is null, $"No project under src/ targets net8.0 any more: remove the {package} ignore rule from {DependabotPath}.");
            return;
        }

        Assert.True(entry is not null, $"{DependabotPath} has no ignore entry for {package}, yet src/ still targets net8.0.");
        Assert.Matches(@"update-types\s*:\s*\[\s*""" + Regex.Escape(MajorOnly) + @"""\s*\]", entry);
        Assert.DoesNotMatch(@"\bversions\s*:", entry);
    }

    [Fact]
    public void IgnoreEntry_ReadsOnlyTheNamedEntry_NotTheOneAfterIt()
    {
        Assert.Null(IgnoreEntry("No.Such.Package"));
        Assert.DoesNotMatch(@"\bupdate-types\s*:", IgnoreEntry("Microsoft.CodeAnalysis.Analyzers"));
    }

    private static bool AnySrcProjectTargetsNet8() =>
        Directory.GetFiles(Path.Combine(RepoFiles.Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Any(static p => Regex.IsMatch(File.ReadAllText(p), @"<TargetFrameworks?>[^<]*\bnet8\.0\b"));

    /// <summary>The lines of the nuget ignore entry for <paramref name="package"/>, comments removed, or null.</summary>
    private static string? IgnoreEntry(string package)
    {
        string[] lines = RepoFiles.Read(DependabotPath)
            .Split('\n')
            .Select(static l => Regex.Replace(l, @"\s+#.*$|^\s*#.*$", string.Empty).TrimEnd())
            .ToArray();

        int start = Array.FindIndex(lines, l => Regex.IsMatch(l, @"^\s*-\s*dependency-name\s*:\s*""" + Regex.Escape(package) + @"""\s*$"));
        if (start < 0)
        {
            return null;
        }

        int indent = lines[start].IndexOf('-', StringComparison.Ordinal);
        var entry = new System.Text.StringBuilder(lines[start]).Append('\n');
        for (int i = start + 1; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.Length == 0)
            {
                continue;
            }

            int lead = line.Length - line.TrimStart().Length;
            if (lead <= indent)
            {
                break;
            }

            entry.Append(line).Append('\n');
        }

        return entry.ToString();
    }
}
