using System;
using System.IO;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Rasterization;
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
    /// Assign a settings asset to preview the project's own configuration; with no asset assigned the window uses a
    /// built-in 72×40 configuration so it is useful the moment it opens (AUD-021).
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

        private static readonly GridRect DefaultBounds = new(0, 0, 72, 40);
        private static readonly IntRange DefaultRoomCount = new(8, 10);
        private static readonly IntRange DefaultRoomWidth = new(4, 7);
        private static readonly IntRange DefaultRoomHeight = new(4, 6);

        private string summary = "Press Generate to preview a dungeon.";
        private string preview = string.Empty;
        private GenerationResult? lastResult;

        /// <summary>
        /// Gets or sets the seed to preview.
        /// </summary>
        public long Seed { get; set; } = 20240601L;

        /// <summary>
        /// Gets or sets the layout strategy to preview when no settings asset is assigned.
        /// </summary>
        public DungeonPlacerKind Placer { get; set; } = DungeonPlacerKind.Bsp;

        /// <summary>
        /// Gets or sets the settings asset to preview. When null, a built-in configuration is used.
        /// </summary>
        public DungeonGenerationSettings? Settings { get; set; }

        /// <summary>
        /// Gets the one-line summary of the last preview.
        /// </summary>
        public string Summary => summary;

        /// <summary>
        /// Gets the ASCII map of the last preview.
        /// </summary>
        public string PreviewText => preview;

        /// <summary>
        /// Gets a value indicating whether the last preview can be exported to JSON.
        /// </summary>
        public bool CanSaveJson => lastResult is { Succeeded: true } && DungeonJsonExport.IsAvailable;

        /// <summary>
        /// Opens the window.
        /// </summary>
        [MenuItem(MenuPath)]
        public static void Open() => GetWindow<DungeonPreviewWindow>("DungeonForge");

        /// <summary>
        /// Generates a preview with the current seed, settings asset, and strategy.
        /// </summary>
        public void GeneratePreview()
        {
            var generation = BuildGenerationSettings();
            if (generation is null)
            {
                return;
            }

            var result = DungeonGeneratorBehaviour.CreateGenerator(generation, Placer).Generate();
            lastResult = result;

            if (!result.Succeeded || result.Dungeon == null)
            {
                summary = FormattableString.Invariant($"Generation failed for seed {Seed}.");
                preview = string.Empty;
                return;
            }

            var grid = new CorridorRasterizer().Rasterize(result.Dungeon, BuildRasterizationSettings());
            preview = grid.ToAscii();
            summary = FormattableString.Invariant(
                $"Seed {Seed}: {result.Dungeon.Rooms.Count} rooms, {result.Dungeon.Connections.Count} connections, {grid.CountOf(TileKind.Floor)} floor tiles.");
        }

        /// <summary>
        /// Writes the last preview to <c>Assets/dungeon.json</c>.
        /// </summary>
        /// <returns>
        /// The path written, or <see langword="null"/> when there is nothing to save or JSON export is not enabled.
        /// </returns>
        public string? SaveToAssets()
        {
            if (lastResult is not { Succeeded: true })
            {
                return null;
            }

            var path = Path.Combine(Application.dataPath, "dungeon.json");
            if (!DungeonJsonExport.TryExport(lastResult, path, out var message))
            {
                Debug.LogError(message);
                return null;
            }

            AssetDatabase.Refresh();
            Debug.Log(message);
            return path;
        }

        private GenerationSettings? BuildGenerationSettings()
        {
            if (Settings == null)
            {
                return new GenerationSettings(
                    unchecked((ulong)Seed),
                    DefaultBounds,
                    DefaultRoomCount,
                    DefaultRoomWidth,
                    DefaultRoomHeight);
            }

            var problems = Settings.Validate();
            if (problems.Count > 0)
            {
                summary = "Settings asset is invalid: " + problems[0].Message;
                preview = string.Empty;
                lastResult = null;
                return null;
            }

            Placer = Settings.Placer;
            return Settings.ToGenerationSettings().WithSeed(unchecked((ulong)Seed));
        }

        private RasterizationSettings BuildRasterizationSettings() =>
            Settings != null ? Settings.ToRasterizationSettings() : new RasterizationSettings();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Preview only. Runtime generation happens through DungeonGeneratorBehaviour.",
                MessageType.Info);

            Settings = (DungeonGenerationSettings?)EditorGUILayout.ObjectField(
                "Settings (optional)",
                Settings,
                typeof(DungeonGenerationSettings),
                false);

            Seed = EditorGUILayout.LongField("Seed", Seed);
            if (Settings == null)
            {
                Placer = (DungeonPlacerKind)EditorGUILayout.EnumPopup("Placer", Placer);
            }

            if (GUILayout.Button("Generate preview"))
            {
                GeneratePreview();
            }

            if (lastResult is { Succeeded: true } && GUILayout.Button("Save JSON to Assets/dungeon.json"))
            {
                SaveToAssets();
            }

            EditorGUILayout.LabelField(summary);
            preview = EditorGUILayout.TextArea(preview, GUILayout.ExpandHeight(true));
        }
    }
}
