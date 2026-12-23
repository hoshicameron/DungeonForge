using System;
using System.Collections.Generic;
using System.IO;

namespace DungeonForge.TestSupport;

/// <summary>
/// Locates the repository root from a test binary's output directory and exposes
/// well-known paths used by structural (non-behavioural) tests.
/// </summary>
public static class RepositoryLayout
{
    private static readonly Lazy<string> RootPath = new(FindRoot, isThreadSafe: true);

    public static string Root => RootPath.Value;

    public static string SrcDirectory => Path.Combine(Root, "src");

    public static string TestsDirectory => Path.Combine(Root, "tests");

    public static string DocsDirectory => Path.Combine(Root, "docs");

    public static string AdrDirectory => Path.Combine(DocsDirectory, "adr");

    public static string WorkflowDirectory => Path.Combine(Root, ".github", "workflows");

    public static string ProjectDirectory(string projectName) => Path.Combine(SrcDirectory, projectName);

    public static string ProjectFile(string projectName) =>
        Path.Combine(ProjectDirectory(projectName), projectName + ".csproj");

    public static IReadOnlyList<string> SourceFiles(string projectName) =>
        Enumerate(ProjectDirectory(projectName), "*.cs");

    public static IReadOnlyList<string> Enumerate(string directory, string searchPattern)
    {
        if (!Directory.Exists(directory))
        {
            return Array.Empty<string>();
        }

        var files = new List<string>(Directory.EnumerateFiles(directory, searchPattern, SearchOption.AllDirectories));
        files.Sort(StringComparer.Ordinal);
        return files;
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DUNGEONFORGE_SPEC.md")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate the repository root above '{AppContext.BaseDirectory}'. " +
            "Expected to find DUNGEONFORGE_SPEC.md in an ancestor directory.");
    }
}
