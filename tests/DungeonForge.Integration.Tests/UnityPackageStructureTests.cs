using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Structural validation of the Unity integration layer (§11.2). These checks prove the
/// assembly definition files are well formed and correctly separated; they are NOT an
/// Editor integration test.
/// </summary>
[TestFixture]
public sealed class UnityPackageStructureTests
{
    private const string RuntimeAssemblyName = "DungeonForge.Unity.Runtime";
    private const string EditorAssemblyName = "DungeonForge.Unity.Editor";

    [TestCase(RuntimeAssemblyName)]
    [TestCase(EditorAssemblyName)]
    public void AssemblyDefinition_ExistsAndIsValidJson(string assemblyName)
    {
        var path = AssemblyDefinitionPath(assemblyName);
        Assert.That(File.Exists(path), Is.True, $"Missing assembly definition: {path}");

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        Assert.That(root.GetProperty("name").GetString(), Is.EqualTo(assemblyName));
        Assert.That(root.GetProperty("rootNamespace").GetString(), Is.Not.Empty);
        Assert.That(root.TryGetProperty("references", out _), Is.True, "Assembly definitions must declare 'references'.");
    }

    [Test]
    public void RuntimeAssembly_IsNotEditorOnly()
    {
        var root = ReadAssemblyDefinition(RuntimeAssemblyName);
        var platforms = ReadStringArray(root, "includePlatforms");

        Assert.That(
            platforms,
            Does.Not.Contain("Editor"),
            "The runtime assembly must be available in player builds, not restricted to the Editor.");
    }

    [Test]
    public void EditorAssembly_IsEditorOnlyAndReferencesRuntime()
    {
        var root = ReadAssemblyDefinition(EditorAssemblyName);
        var platforms = ReadStringArray(root, "includePlatforms");
        var references = ReadStringArray(root, "references");

        Assert.That(platforms, Does.Contain("Editor"), "The editor assembly must be restricted to the Editor platform.");
        Assert.That(references, Does.Contain(RuntimeAssemblyName), "The editor assembly must reference the runtime assembly.");
    }

    [Test]
    public void AssemblyDefinitions_DoNotReferenceUnityAssembliesExplicitly()
    {
        // Unity assemblies are resolved implicitly; explicit references would break in player builds.
        foreach (var assemblyName in AllAssemblyNames())
        {
            var references = ReadStringArray(ReadAssemblyDefinition(assemblyName), "references");
            var unityReferences = references
                .Where(reference => reference.StartsWith("UnityEngine", System.StringComparison.OrdinalIgnoreCase))
                .ToArray();

            Assert.That(unityReferences, Is.Empty, $"{assemblyName} references: {string.Join(", ", unityReferences)}");
        }
    }

    [Test]
    public void EveryAssemblyReference_ResolvesToAnAssemblyDefinition()
    {
        // AUD-001: an asmdef reference is resolved by the *name* of another asmdef. A reference to an assembly that has
        // no asmdef anywhere in the package leaves the adapter unable to compile, and nothing else in the suite noticed.
        var declared = AllAssemblyNames();
        var unresolved = new List<string>();

        foreach (var assemblyName in declared)
        {
            foreach (var reference in ReadStringArray(ReadAssemblyDefinition(assemblyName), "references"))
            {
                if (!declared.Contains(reference))
                {
                    unresolved.Add($"{assemblyName} -> {reference}");
                }
            }
        }

        Assert.That(
            unresolved,
            Is.Empty,
            "Every assembly reference must name an assembly definition in this repository: " + string.Join(", ", unresolved));
    }

    [Test]
    public void LibraryAssemblies_ExistAndHaveNoEngineReferences()
    {
        foreach (var assemblyName in LibraryAssemblyNames())
        {
            var root = ReadAssemblyDefinition(assemblyName);

            Assert.That(
                root.GetProperty("noEngineReferences").GetBoolean(),
                Is.True,
                $"{assemblyName} must not reference Unity engine assemblies: the core is engine-independent.");
            Assert.That(
                ReadStringArray(root, "includePlatforms"),
                Is.Empty,
                $"{assemblyName} must build for every platform, including players.");
            Assert.That(
                root.GetProperty("autoReferenced").GetBoolean(),
                Is.True,
                $"{assemblyName} must be referenced automatically so game code can use it without wiring.");
        }
    }

