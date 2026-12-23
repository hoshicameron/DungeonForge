using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace DungeonForge.Packaging;

/// <summary>
/// Compiles each engine-independent library on its own, from a directory outside the repository.
/// </summary>
/// <remarks>
/// <para>
/// This is the check that would have caught AUD-002. Unity never reads <c>Directory.Build.props</c>, so any file the
/// libraries need must live inside the library folder. Compiling in a temporary directory means no props apply and no
/// source is injected from outside, which is exactly the Unity situation.
/// </para>
/// <para>
/// One project per library, because each becomes one assembly in Unity: compiling them together would hide a missing
/// reference between them and would make the <c>IsExternalInit</c> shims collide.
/// </para>
/// </remarks>
public static class StandaloneCompiler
{
    /// <summary>
    /// Libraries to compile: source folder, the libraries it references, and whether it needs System.Text.Json.
    /// </summary>
    /// <remarks>
    /// The references mirror the assembly graph in the package. Serialization needs the JSON package because it is the
    /// only library that uses it, which is exactly why it is optional in Unity (ADR-0024).
    /// </remarks>
    private static readonly (string Folder, string[] References, bool NeedsJson)[] Libraries =
    {
        ("src/DungeonForge.Core", Array.Empty<string>(), false),
        ("src/DungeonForge.Generation", new[] { "DungeonForge.Core" }, false),
        ("src/DungeonForge.Serialization", new[] { "DungeonForge.Core", "DungeonForge.Generation" }, true),
    };

    /// <summary>
    /// Version of System.Text.Json used for the Serialization check, matching <c>Directory.Packages.props</c>.
    /// </summary>
    private const string JsonVersion = "8.0.5";

    /// <summary>
    /// Compiles every engine-independent library.
    /// </summary>
    /// <param name="repositoryRoot">Absolute path of the repository root.</param>
    /// <param name="workRoot">Directory to create the temporary projects in; must be outside the repository.</param>
    /// <returns>One message per failure; empty when every library compiles.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="workRoot"/> is inside the repository.</exception>
    public static IReadOnlyList<string> Compile(string repositoryRoot, string workRoot)
    {
        var root = Path.GetFullPath(repositoryRoot);
        var work = Path.GetFullPath(workRoot);
        if (work.StartsWith(root, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The work directory must be outside the repository, or Directory.Build.props would apply and the check would prove nothing.",
                nameof(workRoot));
        }

        var errors = new List<string>();
        foreach (var (folder, references, needsJson) in Libraries)
        {
            var source = Path.Combine(root, folder.Replace('/', Path.DirectorySeparatorChar));
            var name = Path.GetFileName(source);
            var projectDirectory = Path.Combine(work, name);
            Directory.CreateDirectory(projectDirectory);
            File.WriteAllText(Path.Combine(projectDirectory, name + ".csproj"), Project(name, source, references, needsJson, work));

            var (exitCode, output) = Run("dotnet", "build -c Release --nologo -v quiet", projectDirectory);
            if (exitCode != 0)
            {
                errors.Add(FormattableString.Invariant($"{name} does not compile without repository build infrastructure:\n{output}"));
            }
        }

        return errors;
    }

    private static string Project(string name, string source, string[] references, bool needsJson, string work)
    {
        var items = new List<string>();
        if (needsJson)
        {
            items.Add("    <PackageReference Include=\"System.Text.Json\" Version=\"" + JsonVersion + "\" />");
        }

        foreach (var reference in references)
        {
            var path = Path.Combine(work, reference, reference + ".csproj").Replace(Path.DirectorySeparatorChar, '/');
            items.Add(FormattableString.Invariant($"    <ProjectReference Include=\"{path}\" />"));
        }

        var builder = new System.Text.StringBuilder();
        builder.AppendLine("<Project Sdk=\"Microsoft.NET.Sdk\">");
        builder.AppendLine("  <PropertyGroup>");
        builder.AppendLine("    <TargetFramework>netstandard2.1</TargetFramework>");
        builder.AppendLine("    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>");
        builder.AppendLine("    <LangVersion>12.0</LangVersion>");
        builder.AppendLine("    <Nullable>enable</Nullable>");
        builder.AppendLine("    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>");
        builder.AppendLine("    <EnableNETAnalyzers>false</EnableNETAnalyzers>");
        builder.AppendLine("    <NoWarn>CS1591</NoWarn>");
        builder.AppendLine(FormattableString.Invariant($"    <AssemblyName>{name}</AssemblyName>"));
        builder.AppendLine("  </PropertyGroup>");
        builder.AppendLine("  <ItemGroup>");
        builder.AppendLine(FormattableString.Invariant($"    <Compile Include=\"{source}/**/*.cs\" Exclude=\"{source}/bin/**/*.cs;{source}/obj/**/*.cs\" />"));
        builder.AppendLine("  </ItemGroup>");
        if (items.Count > 0)
        {
            builder.AppendLine("  <ItemGroup>");
            foreach (var item in items)
            {
                builder.AppendLine(item);
            }

            builder.AppendLine("  </ItemGroup>");
        }

        builder.AppendLine("</Project>");
        return builder.ToString();
    }

    private static (int ExitCode, string Output) Run(string fileName, string arguments, string workingDirectory)
    {
        var start = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start 'dotnet'.");
        var standardOutput = process.StandardOutput.ReadToEnd();
        var standardError = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, (standardOutput + standardError).Trim());
    }
}
