using System;
using System.IO;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Serialization;
using DungeonForge.Unity.Runtime;
using UnityEditor;
using UnityEngine;

namespace DungeonForge.Unity.Editor
{
    /// <summary>
    /// Previews a dungeon inside the Editor without entering play mode.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Editor tooling is supplementary (<c>DUNGEONFORGE_SPEC.md</c> §2.5): this window generates through the same library
    /// code the runtime uses, so what a designer sees here is what the game produces for the same seed and settings. It
    /// deliberately does not own a second copy of any generation logic.
    /// </para>
    /// <para>
    /// The preview is text rather than tiles: it needs no scene, no tile assets, and no undo handling, and it is enough to
    /// judge whether a seed is worth using.
    /// </para>
    /// <para>
    /// The public members exist so the window can be driven from code — batch-mode validation, tests, or an automated
    /// screenshot job — rather than only by hand.
    /// </para>
    /// </remarks>
    public sealed class DungeonPreviewWindow : EditorWindow
    {
        private const string MenuPath = "Tools/DungeonForge/Dungeon Preview";

        private string summary = "Press Generate to preview a dungeon.";
        private string preview = string.Empty;
        private string lastJson = string.Empty;

        /// <summary>
        /// Gets or sets the seed to preview.
        /// </summary>
        public long Seed { get; set; } = 20240601L;

        /// <summary>
        /// Gets or sets the layout strategy to preview.
        /// </summary>
        public DungeonPlacerKind Placer { get; set; } = DungeonPlacerKind.Bsp;

        /// <summary>
        /// Gets the one-line summary of the last preview.
        /// </summary>
        public string Summary => summary;

        /// <summary>
        /// Gets the ASCII map of the last preview.
        /// </summary>
        public string PreviewText => preview;

        /// <summary>
        /// Opens the window.
        /// </summary>
        [MenuItem(MenuPath)]
        public static void Open() => GetWindow<DungeonPreviewWindow>("DungeonForge");

        /// <summary>
        /// Generates a preview with the current seed and strategy.
        /// </summary>
        public void GeneratePreview()
        {
            var settings = new GenerationSettings(
                unchecked((ulong)Seed),
                new GridRect(0, 0, 72, 40),
                new IntRange(8, 10),
                new IntRange(4, 7),
                new IntRange(4, 6));

            var result = DungeonGeneratorBehaviour.CreateGenerator(settings, Placer).Generate();
            if (!result.Succeeded || result.Dungeon == null)
            {
                summary = FormattableString.Invariant($"Generation failed for seed {Seed}.");
                preview = string.Empty;
                lastJson = string.Empty;
                return;
            }

            var grid = new CorridorRasterizer().Rasterize(result.Dungeon, new RasterizationSettings());
            preview = grid.ToAscii();
            summary = FormattableString.Invariant(
                $"Seed {Seed}: {result.Dungeon.Rooms.Count} rooms, {result.Dungeon.Connections.Count} connections, {grid.CountOf(TileKind.Floor)} floor tiles.");
            lastJson = new DungeonJsonSerializer().Serialize(
                new DungeonDocument(result.Version, result.Settings, result.Dungeon));
        }

        /// <summary>
        /// Writes the last preview to <c>Assets/dungeon.json</c>.
        /// </summary>
        /// <returns>The path written, or <see langword="null"/> when there is nothing to save.</returns>
        public string? SaveToAssets()
        {
            if (lastJson.Length == 0)
            {
                return null;
            }

            var path = Path.Combine(Application.dataPath, "dungeon.json");
            File.WriteAllText(path, lastJson);
            AssetDatabase.Refresh();
            Debug.Log(FormattableString.Invariant($"Saved dungeon to {path}"));
            return path;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Preview only. Runtime generation happens through DungeonGeneratorBehaviour.",
                MessageType.Info);

            Seed = EditorGUILayout.LongField("Seed", Seed);
            Placer = (DungeonPlacerKind)EditorGUILayout.EnumPopup("Placer", Placer);

            if (GUILayout.Button("Generate preview"))
            {
                GeneratePreview();
            }

            if (lastJson.Length > 0 && GUILayout.Button("Save JSON to Assets/dungeon.json"))
            {
                SaveToAssets();
            }

            EditorGUILayout.LabelField(summary);
            preview = EditorGUILayout.TextArea(preview, GUILayout.ExpandHeight(true));
        }
    }
}
