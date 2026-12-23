namespace DungeonForge.Serialization
{
    /// <summary>
    /// Names and versions of the serialized formats.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Configuration and generated output are separate documents with separate format names, as required by
    /// <c>DUNGEONFORGE_SPEC.md</c> §12. A settings file can be stored, diffed, and version-controlled without carrying a
    /// dungeon with it, and a dungeon file can be stored without pretending it describes how to make another one.
    /// </para>
    /// <para>
    /// Version policy: a reader accepts exactly the version it was written for and rejects anything else with
    /// <see cref="DungeonSerializationException"/>. Unknown properties are ignored, so a newer writer that only adds
    /// fields still produces files an older reader can use; a changed or removed field requires a version bump, and the
    /// reader then refuses the file instead of guessing.
    /// </para>
    /// </remarks>
    public static class DungeonFormat
    {
        /// <summary>
        /// Format name of a settings document.
        /// </summary>
        public const string SettingsFormat = "dungeonforge.settings";

        /// <summary>
        /// Format name of a dungeon document.
        /// </summary>
        public const string DungeonFormatName = "dungeonforge.dungeon";

        /// <summary>
        /// Format name of a document holding settings and dungeon together.
        /// </summary>
        public const string DocumentFormat = "dungeonforge.document";

        /// <summary>
        /// Version written by this build and the only version it reads.
        /// </summary>
        public const string FormatVersion = "1.0";
    }
}
