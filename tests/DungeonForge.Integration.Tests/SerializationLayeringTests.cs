using System;
using System.Linq;
using DungeonForge.TestSupport;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Layering checks for the serialization layer. They live in the integration suite because only this
/// project references all three libraries (Generation.Tests deliberately does not reference Serialization).
/// </summary>
[TestFixture]
public sealed class SerializationLayeringTests
{
    private static readonly string[] AllowedProjectReferences = { "DungeonForge.Core", "DungeonForge.Generation" };

    [Test]
    public void SerializationAssembly_TargetsNetStandard21()
    {
        Assert.That(
            AssemblyProbe.GetTargetFramework("DungeonForge.Serialization"),
            Is.EqualTo(AssemblyProbe.NetStandard21TargetFramework));
    }

    [Test]
    public void SerializationAssembly_ReferencesOnlyCoreAndGeneration()
    {
        var unexpected = AssemblyProbe.GetProjectReferences("DungeonForge.Serialization")
            .Except(AllowedProjectReferences, StringComparer.Ordinal)
            .ToArray();

        Assert.That(unexpected, Is.Empty, $"Unexpected project references: {string.Join(", ", unexpected)}");
    }

    [Test]
    public void SerializationAssembly_ReferencesNoUnityAssemblies()
    {
        Assert.That(AssemblyProbe.GetUnityReferences("DungeonForge.Serialization"), Is.Empty);
    }

    [TestCase("DungeonForge.Core")]
    [TestCase("DungeonForge.Generation")]
    [TestCase("DungeonForge.Serialization")]
    public void LibraryAssembly_IsLoadableAndTargetsNetStandard21(string assemblyName)
    {
        Assert.That(AssemblyProbe.LocatePath(assemblyName), Does.Exist);
        Assert.That(AssemblyProbe.GetUnityReferences(assemblyName), Is.Empty);
    }
}
