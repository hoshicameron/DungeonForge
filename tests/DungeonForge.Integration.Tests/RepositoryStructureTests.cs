using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Verifies the repository layout and target-framework decisions required by the specification
/// (§13 toolchain targets, §14 repository structure).
/// </summary>
[TestFixture]
public sealed class RepositoryStructureTests
{
    private static readonly string[] RequiredRootFiles =
    {
        "DUNGEONFORGE_SPEC.md",
        "OPENHANDS_INSTRUCTIONS.md",
        "README.md",
        "LICENSE",
        "CHANGELOG.md",
        "global.json",
        "Directory.Build.props",
        "Directory.Packages.props",
        "DungeonForge.sln",
    };

    private static readonly string[] RequiredDirectories =
    {
        "src",
        "tests",
        "samples",
        "docs",
        "docs/adr",
        "docs/architecture",
        "docs/guides",
        ".github/workflows",
    };

    private static readonly string[] LibraryProjects =
    {
        "DungeonForge.Core",
        "DungeonForge.Generation",
        "DungeonForge.Serialization",
    };

    private static readonly string[] TestProjects =
    {
        "DungeonForge.Core.Tests",
        "DungeonForge.Generation.Tests",
        "DungeonForge.Integration.Tests",
        "DungeonForge.Performance.Tests",
    };

    [TestCaseSource(nameof(RequiredRootFiles))]
    public void RequiredRootFile_Exists(string relativePath)
    {
        Assert.That(File.Exists(Path.Combine(RepositoryLayout.Root, relativePath)), Is.True, $"Missing: {relativePath}");
    }

    [TestCaseSource(nameof(RequiredDirectories))]
    public void RequiredDirectory_Exists(string relativePath)
    {
        Assert.That(
            Directory.Exists(Path.Combine(RepositoryLayout.Root, relativePath)),
            Is.True,
            $"Missing directory: {relativePath}");
    }

    [TestCaseSource(nameof(LibraryProjects))]
    public void LibraryProject_TargetsNetStandard21(string projectName)
    {
        Assert.That(ReadTargetFramework(RepositoryLayout.ProjectFile(projectName)), Is.EqualTo("netstandard2.1"));
    }

    [TestCaseSource(nameof(TestProjects))]
    public void TestProject_TargetsNet10(string projectName)
    {
        var projectFile = Path.Combine(RepositoryLayout.TestsDirectory, projectName, projectName + ".csproj");
        Assert.That(File.Exists(projectFile), Is.True, $"Missing: {projectFile}");
        Assert.That(ReadTargetFramework(projectFile), Is.EqualTo("net10.0"));
    }

    [Test]
    public void CiWorkflow_BuildsAndTests()
    {
        var workflows = RepositoryLayout.Enumerate(RepositoryLayout.WorkflowDirectory, "*.yml")
            .Concat(RepositoryLayout.Enumerate(RepositoryLayout.WorkflowDirectory, "*.yaml"))
            .ToArray();

        Assert.That(workflows, Is.Not.Empty, "No CI workflow found in .github/workflows.");

        var combined = string.Join("\n", workflows.Select(File.ReadAllText));
        Assert.That(combined, Does.Contain("dotnet build"), "CI must build the solution.");
        Assert.That(combined, Does.Contain("dotnet test"), "CI must run the test suite.");
    }

    [Test]
    public void SolutionFile_IncludesEveryBuildableProject()
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryLayout.Root, "DungeonForge.sln"));

        foreach (var projectName in LibraryProjects.Concat(TestProjects))
        {
            Assert.That(solution, Does.Contain(projectName + ".csproj"), $"Solution is missing {projectName}.");
        }
    }

    [Test]
    public void Specification_DeclaresCoreArchitecturalDecisions()
    {
        var spec = File.ReadAllText(Path.Combine(RepositoryLayout.Root, "DUNGEONFORGE_SPEC.md"));

        var requiredSections = new[]
        {
            "Hybrid Spatial Model",
            "Deterministic Randomness",
            "Constraints and Validation",
            "Unity compatibility verification",
            "Roadmap",
        };

        var missing = requiredSections.Where(section => !spec.Contains(section, System.StringComparison.Ordinal)).ToArray();
        Assert.That(missing, Is.Empty, $"Specification is missing sections: {string.Join(", ", missing)}");
    }

    private static string ReadTargetFramework(string projectFile)
    {
        var document = XDocument.Load(projectFile);
        var targetFramework = document.Descendants("TargetFramework").FirstOrDefault()?.Value.Trim();
        Assert.That(targetFramework, Is.Not.Null.And.Not.Empty, $"No TargetFramework in {projectFile}");
        return targetFramework!;
    }
}
