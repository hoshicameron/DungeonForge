using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DungeonForge.Packaging;

/// <summary>
/// One file in the Unity package, and where it comes from in the repository.
/// </summary>
public sealed class PackageEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PackageEntry"/> class.
    /// </summary>
    /// <param name="packagePath">Path inside the package, using forward slashes.</param>
    /// <param name="sourcePath">Absolute path of the source file.</param>
    public PackageEntry(string packagePath, string sourcePath)
    {
        PackagePath = packagePath;
        SourcePath = sourcePath;
    }

    /// <summary>
    /// Gets the path inside the package, using forward slashes.
    /// </summary>
    public string PackagePath { get; }

    /// <summary>
    /// Gets the absolute path of the source file.
    /// </summary>
    public string SourcePath { get; }
}

/// <summary>
/// The files that make up the Unity package, in the layout Unity expects.
/// </summary>
public sealed class PackagePlan
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PackagePlan"/> class.
    /// </summary>
    /// <param name="name">Package name in reverse-DNS form.</param>
    /// <param name="version">Package version.</param>
    /// <param name="entries">Files, ordered by package path.</param>
    /// <param name="manifestJson">The manifest text that ships as <c>package.json</c>.</param>
    public PackagePlan(string name, string version, IReadOnlyList<PackageEntry> entries, string manifestJson)
    {
        Name = name;
        Version = version;
        Entries = entries;
        ManifestJson = manifestJson;
    }

    /// <summary>
    /// Gets the package name in reverse-DNS form.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the package version.
    /// </summary>
    public string Version { get; }

    /// <summary>
    /// Gets the files, ordered by package path.
    /// </summary>
    public IReadOnlyList<PackageEntry> Entries { get; }

    /// <summary>
    /// Gets the manifest text that ships as <c>package.json</c>.
    /// </summary>
    public string ManifestJson { get; }
}

/// <summary>
/// Builds the Unity package layout from the repository sources.
/// </summary>
/// <remarks>
/// <para>
/// The package is assembled from the same files that are built and tested here, not from a separate copy: a second copy
/// would drift, and the drift would only surface in a Unity Editor, which this environment does not have (AUD-003).
/// </para>
/// <para>
/// The layout mirrors <c>src/</c>, and the manifest lives at <c>src/package.json</c>, so a project can install straight
/// from git with <c>?path=src</c> and get the same assembly graph as the release archive.
/// </para>
/// </remarks>
public static class PackagePlanFactory
{
    /// <summary>
    /// Source folder and its destination inside the package.
    /// </summary>
    private static readonly (string Source, string Destination)[] Folders =
    {
        ("src/DungeonForge.Core", "DungeonForge.Core"),
        ("src/DungeonForge.Generation", "DungeonForge.Generation"),
        ("src/DungeonForge.Serialization", "DungeonForge.Serialization"),
        ("src/DungeonForge.Unity.Runtime", "DungeonForge.Unity.Runtime"),
        ("src/DungeonForge.Unity.Editor", "DungeonForge.Unity.Editor"),
        ("src/DungeonForge.Unity.Editor.Json", "DungeonForge.Unity.Editor.Json"),
    };

    /// <summary>
    /// Single files copied to the package root.
    /// </summary>
    private static readonly (string Source, string Destination)[] RootFiles =
    {
        ("src/package.json", "package.json"),
        ("README.md", "README.md"),
        ("CHANGELOG.md", "CHANGELOG.md"),
        ("LICENSE", "LICENSE.md"),
        ("docs/guides/unity-integration.md", "Documentation~/unity-integration.md"),
        ("docs/guides/unity-verification.md", "Documentation~/unity-verification.md"),
    };

    /// <summary>
    /// Files that Unity must not import, or that belong to the build rather than the package.
    /// </summary>
    private static readonly string[] ExcludedDirectories = { "bin", "obj" };

