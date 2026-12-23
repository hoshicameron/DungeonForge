using System;
using System.Linq;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

/// <summary>
/// Enforces the layering rules from the specification (§14.1) for the assemblies this suite can see:
/// Core depends on nothing, Generation depends on Core only, and neither references Unity.
/// </summary>
[TestFixture]
public sealed class DependencyBoundaryTests
{
    [TestCase("DungeonForge.Core")]
    [TestCase("DungeonForge.Generation")]
    public void LibraryAssembly_TargetsNetStandard21(string assemblyName)
    {
        Assert.That(
            AssemblyProbe.GetTargetFramework(assemblyName),
            Is.EqualTo(AssemblyProbe.NetStandard21TargetFramework),
            $"'{assemblyName}' must target netstandard2.1.");
    }

    [TestCase("DungeonForge.Core", new string[0])]
    [TestCase("DungeonForge.Generation", new[] { "DungeonForge.Core" })]
    public void LibraryAssembly_ReferencesOnlyAllowedProjects(string assemblyName, string[] allowedProjectReferences)
    {
        var unexpected = AssemblyProbe.GetProjectReferences(assemblyName)
            .Except(allowedProjectReferences, StringComparer.Ordinal)
            .ToArray();

        Assert.That(
            unexpected,
            Is.Empty,
            $"'{assemblyName}' references projects outside its allowed boundary: {string.Join(", ", unexpected)}");
    }

    [TestCase("DungeonForge.Core")]
    [TestCase("DungeonForge.Generation")]
    public void LibraryAssembly_ReferencesNoUnityAssemblies(string assemblyName)
    {
        var unityReferences = AssemblyProbe.GetUnityReferences(assemblyName);

        Assert.That(unityReferences, Is.Empty, $"'{assemblyName}' references: {string.Join(", ", unityReferences)}");
    }
}
