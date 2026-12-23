using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DungeonForge.Packaging;

/// <summary>
/// Builds and verifies the distributable Unity package.
/// </summary>
/// <remarks>
/// <para>
/// Run from the repository root:
/// </para>
/// <code>
/// dotnet run --project tools/DungeonForge.Package -- --output artifacts
/// </code>
/// <para>
/// The tool does four things, in order, and stops at the first one that fails: check the assembly-definition graph,
/// assemble the package layout, compile the engine-independent libraries with no repository build infrastructure in
/// scope, and archive the result with a hash. Each step corresponds to a v1.0.0 audit finding (AUD-001, AUD-002,
/// AUD-003).
/// </para>
/// </remarks>
public static class Program
{
    /// <summary>
    /// Entry point.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Zero on success, one on failure.</returns>
    public static int Main(string[] args)
    {
        var options = Options.Parse(args);
        if (options.ShowHelp)
        {
            Console.WriteLine(Options.Usage);
            return 0;
        }

        var failures = new List<string>();
        var repository = options.Repository ?? FindRepositoryRoot();

        Console.WriteLine(FormattableString.Invariant($"Repository: {repository}"));

        var assemblyErrors = AssemblyDefinitionValidator.Validate(repository);
        failures.AddRange(assemblyErrors);
        Console.WriteLine(FormattableString.Invariant($"Assembly definitions: {assemblyErrors.Count} problem(s)."));

        PackagePlan plan;
        try
        {
            plan = PackagePlanFactory.Create(repository);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            Console.WriteLine("error: " + exception.Message);
            return 1;
        }

        Console.WriteLine(FormattableString.Invariant($"Package: {PackagePlanFactory.Describe(plan)}"));

        var packageDirectory = Path.Combine(options.Output, "DungeonForge");
        PackageWriter.Write(plan, packageDirectory);
        Console.WriteLine(FormattableString.Invariant($"Written: {packageDirectory}"));

        var packageAssemblyErrors = AssemblyDefinitionValidator.Validate(packageDirectory);
        foreach (var error in packageAssemblyErrors)
        {
            failures.Add("package: " + error);
        }

        if (!options.SkipCompile)
        {
            var workRoot = Path.Combine(Path.GetTempPath(), "dungeonforge-standalone-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
            try
            {
                var compileErrors = StandaloneCompiler.Compile(repository, workRoot);
                failures.AddRange(compileErrors);
                Console.WriteLine(FormattableString.Invariant(
                    $"Standalone compilation: {(compileErrors.Count == 0 ? "ok" : compileErrors.Count + " failure(s)")}."));
            }
            finally
            {
                if (Directory.Exists(workRoot))
                {
                    Directory.Delete(workRoot, recursive: true);
                }
            }
        }
        else
        {
            Console.WriteLine("Standalone compilation: skipped.");
        }

        var archive = Path.Combine(options.Output, FormattableString.Invariant($"DungeonForge-{plan.Version}.zip"));
        var hash = PackageWriter.CreateArchive(packageDirectory, archive, "DungeonForge");
        Console.WriteLine(FormattableString.Invariant($"Archive: {archive}"));
        Console.WriteLine(FormattableString.Invariant($"SHA-256: {hash}"));

        if (failures.Count > 0)
        {
            Console.WriteLine();
            foreach (var failure in failures)
            {
                Console.WriteLine("error: " + failure);
            }

            return 1;
        }

        Console.WriteLine("Package verified.");
        return 0;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DungeonForge.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    private sealed class Options
    {
        internal const string Usage =
            "Usage: DungeonForge.Package [options]\n" +
            "\n" +
            "  --repository <path>  Repository root; found by walking up from the working directory when omitted.\n" +
            "  --output <path>      Output directory; defaults to 'artifacts'.\n" +
            "  --skip-compile       Skip the standalone compilation check (faster, weaker).\n" +
            "  --help               Show this text.\n";

        internal string? Repository { get; private set; }

        internal string Output { get; private set; } = "artifacts";

        internal bool SkipCompile { get; private set; }

        internal bool ShowHelp { get; private set; }

        internal static Options Parse(IReadOnlyList<string> args)
        {
            var options = new Options();
            for (var index = 0; index < args.Count; index++)
            {
                var argument = args[index];
                switch (argument)
                {
                    case "--repository":
                        options.Repository = Next(args, ref index, argument);
                        break;
                    case "--output":
                        options.Output = Next(args, ref index, argument);
                        break;
                    case "--skip-compile":
                        options.SkipCompile = true;
                        break;
                    case "--help":
                    case "-h":
                        options.ShowHelp = true;
                        break;
                    default:
                        throw new ArgumentException(FormattableString.Invariant($"Unknown argument '{argument}'.\n{Usage}"));
                }
            }

            return options;
        }

        private static string Next(IReadOnlyList<string> args, ref int index, string argument)
        {
            if (index + 1 >= args.Count)
            {
                throw new ArgumentException(FormattableString.Invariant($"'{argument}' needs a value."));
            }

            index++;
            return args[index];
        }
    }
}
