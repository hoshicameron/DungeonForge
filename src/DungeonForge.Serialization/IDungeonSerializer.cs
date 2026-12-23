using DungeonForge.Core;
using DungeonForge.Generation;

namespace DungeonForge.Serialization
{
    /// <summary>
    /// Persists configuration and generated dungeons as versioned text.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Serialization lives outside the domain core and behind this interface (<c>DUNGEONFORGE_SPEC.md</c> §12.2), so the
    /// core and generation assemblies stay free of serialization dependencies and a host that prefers another format can
    /// supply its own implementation.
    /// </para>
    /// <para>
    /// Settings and dungeon documents are separate operations on purpose: they are separate artifacts with separate
    /// lifetimes, and the combined document is only a convenience for callers that need both.
    /// </para>
    /// </remarks>
    public interface IDungeonSerializer
    {
        /// <summary>
        /// Gets the format version this serializer writes and accepts.
        /// </summary>
        string FormatVersion { get; }

        /// <summary>
        /// Writes settings and dungeon together.
        /// </summary>
        /// <param name="document">Document to write.</param>
        /// <returns>Serialized text.</returns>
        string Serialize(DungeonDocument document);

        /// <summary>
        /// Reads settings and dungeon together.
        /// </summary>
        /// <param name="text">Serialized text.</param>
        /// <returns>The document.</returns>
        /// <exception cref="DungeonSerializationException">Thrown when the text is not a valid document of this version.</exception>
        DungeonDocument Deserialize(string text);

        /// <summary>
        /// Writes a configuration.
        /// </summary>
        /// <param name="settings">Configuration to write.</param>
        /// <returns>Serialized text.</returns>
        string SerializeSettings(GenerationSettings settings);

        /// <summary>
        /// Reads a configuration.
        /// </summary>
        /// <param name="text">Serialized text.</param>
        /// <returns>The configuration.</returns>
        /// <exception cref="DungeonSerializationException">Thrown when the text is not a valid settings document of this version.</exception>
        GenerationSettings DeserializeSettings(string text);

        /// <summary>
        /// Writes a dungeon.
        /// </summary>
        /// <param name="dungeon">Dungeon to write.</param>
        /// <returns>Serialized text.</returns>
        string SerializeDungeon(LogicalDungeon dungeon);

        /// <summary>
        /// Reads a dungeon.
        /// </summary>
        /// <param name="text">Serialized text.</param>
        /// <returns>The dungeon.</returns>
        /// <exception cref="DungeonSerializationException">Thrown when the text is not a valid dungeon document of this version.</exception>
        LogicalDungeon DeserializeDungeon(string text);
    }
}
