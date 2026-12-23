using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DungeonForge.Packaging;

/// <summary>
/// Writes a <see cref="PackagePlan"/> to disk and packages it for distribution.
/// </summary>
public static class PackageWriter
{
    /// <summary>
    /// Fixed timestamp used for every archive entry, so the same input produces the same archive.
    /// </summary>
    private static readonly DateTimeOffset FixedTimestamp = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Writes the package into <paramref name="outputDirectory"/>, replacing any previous copy.
    /// </summary>
    /// <param name="plan">Package plan.</param>
    /// <param name="outputDirectory">Directory that will hold the package contents.</param>
    /// <returns>The absolute path of the written package directory.</returns>
    public static string Write(PackagePlan plan, string outputDirectory)
    {
        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        var target = Path.GetFullPath(outputDirectory);
        if (Directory.Exists(target))
        {
            Directory.Delete(target, recursive: true);
        }

        Directory.CreateDirectory(target);
        foreach (var entry in plan.Entries)
        {
            var destination = Path.Combine(target, entry.PackagePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(entry.SourcePath, destination, overwrite: true);
        }

        File.WriteAllText(Path.Combine(target, "PACKAGE-MANIFEST.txt"), DescribeManifest(plan, target));
        return target;
    }

    /// <summary>
    /// Creates a zip archive of a written package.
    /// </summary>
    /// <param name="packageDirectory">Directory produced by <see cref="Write"/>.</param>
    /// <param name="archivePath">Path of the archive to create.</param>
    /// <param name="rootFolder">Folder inside the archive that holds the package.</param>
    /// <returns>The SHA-256 of the archive, lower-case hexadecimal.</returns>
    /// <remarks>
    /// Entries are sorted and carry a fixed timestamp, so the archive is reproducible for a given input and toolchain.
    /// That is what makes "the release artifact matches this commit" checkable instead of asserted.
    /// </remarks>
    public static string CreateArchive(string packageDirectory, string archivePath, string rootFolder)
    {
        if (rootFolder is null)
        {
            throw new ArgumentNullException(nameof(rootFolder));
        }

        var source = Path.GetFullPath(packageDirectory);
        var files = Directory.GetFiles(source, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(source, file).Replace(Path.DirectorySeparatorChar, '/'))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();

        var directory = Path.GetDirectoryName(Path.GetFullPath(archivePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(archivePath))
        {
            File.Delete(archivePath);
        }

        using (var stream = File.Create(archivePath))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (var relative in files)
            {
                var entry = archive.CreateEntry(rootFolder + "/" + relative, CompressionLevel.Optimal);
                entry.LastWriteTime = FixedTimestamp;
                using var input = File.OpenRead(Path.Combine(source, relative.Replace('/', Path.DirectorySeparatorChar)));
                using var output = entry.Open();
                input.CopyTo(output);
            }
        }

        return HashFile(archivePath);
    }

    /// <summary>
    /// Computes the SHA-256 of a file.
    /// </summary>
    /// <param name="path">File to hash.</param>
    /// <returns>Lower-case hexadecimal digest.</returns>
    public static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(stream);
        var builder = new StringBuilder(hash.Length * 2);
        foreach (var value in hash)
        {
            builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    /// <summary>
    /// Lists the package contents with their hashes, so a release can be checked after the fact.
    /// </summary>
    /// <param name="plan">Package plan.</param>
    /// <param name="packageDirectory">Directory the package was written to.</param>
    /// <returns>One line per file: hash, size, path.</returns>
    public static string DescribeManifest(PackagePlan plan, string packageDirectory)
    {
        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        var lines = new List<string>
        {
            FormattableString.Invariant($"{plan.Name} {plan.Version}"),
            FormattableString.Invariant($"{plan.Entries.Count + 1} files"),
            string.Empty,
        };

        foreach (var entry in plan.Entries)
        {
            var file = Path.Combine(packageDirectory, entry.PackagePath.Replace('/', Path.DirectorySeparatorChar));
            var info = new FileInfo(file);
            lines.Add(FormattableString.Invariant($"{HashFile(file)}  {info.Length,8}  {entry.PackagePath}"));
        }

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }
}
