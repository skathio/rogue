using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace SkathIO.Rogue.Generator.Tests;

/// <summary>
/// Both shipped targets are tested on every pull request. The runtime packages ship net10.0 and
/// net11.0 builds; the required `ci` job installs the .NET 10 and .NET 11 SDKs and runs
/// `dotnet test` on the solution, and each runtime test project targets both frameworks, so each build
/// runs its tests on its own runtime. No project is left on net8.0, which is out of support.
/// </summary>
public sealed class ShippedTargetsTestRulesTests
{
    private const string CiPath = ".github/workflows/ci.yml";
    private const string Solution = "SkathIO.Rogue.sln";
    private static readonly string[] _shipped = { "net10.0", "net11.0" };

    private static readonly string[] _runtimeTestProjects =
    {
        "tests/SkathIO.Rogue.UnitTests/SkathIO.Rogue.UnitTests.csproj",
        "tests/SkathIO.Rogue.Integration.Tests/SkathIO.Rogue.Integration.Tests.csproj",
        "tests/SkathIO.Rogue.Behaviors.Tests/SkathIO.Rogue.Behaviors.Tests.csproj",
        "tests/SkathIO.Rogue.DiResolution.Tests/SkathIO.Rogue.DiResolution.Tests.csproj",
        "tests/SkathIO.Rogue.MediatR.Tests/SkathIO.Rogue.MediatR.Tests.csproj",
        "tests/SkathIO.Rogue.Jobs.Tests/SkathIO.Rogue.Jobs.Tests.csproj",
        "tests/SkathIO.Rogue.Jobs.Postgres.Tests/SkathIO.Rogue.Jobs.Postgres.Tests.csproj",
        "tests/SkathIO.Rogue.Jobs.SqlServer.Tests/SkathIO.Rogue.Jobs.SqlServer.Tests.csproj",
        "tests/SkathIO.Rogue.Messaging.Tests/SkathIO.Rogue.Messaging.Tests.csproj",
        "tests/SkathIO.Rogue.Messaging.RabbitMQ.Tests/SkathIO.Rogue.Messaging.RabbitMQ.Tests.csproj",
        "tests/SkathIO.Rogue.Messaging.Outbox.Tests/SkathIO.Rogue.Messaging.Outbox.Tests.csproj",
    };

    public static TheoryData<string> RuntimeTestProjects()
    {
        var data = new TheoryData<string>();
        foreach (string project in _runtimeTestProjects)
        {
            data.Add(project);
        }
        return data;
    }

    [Fact]
    public void CiJob_InstallsTheDotNet10AndDotNet11Sdks()
    {
        int[] majors = CiJobDotnetMajors();

        Assert.Contains(10, majors);
        Assert.Contains(11, majors);
    }

    [Theory]
    [MemberData(nameof(RuntimeTestProjects))]
    public void RuntimeTestProject_TargetsBothShippedFrameworks_Unconditionally(string project)
    {
        string text = RepoFiles.Read(project);

        Assert.Matches(@"<TargetFrameworks>\s*(net10\.0;net11\.0|net11\.0;net10\.0)\s*</TargetFrameworks>", text);
        Assert.DoesNotMatch(@"<TargetFrameworks?\s+Condition=", text);
    }

    [Theory]
    [MemberData(nameof(RuntimeTestProjects))]
    public void RuntimeTestProject_IsInTheSolutionTheCiJobTests(string project)
    {
        string solution = RepoFiles.Read(Solution).Replace('\\', '/');

        Assert.Contains(project.Substring("tests/".Length), solution, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryRuntimePackage_IsCoveredByARuntimeTestProject_ThatTargetsTheSameFrameworks()
    {
        string[] runtimePackages = Directory.GetFiles(Path.Combine(RepoFiles.Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(static p => Regex.IsMatch(File.ReadAllText(p), @"<TargetFrameworks>[^<]*\bnet11\.0\b"))
            .Select(static p => Path.GetFileName(p))
            .ToArray();
        string[] covered = _runtimeTestProjects.SelectMany(ReferencedProjects).Select(static p => Path.GetFileName(p)).Distinct(StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(runtimePackages);
        Assert.All(runtimePackages, package => Assert.Contains(package, covered));
    }

    // Every project a project references, directly or through other project references, as full paths.
    private static string[] ReferencedProjects(string project)
    {
        var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        var pending = new System.Collections.Generic.Stack<string>();
        pending.Push(Path.GetFullPath(Path.Combine(RepoFiles.Root, project)));
        while (pending.Count > 0)
        {
            string current = pending.Pop();
            foreach (Match m in Regex.Matches(File.ReadAllText(current), @"<ProjectReference\s+Include=""(?<p>[^""]+)"""))
            {
                string next = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(current)!, m.Groups["p"].Value.Replace('\\', Path.DirectorySeparatorChar)));
                if (seen.Add(next))
                {
                    pending.Push(next);
                }
            }
        }
        return seen.ToArray();
    }

    [Fact]
    public void NoProject_TargetsNet8()
    {
        string[] stale = new[] { "src", "tests", "samples", "bench" }
            .SelectMany(static d => Directory.GetFiles(Path.Combine(RepoFiles.Root, d), "*.csproj", SearchOption.AllDirectories))
            .Where(static p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(static p => Regex.IsMatch(File.ReadAllText(p), @"<TargetFrameworks?>[^<]*\bnet8\.0\b"))
            .Select(static p => Path.GetRelativePath(RepoFiles.Root, p))
            .ToArray();

        Assert.True(stale.Length == 0, "These projects still target net8.0: " + string.Join(", ", stale));
    }

    [Fact]
    public void ShippedFrameworks_AreTheOnesTheRuntimePackagesTarget()
    {
        string core = RepoFiles.Read("src/SkathIO.Rogue/SkathIO.Rogue.csproj");
        string[] targets = Regex.Match(core, @"<TargetFrameworks>(?<v>[^<]*)</TargetFrameworks>").Groups["v"].Value
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .OrderBy(static t => t, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(_shipped, targets);
    }

    // The SDK majors the `ci` job (the hashira nuget-package-ci.yml call) passes as dotnet_version.
    private static int[] CiJobDotnetMajors()
    {
        string ci = RepoFiles.Read(CiPath);
        Match job = Regex.Match(ci, @"(?ms)^  ci:\n(?<body>.*?)(?=^  [\w-]+:\n|\z)");
        Assert.True(job.Success, CiPath + " has no `ci` job.");
        string body = job.Groups["body"].Value;
        Assert.Contains("nuget-package-ci.yml", body, StringComparison.Ordinal);

        Match input = Regex.Match(body, @"(?ms)^      dotnet_version:(?<v>.*?)(?=^      [\w-]+:|\z)");
        Assert.True(input.Success, "The `ci` job passes no dotnet_version.");
        return Regex.Matches(input.Groups["v"].Value, @"(?<![\w.])(?<major>\d+)\.(x|\d+)")
            .Select(static m => int.Parse(m.Groups["major"].Value, System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();
    }
}
