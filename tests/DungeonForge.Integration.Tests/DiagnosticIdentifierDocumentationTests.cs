using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Keeps the diagnostic identifiers quoted in user documentation honest (AUD-009).
/// </summary>
/// <remarks>
/// The troubleshooting tables exist so a user can match a Console line to a rule. A row naming an identifier the code
/// never emits can never match anything, which is worse than no row: it sends the reader looking for a rule that does
/// not exist.
/// </remarks>
[TestFixture]
public sealed class DiagnosticIdentifierDocumentationTests
{
    /// <summary>
    /// Prefixes the library uses for diagnostic identifiers.
    /// </summary>
    private static readonly string[] Prefixes = { "layout.", "topology.", "validation.", "constraints." };

    private static readonly Regex DocumentedPattern = new(
        "`([a-z]+(?:-[a-z]+)*\\.[a-z]+(?:-[a-z]+)*)`",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    private static readonly Regex SourcePattern = new(
        "\"([a-z]+(?:-[a-z]+)*\\.[a-z]+(?:-[a-z]+)*)\"",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    private static IReadOnlyList<string> DocumentedIdentifiers()
    {
        // The changelog is excluded on purpose: it records identifiers that were removed, and a historical entry must
        // be able to name them.
        var documents = new List<string>
        {
            Path.Combine(RepositoryLayout.Root, "README.md"),
        };

        documents.AddRange(RepositoryLayout.Enumerate(Path.Combine(RepositoryLayout.Root, "docs", "guides"), "*.md"));
        documents.AddRange(RepositoryLayout.Enumerate(Path.Combine(RepositoryLayout.Root, "docs", "reports"), "*.md"));

        var identifiers = new List<string>();
        foreach (var document in documents)
        {
            foreach (Match match in DocumentedPattern.Matches(File.ReadAllText(document)))
            {
                var candidate = match.Groups[1].Value;
                if (Prefixes.Any(prefix => candidate.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    identifiers.Add(candidate);
                }
            }
        }

        return identifiers;
    }

    private static HashSet<string> EmittedIdentifiers()
    {
        var emitted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in RepositoryLayout.Enumerate(Path.Combine(RepositoryLayout.Root, "src"), "*.cs"))
        {
            foreach (Match match in SourcePattern.Matches(File.ReadAllText(file)))
            {
                emitted.Add(match.Groups[1].Value);
            }
        }

        return emitted;
    }

    [Test]
    public void EveryDocumentedDiagnosticIdentifier_ExistsInTheSource()
    {
        var emitted = EmittedIdentifiers();
        var unknown = DocumentedIdentifiers().Where(identifier => !emitted.Contains(identifier)).Distinct().ToList();

        Assert.That(unknown, Is.Empty, "These identifiers are quoted in documentation but no source file defines them: "
            + string.Join(", ", unknown));
    }

    [Test]
    public void SourceScan_FindsTheIdentifiersItShouldGuard()
    {
        var emitted = EmittedIdentifiers();

        Assert.That(emitted, Is.Not.Empty, "The scan found no diagnostic identifiers at all, so it proves nothing.");
        Assert.That(emitted, Does.Contain("validation.room-count"));
        Assert.That(emitted, Does.Contain("layout.room-shortfall"));
    }
}
