using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
            foreach (var line in StripCommentsAndLiterals(File.ReadAllText(file)).Split('\n'))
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

    [Test]
    public void StripCommentsAndLiterals_IgnoresDocumentationButKeepsCode()
    {
        const string Source =
            "// mentions System.Random in a line comment\n" +
            "var value = 1; // trailing System.Random\n" +
            "/* block System.Random */\n" +
            "var text = \"System.Random\";\n" +
            "var literal = '\\'';\n" +
            "var random = new Random();\n";

        var stripped = StripCommentsAndLiterals(Source);

        TestAssert.Multiple(() =>
        {
            Assert.That(stripped, Does.Not.Contain("System.Random"), "Comments and literals must not be scanned.");
            Assert.That(stripped, Does.Contain("new Random()"), "Real code must still be scanned.");
            Assert.That(
                stripped.Split('\n').Length,
                Is.EqualTo(Source.Split('\n').Length),
                "Line numbers must stay aligned with the source file.");
        });
    }

    /// <summary>
    /// Blanks out comments and string/character literal contents while preserving line breaks and character offsets.
    /// </summary>
    /// <remarks>
    /// The guards scan for banned API names. Documentation that explains <em>why</em> an API is banned would otherwise
    /// trip the scan, and a guard that punishes documentation gets deleted or watered down. Only real code counts.
    /// </remarks>
    internal static string StripCommentsAndLiterals(string source)
    {
        var builder = new StringBuilder(source.Length);
        var index = 0;

        while (index < source.Length)
        {
            var current = source[index];
            var next = index + 1 < source.Length ? source[index + 1] : '\0';

            if (current == '/' && next == '/')
            {
                while (index < source.Length && source[index] != '\n')
                {
                    builder.Append(' ');
                    index++;
                }
            }
            else if (current == '/' && next == '*')
            {
                builder.Append("  ");
                index += 2;
                while (index < source.Length && !(source[index] == '*' && index + 1 < source.Length && source[index + 1] == '/'))
                {
                    builder.Append(source[index] == '\n' ? '\n' : ' ');
                    index++;
                }

                if (index < source.Length)
                {
                    builder.Append("  ");
                    index += 2;
                }
            }
            else if (current == '@' && next == '"')
            {
                builder.Append("  ");
                index += 2;
                while (index < source.Length)
                {
                    if (source[index] == '"' && index + 1 < source.Length && source[index + 1] == '"')
                    {
                        builder.Append("  ");
                        index += 2;
                        continue;
                    }

                    if (source[index] == '"')
                    {
                        builder.Append(' ');
                        index++;
                        break;
                    }

                    builder.Append(source[index] == '\n' ? '\n' : ' ');
                    index++;
                }
            }
            else if (current == '"' || current == '\'')
            {
                var quote = current;
                builder.Append(' ');
                index++;
                while (index < source.Length)
                {
                    if (source[index] == '\\')
                    {
                        builder.Append("  ");
                        index += 2;
                        continue;
                    }

                    if (source[index] == quote)
                    {
                        builder.Append(' ');
                        index++;
                        break;
                    }

                    builder.Append(source[index] == '\n' ? '\n' : ' ');
                    index++;
                }
            }
            else
            {
                builder.Append(current);
                index++;
            }
        }

        return builder.ToString();
    }

    private static string Describe(string problem, IReadOnlyCollection<string> violations) =>
        violations.Count == 0 ? problem : $"{problem}:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}";
}
