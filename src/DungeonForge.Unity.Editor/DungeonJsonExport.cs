using System;
using System.Reflection;
using DungeonForge.Generation;

namespace DungeonForge.Unity.Editor
{
    /// <summary>
    /// Optional bridge from the editor window to the JSON exporter.
    /// </summary>
    /// <remarks>
    /// <para>
    /// JSON serialization uses <c>System.Text.Json</c>, which is not part of the Unity API profile. Rather than making
    /// every project that imports DungeonForge carry that dependency, the serializer lives in an optional assembly
    /// (<c>DungeonForge.Serialization</c>, guarded by the <c>DUNGEONFORGE_SERIALIZATION</c> define) and the JSON export
    /// feature is discovered at run time. A project that enables serialization gets the button; a project that does not
    /// gets a clear message instead of a compile error (AUD-020).
    /// </para>
    /// <para>
    /// The lookup is by name so this assembly has no compile-time reference to the optional one. That is the whole point:
    /// an assembly definition reference cannot be made conditional, so a compile-time dependency would either force the
    /// dependency on everyone or break the import for everyone.
    /// </para>
    /// </remarks>
    internal static class DungeonJsonExport
    {
        private const string AssemblyName = "DungeonForge.Unity.Editor.Json";
        private const string ExporterTypeName = "DungeonForge.Unity.Editor.Json.JsonDungeonExporter";
        private const string MethodName = "TryExport";

        /// <summary>
        /// Gets a value indicating whether the JSON exporter is present in the project.
        /// </summary>
        public static bool IsAvailable => Resolve() is not null;

        /// <summary>
        /// Writes a dungeon to a file through the optional exporter.
        /// </summary>
        /// <param name="result">Result to write; must have succeeded.</param>
        /// <param name="path">Absolute path to write.</param>
        /// <param name="message">Success or failure detail.</param>
        /// <returns><see langword="true"/> when the file was written.</returns>
        public static bool TryExport(GenerationResult result, string path, out string message)
        {
            var method = Resolve();
            if (method is null)
            {
                message =
                    "JSON export is not enabled. Add System.Text.Json to the project and define DUNGEONFORGE_SERIALIZATION " +
                    "to compile DungeonForge.Serialization (see docs/guides/unity-integration.md).";
                return false;
            }

            var arguments = new object?[] { result, path, null };
            try
            {
                var exported = method.Invoke(null, arguments) is true;
                message = arguments[2] as string ?? string.Empty;
                return exported;
            }
            catch (TargetInvocationException exception)
            {
                message = exception.InnerException?.Message ?? exception.Message;
                return false;
            }
        }

        private static MethodInfo? Resolve()
        {
            var type = Type.GetType(ExporterTypeName + ", " + AssemblyName, throwOnError: false);
            var method = type?.GetMethod(MethodName, BindingFlags.Public | BindingFlags.Static);
            if (method is not null)
            {
                return method;
            }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(ExporterTypeName, throwOnError: false);
                method = type?.GetMethod(MethodName, BindingFlags.Public | BindingFlags.Static);
                if (method is not null)
                {
                    return method;
                }
            }

            return null;
        }
    }
}