    [Test]
    public void RuntimeAssembly_DoesNotDependOnSerialization()
    {
        // AUD-020: the runtime adapter never used the serializer, but referencing it forced System.Text.Json on every
        // consumer — a dependency Unity does not ship.
        var references = ReadStringArray(ReadAssemblyDefinition(RuntimeAssemblyName), "references");

        Assert.That(references, Does.Not.Contain("DungeonForge.Serialization"));
    }

    [Test]
    public void OptionalAssemblies_AreGuardedByTheSerializationDefine()
    {
        // The serializer needs System.Text.Json, which is not in the Unity API profile. It must therefore be skipped
        // unless the project opts in, or importing the package would fail to compile for everyone.
        foreach (var assemblyName in new[] { "DungeonForge.Serialization", "DungeonForge.Unity.Editor.Json" })
        {
            var root = ReadAssemblyDefinition(assemblyName);
            var constraints = ReadStringArray(root, "defineConstraints");

            Assert.That(
                constraints,
                Does.Contain("DUNGEONFORGE_SERIALIZATION"),
                $"{assemblyName} must be guarded by DUNGEONFORGE_SERIALIZATION.");
        }
    }

    [Test]
    public void LibraryAssemblies_CarryTheirOwnIsExternalInitShim()
    {
        // AUD-002: records need IsExternalInit, netstandard2.1 does not ship it, and Unity compiles only the files it is
        // given. Each assembly therefore carries an internal copy inside its own folder, which also means the repo build
        // needs no MSBuild injection at all.
        var contents = new Dictionary<string, string>();

        foreach (var projectName in LibraryAssemblyNames())
        {
            var path = Path.Combine(RepositoryLayout.ProjectDirectory(projectName), "Compatibility", "IsExternalInit.cs");
            Assert.That(File.Exists(path), Is.True, $"Missing compatibility shim: {path}");
            contents[projectName] = File.ReadAllText(path);
        }

        var distinct = contents.Values.Distinct().Count();
        Assert.That(distinct, Is.EqualTo(1), "The IsExternalInit shims must be byte-identical copies.");
    }

    [Test]
    public void BuildProps_DoNotInjectSourceFilesIntoLibraryCompilations()
    {
        // The shim must be compiled because it lives in the project folder, not because a build prop adds it. A prop
        // would silently be ignored by Unity.
        var props = File.ReadAllText(Path.Combine(RepositoryLayout.Root, "Directory.Build.props"));

        Assert.That(props, Does.Not.Contain("IsExternalInit"));
        Assert.That(props, Does.Not.Contain("<Compile Include"));
    }

    private static IEnumerable<string> LibraryAssemblyNames() =>
        new[] { "DungeonForge.Core", "DungeonForge.Generation", "DungeonForge.Serialization" };

    private static IReadOnlyCollection<string> AllAssemblyNames()
    {
        var names = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (var projectDirectory in Directory.EnumerateDirectories(RepositoryLayout.SrcDirectory))
        {
            foreach (var path in Directory.EnumerateFiles(projectDirectory, "*.asmdef", SearchOption.AllDirectories))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                var name = document.RootElement.GetProperty("name").GetString();
                Assert.That(name, Is.Not.Null.And.Not.Empty, $"Assembly definition without a name: {path}");
                names.Add(name!);
            }
        }

        Assert.That(names, Is.Not.Empty, "No assembly definitions were found under src/.");
        return names;
    }

    private static string AssemblyDefinitionPath(string assemblyName) =>
        Path.Combine(RepositoryLayout.ProjectDirectory(assemblyName), assemblyName + ".asmdef");

    private static JsonElement ReadAssemblyDefinition(string assemblyName)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AssemblyDefinitionPath(assemblyName)));
        return document.RootElement.Clone();
    }

    private static IReadOnlyList<string> ReadStringArray(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.Array)
        {
            return new List<string>();
        }

        return property.EnumerateArray()
            .Select(element => element.GetString() ?? string.Empty)
            .ToList();
    }
}
