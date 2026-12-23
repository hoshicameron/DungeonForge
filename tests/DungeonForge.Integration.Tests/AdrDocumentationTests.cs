using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Enforces the ADR format required by the specification (§17) so architectural records stay
/// reviewable rather than degenerating into notes.
/// </summary>
[TestFixture]
public sealed class AdrDocumentationTests
{
    private static readonly string[] RequiredSections =
    {
        "## Context",
        "## Problem",
        "## Alternatives considered",
        "## Decision",
        "## Consequences",
        "## Known limitations",
        "## Status",
    };

    private static IReadOnlyList<string> AdrFiles() =>
        RepositoryLayout.Enumerate(RepositoryLayout.AdrDirectory, "ADR-*.md");

    [Test]
    public void AdrDirectory_ContainsAtLeastTheMandatoryDecisions()
    {
        Assert.That(
            AdrFiles().Count,
            Is.GreaterThanOrEqualTo(11),
            "The specification mandates ADRs for hybrid spatial model, runtime generation, pure C# core, "
            + "target frameworks, Unity verification, serialization, deterministic RNG, pipeline, repository "
            + "structure, toolchain, and testing strategy.");
    }

    [Test]
    public void EveryAdr_FollowsTheRequiredTemplate()
    {
        var problems = new List<string>();

        foreach (var file in AdrFiles())
        {
            var content = File.ReadAllText(file);
            var missing = RequiredSections.Where(section => !content.Contains(section, System.StringComparison.Ordinal)).ToArray();
            if (missing.Length > 0)
            {
                problems.Add($"{Path.GetFileName(file)}: missing {string.Join(", ", missing)}");
            }
        }

        Assert.That(problems, Is.Empty, string.Join(System.Environment.NewLine, problems));
    }

    [Test]
    public void EveryAdr_HasAStatusThatIsNotTemplatePlaceholder()
    {
        var problems = new List<string>();

        foreach (var file in AdrFiles())
        {
            var content = File.ReadAllText(file);
            if (content.Contains("| Status | TBD |", System.StringComparison.Ordinal))
            {
                problems.Add(Path.GetFileName(file));
            }
        }

        Assert.That(problems, Is.Empty, $"ADRs with unresolved status: {string.Join(", ", problems)}");
    }
}
