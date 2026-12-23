using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DungeonForge.Packaging;

/// <summary>
/// Checks that the assembly definitions in a repository or package form a resolvable graph.
/// </summary>
/// <remarks>
/// Unity resolves an asmdef reference by the <c>name</c> of another asmdef, and fails silently-ish when it cannot:
/// the referencing assembly simply does not compile. The v1.0.0 audit found three references with no target at all
/// (AUD-001), so the check is structural and runs over the shipped package, not only the source tree.
/// </remarks>
public static class AssemblyDefinitionValidator
{
    /// <summary>
    /// Directory names that hold generated output rather than source.
    /// </summary>
    private static readonly string[] GeneratedDirectories = { "/bin/", "/obj/", "/artifacts/" };

    /// <summary>
    /// Libraries that must not reference the engine.
    /// </summary>
    private static readonly string[] EngineIndependent =
    {
        "DungeonForge.Core",
        "DungeonForge.Generation",
        "DungeonForge.Serialization",
    };

    private static bool IsGenerated(string file)
    {
        foreach (var directory in GeneratedDirectories)
        {
            if (file.Contains(directory, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Validates every asmdef under a directory.
    /// </summary>
    /// <param name="root">Directory to scan.</param>
    /// <returns>One message per problem; empty when the graph is sound.</returns>
    public static IReadOnlyList<string> Validate(string root)
    {
        var errors = new List<string>();
        var definitions = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var file in Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories))
        {
            if (IsGenerated(file))
            {
                continue;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var element = document.RootElement;
            var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');

            if (!element.TryGetProperty("name", out var nameElement) || nameElement.GetString() is not { Length: > 0 } name)
            {
                errors.Add(FormattableString.Invariant($"{relative}: missing 'name'."));
                continue;
            }

            var fileName = Path.GetFileNameWithoutExtension(file);
            if (!string.Equals(name, fileName, StringComparison.Ordinal))
            {
                errors.Add(FormattableString.Invariant($"{relative}: name '{name}' does not match the file name."));
            }

            if (definitions.ContainsKey(name))
            {
                errors.Add(FormattableString.Invariant($"{relative}: name '{name}' is used by {definitions[name]}."));
                continue;
            }

            definitions[name] = relative;

            if (EngineIndependent.Contains(name, StringComparer.Ordinal) &&
                !(element.TryGetProperty("noEngineReferences", out var noEngine) && noEngine.ValueKind == JsonValueKind.True))
            {
                errors.Add(FormattableString.Invariant($"{relative}: engine-independent library must set noEngineReferences to true."));
            }

            if (element.TryGetProperty("includePlatforms", out var platforms) && platforms.GetArrayLength() > 0)
            {
                var only = platforms.EnumerateArray().Select(item => item.GetString()).ToList();
                if (name.Contains(".Editor", StringComparison.Ordinal) && only.Count != 1)
                {
                    errors.Add(FormattableString.Invariant($"{relative}: editor assembly must be limited to the Editor platform."));
                }
            }
        }

        foreach (var file in Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories))
        {
            if (IsGenerated(file))
            {
                continue;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
            if (!document.RootElement.TryGetProperty("references", out var references))
            {
                continue;
            }

            foreach (var reference in references.EnumerateArray())
            {
                var target = reference.GetString() ?? string.Empty;
                var name = target.StartsWith("GUID:", StringComparison.Ordinal) ? string.Empty : target;
                if (name.Length == 0 || name.StartsWith("Unity.", StringComparison.Ordinal) || name.StartsWith("UnityEngine", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!definitions.ContainsKey(name))
                {
                    errors.Add(FormattableString.Invariant($"{relative}: reference '{name}' resolves to no assembly definition."));
                }
            }
        }

        return errors;
    }
}
