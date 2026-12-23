using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;

namespace DungeonForge.TestSupport;

/// <summary>
/// Loads built DungeonForge assemblies for metadata inspection (target framework, references).
/// Used by structural guards; no production code is executed.
/// </summary>
public static class AssemblyProbe
{
    public const string NetStandard21TargetFramework = ".NETStandard,Version=v2.1";

    public static string LocatePath(string assemblyName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, assemblyName + ".dll");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Expected '{assemblyName}.dll' in the test output directory '{AppContext.BaseDirectory}'.",
                path);
        }

        return path;
    }

    public static Assembly Load(string assemblyName) => Assembly.LoadFrom(LocatePath(assemblyName));

    public static string GetTargetFramework(string assemblyName)
    {
        var assembly = Load(assemblyName);

        var attribute = assembly.GetCustomAttribute<TargetFrameworkAttribute>();
        if (attribute is not null)
        {
            return attribute.FrameworkName;
        }

        // The .NET SDK does not emit TargetFrameworkAttribute for netstandard targets. The
        // compiler-emitted reference to netstandard 2.1 is equivalent evidence of the target.
        var netStandardReference = assembly.GetReferencedAssemblies()
            .FirstOrDefault(reference => string.Equals(reference.Name, "netstandard", StringComparison.Ordinal));

        if (netStandardReference?.Version == new Version(2, 1, 0, 0))
        {
            return NetStandard21TargetFramework;
        }

        throw new InvalidOperationException(
            $"Assembly '{assemblyName}' does not declare a {nameof(TargetFrameworkAttribute)} " +
            $"and does not reference netstandard 2.1 (references: {string.Join(", ", assembly.GetReferencedAssemblies().Select(r => r.Name))}).");
    }

    public static string[] GetProjectReferences(string assemblyName) =>
        Load(assemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("DungeonForge", StringComparison.Ordinal))
            .ToArray();

    public static string[] GetUnityReferences(string assemblyName) =>
        Load(assemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("UnityEngine", StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("UnityEditor", StringComparison.OrdinalIgnoreCase))
            .ToArray();
}
