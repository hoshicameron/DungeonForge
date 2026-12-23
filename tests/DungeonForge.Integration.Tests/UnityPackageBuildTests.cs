using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonForge.Packaging;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Structural checks on the distributable Unity package (AUD-003).
/// </summary>
/// <remarks>
/// These run the same code the release tool runs, so a broken package fails here before it is published. They do not
/// prove the package works in an Editor: that still needs a real Unity install (<c>DUNGEONFORGE_SPEC.md</c> §11.2).
/// </remarks>
[TestFixture]
public sealed class UnityPackageBuildTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DungeonForge.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        Assert.Fail("Could not find the repository root.");
        return string.Empty;
    }

    [Test]
    public void PackagePlan_CoversEverySourceFileExactlyOnce()
    {
        var plan = PackagePlanFactory.Create(RepositoryRoot());

        var paths = plan.Entries.Select(entry => entry.PackagePath).ToList();
        Assert.That(paths, Is.Unique);

        var sources = plan.Entries.Select(entry => entry.SourcePath).ToList();
        Assert.That(sources, Is.Unique, "A file must not be packaged twice.");

        foreach (var library in new[]
                 {
                     "DungeonForge.Core",
                     "DungeonForge.Generation",
                     "DungeonForge.Serialization",
                     "DungeonForge.Unity.Runtime",
                     "DungeonForge.Unity.Editor",
                     "DungeonForge.Unity.Editor.Json",
                 })
        {
            Assert.That(
                paths.Any(path => path.StartsWith(library + "/", StringComparison.Ordinal)),
                Is.True,
                FormattableString.Invariant($"{library} has no files in the package."));
        }
    }

    [Test]
    public void PackagePlan_ContainsNoBuildOutput()
    {
        var plan = PackagePlanFactory.Create(RepositoryRoot());

        foreach (var entry in plan.Entries)
        {
            Assert.That(entry.PackagePath, Does.Not.Contain("/bin/"));
            Assert.That(entry.PackagePath, Does.Not.Contain("/obj/"));
            Assert.That(entry.PackagePath, Does.Not.EndWith(".meta"));
        }
    }

    [Test]
    public void PackagePlan_ManifestCarriesTheRepositoryVersion()
    {
        var root = RepositoryRoot();
        var plan = PackagePlanFactory.Create(root);
        var version = PackagePlanFactory.ReadVersion(root);

        Assert.That(plan.Version, Is.EqualTo(version));
        Assert.That(PackagePlanFactory.ReadManifestVersion(plan.ManifestJson), Is.EqualTo(version));
        Assert.That(plan.ManifestJson, Does.Not.Contain("{{VERSION}}"));
        Assert.That(plan.Name, Is.EqualTo("com.dungeonforge.runtime"));
        Assert.That(plan.Entries.Any(entry => entry.PackagePath == "package.json"), Is.True);
    }

    [Test]
    public void PackagePlan_ShipsEveryAssemblyDefinitionWithItsSources()
    {
        var plan = PackagePlanFactory.Create(RepositoryRoot());

        var definitions = plan.Entries
            .Where(entry => entry.PackagePath.EndsWith(".asmdef", StringComparison.Ordinal))
            .Select(entry => entry.PackagePath)
            .ToList();

        Assert.That(definitions, Has.Count.EqualTo(6), "Every library, runtime assembly, and editor assembly needs an asmdef.");

        foreach (var definition in definitions)
        {
            var folder = definition[..definition.LastIndexOf('/')];
            Assert.That(
                plan.Entries.Any(entry => entry.PackagePath.StartsWith(folder + "/", StringComparison.Ordinal) && entry.PackagePath.EndsWith(".cs", StringComparison.Ordinal)),
                Is.True,
                FormattableString.Invariant($"{folder} ships an asmdef but no sources."));
        }
    }

    [Test]
    public void WrittenPackage_PassesAssemblyDefinitionValidation()
    {
        var plan = PackagePlanFactory.Create(RepositoryRoot());
        var directory = Path.Combine(Path.GetTempPath(), "dungeonforge-package-" + Guid.NewGuid().ToString("N"));

        try
        {
            PackageWriter.Write(plan, directory);

            var errors = AssemblyDefinitionValidator.Validate(directory);
            Assert.That(errors, Is.Empty, string.Join(Environment.NewLine, errors));

            Assert.That(File.Exists(Path.Combine(directory, "package.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(directory, "README.md")), Is.True);
            Assert.That(File.Exists(Path.Combine(directory, "LICENSE.md")), Is.True);
            Assert.That(File.Exists(Path.Combine(directory, "PACKAGE-MANIFEST.txt")), Is.True);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Test]
    public void Archive_IsReproducible()
    {
        var plan = PackagePlanFactory.Create(RepositoryRoot());
        var work = Path.Combine(Path.GetTempPath(), "dungeonforge-archive-" + Guid.NewGuid().ToString("N"));

        try
        {
            var package = PackageWriter.Write(plan, Path.Combine(work, "package"));
            var first = PackageWriter.CreateArchive(package, Path.Combine(work, "first.zip"), "DungeonForge");
            var second = PackageWriter.CreateArchive(package, Path.Combine(work, "second.zip"), "DungeonForge");

            Assert.That(second, Is.EqualTo(first), "The same package must produce the same archive hash.");
        }
        finally
        {
            if (Directory.Exists(work))
            {
                Directory.Delete(work, recursive: true);
            }
        }
    }

    [Test]
    public void Archive_EntriesAreSortedAndTimeless()
    {
        var plan = PackagePlanFactory.Create(RepositoryRoot());
        var work = Path.Combine(Path.GetTempPath(), "dungeonforge-archive-" + Guid.NewGuid().ToString("N"));

        try
        {
            var package = PackageWriter.Write(plan, Path.Combine(work, "package"));
            var archive = Path.Combine(work, "package.zip");
            PackageWriter.CreateArchive(package, archive, "DungeonForge");

            using var zip = System.IO.Compression.ZipFile.OpenRead(archive);
            var names = zip.Entries.Select(entry => entry.FullName).ToList();

            Assert.That(names, Is.EqualTo(names.OrderBy(name => name, StringComparer.Ordinal).ToList()));
            Assert.That(names, Has.All.StartsWith("DungeonForge/"));
            Assert.That(zip.Entries.Select(entry => entry.LastWriteTime.Year), Has.All.EqualTo(1980));
        }
        finally
        {
            if (Directory.Exists(work))
            {
                Directory.Delete(work, recursive: true);
            }
        }
    }

    [Test]
    public void AssemblyDefinitionValidator_ReportsAReferenceToNothing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "dungeonforge-asmdef-" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(
                Path.Combine(directory, "Thing.asmdef"),
                "{ \"name\": \"Thing\", \"references\": [\"Missing.Assembly\"] }");

            var errors = AssemblyDefinitionValidator.Validate(directory);

            Assert.That(errors, Has.Some.Contains("Missing.Assembly"));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Test]
    public void AssemblyDefinitionValidator_AcceptsAResolvableGraph()
    {
        var directory = Path.Combine(Path.GetTempPath(), "dungeonforge-asmdef-" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(
                Path.Combine(directory, "First.asmdef"),
                "{ \"name\": \"First\", \"references\": [\"Second\"] }");
            File.WriteAllText(
                Path.Combine(directory, "Second.asmdef"),
                "{ \"name\": \"Second\", \"references\": [] }");

            Assert.That(AssemblyDefinitionValidator.Validate(directory), Is.Empty);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Test]
    public void StandaloneCompiler_RefusesToWorkInsideTheRepository()
    {
        var root = RepositoryRoot();

        Assert.Throws<ArgumentException>(
            (Action)(() => StandaloneCompiler.Compile(root, Path.Combine(root, "artifacts", "work"))));
    }

    [Test]
    public void RepositoryAssemblyDefinitions_AreValid()
    {
        var errors = AssemblyDefinitionValidator.Validate(RepositoryRoot());

        Assert.That(errors, Is.Empty, string.Join(Environment.NewLine, errors));
    }

    [Test]
    public void EngineIndependentLibraries_DeclareNoEngineReferences()
    {
        var root = RepositoryRoot();
        foreach (var library in new[] { "DungeonForge.Core", "DungeonForge.Generation", "DungeonForge.Serialization" })
        {
            var path = Path.Combine(root, "src", library, library + ".asmdef");
            var text = File.ReadAllText(path);

            Assert.That(text, Does.Contain("\"noEngineReferences\": true"), library);
        }
    }

    [Test]
    public void PackageSources_DoNotMentionUnity()
    {
        var root = RepositoryRoot();
        var offenders = new List<string>();

        foreach (var library in new[] { "DungeonForge.Core", "DungeonForge.Generation", "DungeonForge.Serialization" })
        {
            var directory = Path.Combine(root, "src", library);
            foreach (var file in Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains("/bin/", StringComparison.Ordinal) || file.Contains("/obj/", StringComparison.Ordinal))
                {
                    continue;
                }

                // Doc comments may name the engine to explain what the core does not do; only code matters.
                var code = string.Join(
                    "\n",
                    File.ReadAllLines(file).Where(line =>
                    {
                        var trimmed = line.TrimStart();
                        return !trimmed.StartsWith("///", StringComparison.Ordinal) && !trimmed.StartsWith("//", StringComparison.Ordinal);
                    }));

                if (code.Contains("UnityEngine", StringComparison.Ordinal) || code.Contains("UnityEditor", StringComparison.Ordinal))
                {
                    offenders.Add(Path.GetRelativePath(root, file));
                }
            }
        }

        Assert.That(offenders, Is.Empty, string.Join(Environment.NewLine, offenders));
    }
}
