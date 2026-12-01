using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace SkathIO.Rogue.Generator.Tests;

/// <summary>
/// Dependency pins that Dependabot must not move. Microsoft.CodeAnalysis.CSharp is compiled into the
/// shipped generator, and a consumer's compiler refuses a generator built against a newer one, so it
/// stays at 5.0.0 with its Workspaces companion. Dependabot moves it as a side effect of bumping
/// Microsoft.CodeAnalysis.Analyzers, so that package is ignored too.
/// </summary>
public sealed class DependencyPinRulesTests
{
    private const string DependabotPath = ".github/dependabot.yml";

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

    [Fact]
    public void IgnoreEntry_ReadsOnlyTheNamedEntry_NotTheOneAfterIt()
    {
        Assert.Null(IgnoreEntry("No.Such.Package"));
        Assert.DoesNotMatch(@"\bupdate-types\s*:", IgnoreEntry("Microsoft.CodeAnalysis.Analyzers"));
    }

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
