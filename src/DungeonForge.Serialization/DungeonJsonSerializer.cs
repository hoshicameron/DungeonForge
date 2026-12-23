using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;

namespace DungeonForge.Serialization
{
    /// <summary>
    /// Writes and reads DungeonForge data as versioned JSON.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Uses <c>System.Text.Json</c>'s low-level <see cref="Utf8JsonWriter"/> and <see cref="JsonDocument"/> rather than
    /// reflection-based converters. Three reasons, recorded in ADR-0021: the schema is explicit in code and cannot drift
    /// from the documentation, there is no reflection to break under IL2CPP or trimming, and a missing or mistyped
    /// property produces a diagnostic of ours instead of a framework exception.
    /// </para>
    /// <para>
    /// Seeds are written as strings because a <see cref="ulong"/> does not fit a JSON number without losing precision in
    /// hosts that parse numbers as doubles. Room identifiers and coordinates are small integers and are written as
    /// numbers.
    /// </para>
    /// <para>
    /// Output is deterministic: the same dungeon always produces byte-identical text, so a serialized dungeon can be
    /// compared, hashed, or diffed.
    /// </para>
    /// </remarks>
    public sealed class DungeonJsonSerializer : IDungeonSerializer
    {
        /// <inheritdoc />
        public string FormatVersion => DungeonFormat.FormatVersion;

        /// <inheritdoc />
        public string Serialize(DungeonDocument document)
        {
            if (document is null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            return Write(writer =>
            {
                writer.WriteStartObject();
                writer.WriteString("format", DungeonFormat.DocumentFormat);
                writer.WriteString("formatVersion", DungeonFormat.FormatVersion);
                writer.WriteString("generatorVersion", document.GeneratorVersion.Value);
                writer.WritePropertyName("settings");
                WriteSettingsBody(writer, document.Settings);
                writer.WritePropertyName("dungeon");
                WriteDungeonBody(writer, document.Dungeon);
                writer.WriteEndObject();
            });
        }

        /// <inheritdoc />
        public DungeonDocument Deserialize(string text)
        {
            using var document = Parse(text, DungeonFormat.DocumentFormat);
            var root = document.RootElement;

            var versionText = RequireString(root, "generatorVersion");
            GeneratorVersion version;
            try
            {
                version = new GeneratorVersion(versionText);
            }
            catch (ArgumentException exception)
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"'{versionText}' is not a valid generator version."),
                    exception);
            }