    /// <summary>
    /// Builds the package plan for a repository.
    /// </summary>
    /// <param name="repositoryRoot">Absolute path of the repository root.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="DirectoryNotFoundException">Thrown when a source folder is missing.</exception>
    /// <exception cref="FileNotFoundException">Thrown when a packaged file is missing.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the manifest and the build version disagree.</exception>
    public static PackagePlan Create(string repositoryRoot)
    {
        var root = Path.GetFullPath(repositoryRoot);
        var version = ReadVersion(root);
        var manifestPath = Path.Combine(root, "src", "package.json");
        if (!File.Exists(manifestPath))
        {
            throw new FileNotFoundException("The Unity package manifest src/package.json is missing.", manifestPath);
        }

        var manifest = File.ReadAllText(manifestPath);
        var name = ReadManifestName(manifest);
        var manifestVersion = ReadManifestVersion(manifest);
        if (!string.Equals(manifestVersion, version, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(FormattableString.Invariant(
                $"src/package.json declares version '{manifestVersion}' but Directory.Build.props declares '{version}'. A release has one version."));
        }

        var entries = new List<PackageEntry>();
        foreach (var (source, destination) in Folders)
        {
            var directory = Path.Combine(root, source.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException(FormattableString.Invariant($"Package source folder '{source}' does not exist."));
            }

            foreach (var file in EnumerateSourceFiles(directory))
            {
                var relative = Path.GetRelativePath(directory, file).Replace(Path.DirectorySeparatorChar, '/');
                entries.Add(new PackageEntry(destination + "/" + relative, file));
            }
        }

        foreach (var (source, destination) in RootFiles)
        {
            var file = Path.Combine(root, source.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(file))
            {
                throw new FileNotFoundException(FormattableString.Invariant($"Package file '{source}' does not exist."), file);
            }

            entries.Add(new PackageEntry(destination, file));
        }

        entries.Sort(static (left, right) => string.CompareOrdinal(left.PackagePath, right.PackagePath));
        return new PackagePlan(name, version, entries, manifest);
    }

    /// <summary>
    /// Reads the package version from <c>Directory.Build.props</c>, which is the single source of truth for it.
    /// </summary>
    /// <param name="repositoryRoot">Absolute path of the repository root.</param>
    /// <returns>The version.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the version is missing.</exception>
    public static string ReadVersion(string repositoryRoot)
    {
        var props = Path.Combine(repositoryRoot, "Directory.Build.props");
        if (!File.Exists(props))
        {
            throw new InvalidOperationException("Directory.Build.props is missing, so the package version cannot be read.");
        }

        var match = Regex.Match(File.ReadAllText(props), "<Version>([^<]+)</Version>", RegexOptions.None, TimeSpan.FromSeconds(1));
        if (!match.Success)
        {
            throw new InvalidOperationException("Directory.Build.props does not define <Version>.");
        }

        return match.Groups[1].Value.Trim();
    }

    /// <summary>
    /// Reads the package name from manifest text.
    /// </summary>
    /// <param name="manifestJson">Manifest text.</param>
    /// <returns>The name.</returns>
    public static string ReadManifestName(string manifestJson) => ReadManifestString(manifestJson, "name");

    /// <summary>
    /// Reads the package version from manifest text.
    /// </summary>
    /// <param name="manifestJson">Manifest text.</param>
    /// <returns>The version.</returns>
    public static string ReadManifestVersion(string manifestJson) => ReadManifestString(manifestJson, "version");

    private static string ReadManifestString(string manifestJson, string property)
    {
        using var document = JsonDocument.Parse(manifestJson);
        if (!document.RootElement.TryGetProperty(property, out var element) || element.GetString() is not { Length: > 0 } value)
        {
            throw new InvalidOperationException(FormattableString.Invariant($"The package manifest has no '{property}'."));
        }

        return value;
    }

    private static IEnumerable<string> EnumerateSourceFiles(string directory)
    {
        var files = new List<string>();
        Collect(directory, files);
        files.Sort(StringComparer.Ordinal);
        return files;
    }

    private static void Collect(string directory, List<string> files)
    {
        foreach (var file in Directory.GetFiles(directory))
        {
            var extension = Path.GetExtension(file);
            if (extension is ".cs" or ".asmdef" or ".asmref")
            {
                files.Add(file);
            }
        }

        foreach (var child in Directory.GetDirectories(directory))
        {
            if (ExcludedDirectories.Contains(Path.GetFileName(child), StringComparer.Ordinal))
            {
                continue;
            }

            Collect(child, files);
        }
    }

    /// <summary>
    /// Formats the plan for reports.
    /// </summary>
    /// <param name="plan">Plan to describe.</param>
    /// <returns>A one-line description.</returns>
    public static string Describe(PackagePlan plan)
    {
        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} {1}: {2} files",
            plan.Name,
            plan.Version,
            plan.Entries.Count);
    }
}
