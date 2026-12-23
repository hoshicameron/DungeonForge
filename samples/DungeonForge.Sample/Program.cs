using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Constraints;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Serialization;

namespace DungeonForge.Sample
{
    /// <summary>
    /// Generates a dungeon, prints it, saves it, reloads it, and proves the reload is identical.
    /// </summary>
    /// <remarks>
    /// Run with <c>dotnet run --project samples/DungeonForge.Sample -- --seed 7</c>. The exit code is 0 only when
    /// generation, rasterization, and the JSON round trip all succeed, so CI can use this as a smoke test. Everything
    /// here uses fixed seeds, so the output is reproducible on any machine.
    /// </remarks>
    public static class Program
    {
        /// <summary>
        /// Entry point.
        /// </summary>
        /// <param name="args">Optional <c>--seed &lt;value&gt;</c>.</param>
        /// <returns>0 on success, 1 on failure.</returns>
        public static int Main(string[] args)
        {
            var seed = ParseSeed(args);
            var settings = new GenerationSettings(
                seed,
                new GridRect(0, 0, 72, 40),
                new IntRange(8, 10),
                new IntRange(5, 8),
                new IntRange(4, 7));

            var generator = new DungeonGenerator(
                settings,
                new BspRoomPlacer(),
                constraints: new IGenerationConstraint[] { new LoopConstraint(minimumLoops: 1) });

            var result = generator.Generate();
            if (!result.Succeeded || result.Dungeon is null)
            {
                Console.Error.WriteLine(FormattableString.Invariant($"Generation failed for seed {seed}."));
                foreach (var diagnostic in result.Diagnostics)
                {
                    Console.Error.WriteLine(diagnostic);
                }

                return 1;
            }

            var dungeon = result.Dungeon;
            var grid = new CorridorRasterizer().Rasterize(dungeon, new RasterizationSettings());

            Console.WriteLine(FormattableString.Invariant($"DungeonForge sample — seed {seed}, generator {result.Version}"));
            Console.WriteLine(FormattableString.Invariant(
                $"{dungeon.Rooms.Count} rooms, {dungeon.Connections.Count} connections, {grid.CountOf(TileKind.Floor)} floor tiles"));
            Console.WriteLine();
            Console.WriteLine("Rooms:");
            foreach (var room in dungeon.Rooms.OrderBy(room => room.Id.Value))
            {
                Console.WriteLine(FormattableString.Invariant($"  {room.Id} {room.Bounds} {room.Role}"));
            }

            Console.WriteLine();
            Console.WriteLine(grid.ToAscii());

            var serializer = new DungeonJsonSerializer();
            var document = new DungeonDocument(result.Version, result.Settings, dungeon);
            var json = serializer.Serialize(document);
            var path = Path.Combine(Directory.GetCurrentDirectory(), "dungeon.json");
            File.WriteAllText(path, json);

            var reloaded = serializer.Deserialize(json);
            var reloadedGrid = new CorridorRasterizer().Rasterize(reloaded.Dungeon, new RasterizationSettings());

            var originalRooms = string.Join("|", dungeon.Rooms.Select(room => room.ToString()));
            var reloadedRooms = string.Join("|", reloaded.Dungeon.Rooms.Select(room => room.ToString()));
            if (originalRooms != reloadedRooms || reloadedGrid.ToAscii() != grid.ToAscii())
            {
                Console.Error.WriteLine("The reloaded dungeon does not match the generated one.");
                return 1;
            }

            Console.WriteLine(FormattableString.Invariant($"Saved {json.Length} bytes to {path}"));
            Console.WriteLine(FormattableString.Invariant($"Fingerprint {Fingerprint(json)}"));
            Console.WriteLine("Reload produced an identical dungeon and grid.");
            return 0;
        }

        private static ulong ParseSeed(string[] args)
        {
            for (var index = 0; index < args.Length - 1; index++)
            {
                if (string.Equals(args[index], "--seed", StringComparison.Ordinal) &&
                    ulong.TryParse(args[index + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var seed))
                {
                    return seed;
                }
            }

            return 20240601UL;
        }

        private static string Fingerprint(string text)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var builder = new StringBuilder(hash.Length * 2);
            foreach (var value in hash)
            {
                builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }
}