            return new DungeonDocument(
                version,
                ReadSettings(Require(root, "settings", JsonValueKind.Object)),
                ReadDungeon(Require(root, "dungeon", JsonValueKind.Object)));
        }

        /// <inheritdoc />
        public string SerializeSettings(GenerationSettings settings)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return Write(writer =>
            {
                writer.WriteStartObject();
                writer.WriteString("format", DungeonFormat.SettingsFormat);
                writer.WriteString("formatVersion", DungeonFormat.FormatVersion);
                WriteSettingsFields(writer, settings);
                writer.WriteEndObject();
            });
        }

        /// <inheritdoc />
        public GenerationSettings DeserializeSettings(string text)
        {
            using var document = Parse(text, DungeonFormat.SettingsFormat);
            return ReadSettings(document.RootElement);
        }

        /// <inheritdoc />
        public string SerializeDungeon(LogicalDungeon dungeon)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            return Write(writer =>
            {
                writer.WriteStartObject();
                writer.WriteString("format", DungeonFormat.DungeonFormatName);
                writer.WriteString("formatVersion", DungeonFormat.FormatVersion);
                WriteDungeonFields(writer, dungeon);
                writer.WriteEndObject();
            });
        }

        /// <inheritdoc />
        public LogicalDungeon DeserializeDungeon(string text)
        {
            using var document = Parse(text, DungeonFormat.DungeonFormatName);
            return ReadDungeon(document.RootElement);
        }

        private static string Write(Action<Utf8JsonWriter> body)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                body(writer);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static void WriteSettingsBody(Utf8JsonWriter writer, GenerationSettings settings)
        {
            writer.WriteStartObject();
            WriteSettingsFields(writer, settings);
            writer.WriteEndObject();
        }

        private static void WriteSettingsFields(Utf8JsonWriter writer, GenerationSettings settings)
        {
            writer.WriteString("seed", settings.Seed.ToString(CultureInfo.InvariantCulture));
            writer.WritePropertyName("bounds");
            WriteRect(writer, settings.Bounds);
            writer.WritePropertyName("roomCount");
            WriteRange(writer, settings.RoomCount);
            writer.WritePropertyName("roomWidth");
            WriteRange(writer, settings.RoomWidth);
            writer.WritePropertyName("roomHeight");
            WriteRange(writer, settings.RoomHeight);
            writer.WriteNumber("minimumRoomSpacing", settings.MinimumRoomSpacing);
        }

        private static void WriteDungeonBody(Utf8JsonWriter writer, LogicalDungeon dungeon)
        {
            writer.WriteStartObject();
            WriteDungeonFields(writer, dungeon);
            writer.WriteEndObject();
        }

        private static void WriteDungeonFields(Utf8JsonWriter writer, LogicalDungeon dungeon)
        {
            writer.WritePropertyName("bounds");
            WriteRect(writer, dungeon.Bounds);

            writer.WriteStartArray("rooms");
            foreach (var room in dungeon.Rooms)
            {
                writer.WriteStartObject();
                writer.WriteNumber("id", room.Id.Value);
                writer.WriteNumber("x", room.Bounds.X);
                writer.WriteNumber("y", room.Bounds.Y);
                writer.WriteNumber("width", room.Bounds.Width);
                writer.WriteNumber("height", room.Bounds.Height);
                writer.WriteString("role", room.Role.Key);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();

            writer.WriteStartArray("connections");
            foreach (var connection in dungeon.Connections)
            {
                writer.WriteStartObject();
                writer.WriteNumber("id", connection.Id.Value);
                writer.WriteNumber("from", connection.From.Value);
                writer.WriteNumber("to", connection.To.Value);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        private static void WriteRect(Utf8JsonWriter writer, GridRect rect)
        {
            writer.WriteStartObject();
            writer.WriteNumber("x", rect.X);
            writer.WriteNumber("y", rect.Y);
            writer.WriteNumber("width", rect.Width);
            writer.WriteNumber("height", rect.Height);
            writer.WriteEndObject();
        }

        private static void WriteRange(Utf8JsonWriter writer, IntRange range)
        {
            writer.WriteStartObject();
            writer.WriteNumber("min", range.Min);
            writer.WriteNumber("max", range.Max);
            writer.WriteEndObject();
        }

        private static JsonDocument Parse(string text, string expectedFormat)
        {
            if (text is null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(text);
            }
            catch (JsonException exception)
            {
                throw new DungeonSerializationException("The text is not valid JSON.", exception);
            }

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                document.Dispose();
                throw new DungeonSerializationException("The document root must be a JSON object.");
            }

            try
            {
                ValidateHeader(document.RootElement, expectedFormat);
            }
            catch
            {
                document.Dispose();
                throw;
            }

            return document;
        }

        private static void ValidateHeader(JsonElement root, string expectedFormat)
        {
            var format = RequireString(root, "format");
            if (!string.Equals(format, expectedFormat, StringComparison.Ordinal))
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"Expected a '{expectedFormat}' document but found '{format}'."));
            }

            var version = RequireString(root, "formatVersion");
            if (!string.Equals(version, DungeonFormat.FormatVersion, StringComparison.Ordinal))
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant(
                        $"Unsupported '{expectedFormat}' format version '{version}'; this build reads '{DungeonFormat.FormatVersion}'."));
            }
        }

        private static GenerationSettings ReadSettings(JsonElement element)
        {
            var seed = ParseSeed(RequireString(element, "seed"));
            var bounds = ReadRect(Require(element, "bounds", JsonValueKind.Object));
            var roomCount = ReadRange(Require(element, "roomCount", JsonValueKind.Object), "roomCount");
            var roomWidth = ReadRange(Require(element, "roomWidth", JsonValueKind.Object), "roomWidth");
            var roomHeight = ReadRange(Require(element, "roomHeight", JsonValueKind.Object), "roomHeight");
            var spacing = RequireInt32(element, "minimumRoomSpacing");

            try
            {
                return new GenerationSettings(seed, bounds, roomCount, roomWidth, roomHeight, spacing);
            }
            catch (ArgumentException exception)
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"The settings are not valid: {exception.Message}"),
                    exception);
            }
        }

        private static LogicalDungeon ReadDungeon(JsonElement element)
        {
            var bounds = ReadRect(Require(element, "bounds", JsonValueKind.Object));
            var builder = new LogicalDungeonBuilder(bounds);

            var roomIndex = 0;
            foreach (var roomElement in Require(element, "rooms", JsonValueKind.Array).EnumerateArray())
            {
                if (roomElement.ValueKind != JsonValueKind.Object)
                {
                    throw new DungeonSerializationException(
                        FormattableString.Invariant($"Room entry {roomIndex} must be a JSON object."));
                }

                var id = RequireInt32(roomElement, "id");
                var rect = ReadRect(roomElement);
                var role = ReadRole(roomElement);

                try
                {
                    builder.AddRoom(new Room(new RoomId(id), rect, role));
                }
                catch (ArgumentException exception)
                {
                    throw new DungeonSerializationException(
                        FormattableString.Invariant($"Room entry {roomIndex} is not valid: {exception.Message}"),
                        exception);
                }

                roomIndex++;
            }

            var connectionIndex = 0;
            foreach (var connectionElement in Require(element, "connections", JsonValueKind.Array).EnumerateArray())
            {
                if (connectionElement.ValueKind != JsonValueKind.Object)
                {
                    throw new DungeonSerializationException(
                        FormattableString.Invariant($"Connection entry {connectionIndex} must be a JSON object."));
                }

                var id = RequireInt32(connectionElement, "id");
                if (id != connectionIndex)
                {
                    throw new DungeonSerializationException(
                        FormattableString.Invariant(
                            $"Connection entry {connectionIndex} carries identifier {id}; connections must be listed in identifier order."));
                }

                var from = RequireInt32(connectionElement, "from");
                var to = RequireInt32(connectionElement, "to");
                try
                {
                    builder.Connect(new RoomId(from), new RoomId(to));
                }
                catch (ArgumentException exception)
                {
                    throw new DungeonSerializationException(
                        FormattableString.Invariant($"Connection entry {connectionIndex} is not valid: {exception.Message}"),
                        exception);
                }

                connectionIndex++;
            }

            return builder.Build();
        }

        private static GridRect ReadRect(JsonElement element)
        {
            var x = RequireInt32(element, "x");
            var y = RequireInt32(element, "y");
            var width = RequireInt32(element, "width");
            var height = RequireInt32(element, "height");

            try
            {
                return new GridRect(x, y, width, height);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"Rectangle ({x}, {y}, {width}x{height}) is not valid: {exception.Message}"),
                    exception);
            }
        }

        private static IntRange ReadRange(JsonElement element, string name)
        {
            var min = RequireInt32(element, "min");
            var max = RequireInt32(element, "max");

            try
            {
                return new IntRange(min, max);
            }
            catch (ArgumentException exception)
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"Range '{name}' is not valid: {exception.Message}"),
                    exception);
            }
        }

        private static RoomRole ReadRole(JsonElement element)
        {
            var key = RequireString(element, "role");
            if (!RoomRole.TryCreate(key, out var role))
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"'{key}' is not a valid room role."));
            }

            return role;
        }

        private static ulong ParseSeed(string text)
        {
            if (!ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seed))
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"'{text}' is not a valid seed; expected an unsigned 64-bit integer."));
            }

            return seed;
        }

        private static JsonElement Require(JsonElement parent, string name, JsonValueKind kind)
        {
            if (!parent.TryGetProperty(name, out var value))
            {
                throw new DungeonSerializationException(FormattableString.Invariant($"Missing property '{name}'."));
            }

            if (value.ValueKind != kind)
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"Property '{name}' must be {kind} but is {value.ValueKind}."));
            }

            return value;
        }

        private static string RequireString(JsonElement parent, string name) =>
            Require(parent, name, JsonValueKind.String).GetString()!;

        private static int RequireInt32(JsonElement parent, string name)
        {
            var element = Require(parent, name, JsonValueKind.Number);
            if (!element.TryGetInt32(out var value))
            {
                throw new DungeonSerializationException(
                    FormattableString.Invariant($"Property '{name}' must fit in a 32-bit integer."));
            }

            return value;
        }
    }
}
