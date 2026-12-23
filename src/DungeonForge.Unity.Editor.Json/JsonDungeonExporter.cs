using System;
using System.IO;
using DungeonForge.Generation;
using DungeonForge.Serialization;

namespace DungeonForge.Unity.Editor.Json
{
    /// <summary>
    /// Writes a generated dungeon to disk as a versioned JSON document.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This type is the optional half of the editor's JSON export: it lives in its own assembly, which only compiles when
    /// <c>DUNGEONFORGE_SERIALIZATION</c> is defined and <c>System.Text.Json</c> is available. The preview window finds it
    /// by name at run time (see <c>DungeonJsonExport</c> in <c>DungeonForge.Unity.Editor</c>).
    /// </para>
    /// <para>
    /// The method signature is fixed: the bridge invokes it reflectively with <c>(result, path, out message)</c>.
    /// </para>
    /// </remarks>
    public static class JsonDungeonExporter
    {
        /// <summary>
        /// Serializes a successful result and writes it to <paramref name="path"/>.
        /// </summary>
        /// <param name="result">Result to write.</param>
        /// <param name="path">Absolute path of the file to create or overwrite.</param>
        /// <param name="message">Description of what happened.</param>
        /// <returns><see langword="true"/> when the file was written.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="result"/> or <paramref name="path"/> is null.</exception>
        public static bool TryExport(GenerationResult result, string path, out string message)
        {
            if (result is null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (path is null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (!result.Succeeded || result.Dungeon is null)
            {
                message = "Only a successful generation can be exported.";
                return false;
            }

            try
            {
                var json = new DungeonJsonSerializer().Serialize(
                    new DungeonDocument(result.Version, result.Settings, result.Dungeon));
                File.WriteAllText(path, json);
                message = FormattableString.Invariant($"Saved {json.Length} characters to {path}.");
                return true;
            }
            catch (IOException exception)
            {
                message = FormattableString.Invariant($"Could not write {path}: {exception.Message}");
                return false;
            }
            catch (UnauthorizedAccessException exception)
            {
                message = FormattableString.Invariant($"Could not write {path}: {exception.Message}");
                return false;
            }
            catch (DungeonSerializationException exception)
            {
                message = FormattableString.Invariant($"Serialization failed: {exception.Message}");
                return false;
            }
        }
    }
}
