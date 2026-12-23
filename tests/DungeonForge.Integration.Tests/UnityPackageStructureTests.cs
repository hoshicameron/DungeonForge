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
        foreach (var assemblyName in new[] { RuntimeAssemblyName, EditorAssemblyName })
        {
            var references = ReadStringArray(ReadAssemblyDefinition(assemblyName), "references");
            var unityReferences = references
                .Where(reference => reference.StartsWith("UnityEngine", System.StringComparison.OrdinalIgnoreCase))
                .ToArray();

            Assert.That(unityReferences, Is.Empty, $"{assemblyName} references: {string.Join(", ", unityReferences)}");
        }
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
