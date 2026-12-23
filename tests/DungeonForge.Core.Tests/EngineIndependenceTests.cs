using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Core.Tests;

/// <summary>
/// Structural guards that keep the core engine-independent and deterministic by construction.
/// These are build-time safety nets, not behavioural tests.
/// </summary>
[TestFixture]
public sealed class EngineIndependenceTests
{
    private const string CoreAssemblyName = "DungeonForge.Core";

    private static readonly string[] UnityMarkers = { "UnityEngine", "UnityEditor" };

    private static readonly string[] AmbientRandomnessMarkers =
    {
        "System.Random",
        "new Random(",
        "UnityEngine.Random",
        "Guid.NewGuid",
    };

    [Test]
    public void CoreAssembly_TargetsNetStandard21()
    {
        Assert.That(
            AssemblyProbe.GetTargetFramework(CoreAssemblyName),
            Is.EqualTo(AssemblyProbe.NetStandard21TargetFramework),
            "The core must target netstandard2.1 so it can be consumed by Unity.");
    }

    [Test]
    public void CoreAssembly_ReferencesNoUnityAssemblies()
    {
        var references = AssemblyProbe.Load(CoreAssemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();

        var violations = references
            .Where(name => UnityMarkers.Any(marker => name.StartsWith(marker, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        Assert.That(violations, Is.Empty, $"Unity assemblies referenced by the core: {string.Join(", ", violations)}");
    }

    [Test]
    public void CoreSources_DoNotReferenceUnityApis()
    {
        var violations = FindViolations(UnityMarkers);

        Assert.That(violations, Is.Empty, Describe("Unity API usage in core sources", violations));
    }

    [Test]
    public void CoreSources_DoNotUseAmbientRandomness()
    {
        var violations = FindViolations(AmbientRandomnessMarkers);

        Assert.That(
            violations,
            Is.Empty,
            Describe("ambient randomness in core sources (use the injected RNG abstraction instead)", violations));
    }

    private static IReadOnlyList<string> FindViolations(IEnumerable<string> markers)
    {
        var violations = new List<string>();
        foreach (var file in RepositoryLayout.SourceFiles(CoreAssemblyName))
        {
            var lineNumber = 0;
            foreach (var line in File.ReadLines(file))
            {
                lineNumber++;
                foreach (var marker in markers)
                {
                    if (line.IndexOf(marker, StringComparison.Ordinal) >= 0)
                    {
                        violations.Add($"{Path.GetFileName(file)}:{lineNumber}: {line.Trim()}");
                    }
                }
            }
        }

        return violations;
    }

    private static string Describe(string problem, IReadOnlyCollection<string> violations) =>
        violations.Count == 0 ? problem : $"{problem}:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}";
}
