using System;
using System.Linq;
using System.Reflection;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace DungeonForge.Performance.Tests;

/// <summary>
/// BenchmarkDotNet entry point. Benchmarks are added alongside the algorithms they measure
/// (M3 onward); running the executable before that reports that no benchmarks are defined.
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        var assembly = typeof(Program).Assembly;

        if (!HasBenchmarks(assembly))
        {
            Console.WriteLine("No benchmarks are defined yet. Benchmarks are introduced with M3 (algorithms).");
            return 0;
        }

        BenchmarkSwitcher.FromAssembly(assembly).Run(args);
        return 0;
    }

    private static bool HasBenchmarks(Assembly assembly) =>
        assembly.GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .Any(method => method.GetCustomAttribute<BenchmarkAttribute>() is not null);
}
