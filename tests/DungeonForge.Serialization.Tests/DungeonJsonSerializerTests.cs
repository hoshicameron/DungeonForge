using System;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using DungeonForge.Serialization;
using NUnit.Framework;

namespace DungeonForge.Serialization.Tests;

[TestFixture]
public sealed class DungeonJsonSerializerTests
{
    private static readonly DungeonJsonSerializer Serializer = new();

    private static GenerationSettings Settings(ulong seed = 424242UL) =>
        new(
            seed,
            new GridRect(0, 0, 48, 32),
            new IntRange(4, 6),
            new IntRange(4, 6),
            new IntRange(4, 6));

    private static LogicalDungeon SmallDungeon()
    {
        var builder = new LogicalDungeonBuilder(new GridRect(0, 0, 20, 12));
        builder.AddRoom(new GridRect(2, 2, 4, 3), RoomRole.Start);
        builder.AddRoom(new GridRect(12, 6, 5, 4), RoomRole.Exit);
        builder.Connect(new RoomId(0), new RoomId(1));
        return builder.Build();
    }

    [Test]
    public void Settings_RoundTrip()
    {
        var settings = Settings();

        var copy = Serializer.DeserializeSettings(Serializer.SerializeSettings(settings));

        TestAssert.Multiple(() =>
        {
            Assert.That(copy.Seed, Is.EqualTo(settings.Seed));
            Assert.That(copy.Bounds, Is.EqualTo(settings.Bounds));
            Assert.That(copy.RoomCount, Is.EqualTo(settings.RoomCount));
            Assert.That(copy.RoomWidth, Is.EqualTo(settings.RoomWidth));
            Assert.That(copy.RoomHeight, Is.EqualTo(settings.RoomHeight));
            Assert.That(copy.MinimumRoomSpacing, Is.EqualTo(settings.MinimumRoomSpacing));
        });
    }

    [Test]
    public void Settings_RoundTripKeepsLargeSeedsExactly()
    {
        var settings = Settings(ulong.MaxValue);

        var copy = Serializer.DeserializeSettings(Serializer.SerializeSettings(settings));

        Assert.That(copy.Seed, Is.EqualTo(ulong.MaxValue));
    }

    [Test]
    public void Dungeon_RoundTrip()
    {
        var dungeon = SmallDungeon();

        var copy = Serializer.DeserializeDungeon(Serializer.SerializeDungeon(dungeon));

        TestAssert.Multiple(() =>
        {
            Assert.That(copy.Bounds, Is.EqualTo(dungeon.Bounds));
            Assert.That(copy.Rooms.Count, Is.EqualTo(dungeon.Rooms.Count));
            Assert.That(copy.Connections.Count, Is.EqualTo(dungeon.Connections.Count));
        });

        for (var index = 0; index < dungeon.Rooms.Count; index++)
        {
            Assert.That(copy.Rooms[index], Is.EqualTo(dungeon.Rooms[index]), $"Room {index} changed.");
        }

        for (var index = 0; index < dungeon.Connections.Count; index++)
        {
            Assert.That(copy.Connections[index], Is.EqualTo(dungeon.Connections[index]), $"Connection {index} changed.");
        }
    }

    [Test]
    public void Document_RoundTripFromAGeneratedDungeon()
    {
        var settings = Settings();
        var result = DungeonGenerator.CreateBsp(settings).Generate();
        Assert.That(result.Succeeded, Is.True);

        var document = new DungeonDocument(result.Version, result.Settings, result.Dungeon!);
        var copy = Serializer.Deserialize(Serializer.Serialize(document));

        TestAssert.Multiple(() =>
        {
            Assert.That(copy.GeneratorVersion, Is.EqualTo(document.GeneratorVersion));
            Assert.That(copy.Settings.Seed, Is.EqualTo(document.Settings.Seed));
            Assert.That(copy.Dungeon.Rooms.Count, Is.EqualTo(document.Dungeon.Rooms.Count));
            Assert.That(copy.Dungeon.Connections.Count, Is.EqualTo(document.Dungeon.Connections.Count));
            Assert.That(copy.Dungeon.Bounds, Is.EqualTo(document.Dungeon.Bounds));
        });

        for (var index = 0; index < document.Dungeon.Rooms.Count; index++)
        {
            Assert.That(copy.Dungeon.Rooms[index], Is.EqualTo(document.Dungeon.Rooms[index]));
        }
    }

    [Test]
    public void Serialize_IsDeterministic()
    {
        var dungeon = SmallDungeon();

        Assert.That(Serializer.SerializeDungeon(dungeon), Is.EqualTo(Serializer.SerializeDungeon(dungeon)));
    }

    [Test]
    public void Serialize_WritesTheDocumentedShape()
    {
        var json = Serializer.SerializeDungeon(SmallDungeon());

        Assert.That(
            json,
            Is.EqualTo(
                """
                {
                  "format": "dungeonforge.dungeon",
                  "formatVersion": "1.0",
                  "bounds": {
                    "x": 0,
                    "y": 0,
                    "width": 20,
                    "height": 12
                  },
                  "rooms": [
                    {
                      "id": 0,
                      "x": 2,
                      "y": 2,
                      "width": 4,
                      "height": 3,
                      "role": "start"
                    },
                    {
                      "id": 1,
                      "x": 12,
                      "y": 6,
                      "width": 5,
                      "height": 4,
                      "role": "exit"
                    }
                  ],
                  "connections": [
                    {
                      "id": 0,
                      "from": 0,
                      "to": 1
                    }
                  ]
                }
                """));
    }

    [Test]
    public void Deserialize_RejectsAMismatchedFormat()
    {
        var settingsText = Serializer.SerializeSettings(Settings());

        var exception = TestAssert.Throws<DungeonSerializationException>(
            () => Serializer.DeserializeDungeon(settingsText));

        Assert.That(exception!.Message, Does.Contain("dungeonforge.dungeon"));
    }

    [Test]
    public void Deserialize_RejectsAnUnsupportedVersion()
    {
        var json = Serializer.SerializeSettings(Settings()).Replace("\"1.0\"", "\"2.0\"");

        var exception = TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeSettings(json));

        Assert.That(exception!.Message, Does.Contain("Unsupported"));
    }

    [Test]
    public void Deserialize_RejectsMalformedJson()
    {
        var exception = TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeSettings("{ not json"));

        Assert.That(exception!.Message, Does.Contain("not valid JSON"));
    }

    [Test]
    public void Deserialize_RejectsANonObjectRoot()
    {
        TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeSettings("[]"));
    }

    [Test]
    public void Deserialize_RejectsMissingProperties()
    {
        var json = Serializer.SerializeSettings(Settings()).Replace("\"seed\": \"424242\",", string.Empty);

        var exception = TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeSettings(json));

        Assert.That(exception!.Message, Does.Contain("seed"));
    }

    [Test]
    public void Deserialize_RejectsPropertiesOfTheWrongType()
    {
        var json = Serializer.SerializeSettings(Settings()).Replace("\"seed\": \"424242\"", "\"seed\": 424242");

        TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeSettings(json));
    }

    [Test]
    public void Deserialize_RejectsAnInvalidRole()
    {
        var json = Serializer.SerializeDungeon(SmallDungeon()).Replace("\"role\": \"start\"", "\"role\": \"  \"");

        TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeDungeon(json));
    }

    [Test]
    public void Deserialize_KeepsCustomRoles()
    {
        var json = Serializer.SerializeDungeon(SmallDungeon()).Replace("\"role\": \"start\"", "\"role\": \"throne\"");

        var dungeon = Serializer.DeserializeDungeon(json);

        Assert.That(dungeon.Rooms[0].Role.Key, Is.EqualTo("throne"), "Roles are open-ended, so custom keys must survive.");
    }

    [Test]
    public void Deserialize_RejectsDuplicateRoomIdentifiers()
    {
        var json = Serializer.SerializeDungeon(SmallDungeon()).Replace("\"id\": 1,", "\"id\": 0,");

        TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeDungeon(json));
    }

    [Test]
    public void Deserialize_RejectsOutOfOrderConnections()
    {
        var json = Serializer.SerializeDungeon(SmallDungeon());
        var connections = json.IndexOf("\"connections\"", StringComparison.Ordinal);
        var tampered = json.Substring(0, connections) +
            json.Substring(connections).Replace("\"id\": 0", "\"id\": 7");

        var exception = TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeDungeon(tampered));

        Assert.That(exception!.Message, Does.Contain("identifier order"));
    }

    [Test]
    public void Deserialize_IgnoresUnknownProperties()
    {
        var json = Serializer.SerializeSettings(Settings())
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.0\",\n  \"futureField\": 42,");

        var copy = Serializer.DeserializeSettings(json);

        Assert.That(copy.Seed, Is.EqualTo(424242UL));
    }

    [Test]
    public void Deserialize_RejectsInvalidSettingsValues()
    {
        var json = Serializer.SerializeSettings(Settings()).Replace("\"min\": 4", "\"min\": 0");

        TestAssert.Throws<DungeonSerializationException>(() => Serializer.DeserializeSettings(json));
    }

    [Test]
    public void Serializer_RejectsNullArguments()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => Serializer.Serialize(null!));
            TestAssert.Throws<ArgumentNullException>(() => Serializer.Deserialize(null!));
            TestAssert.Throws<ArgumentNullException>(() => Serializer.SerializeSettings(null!));
            TestAssert.Throws<ArgumentNullException>(() => Serializer.DeserializeSettings(null!));
            TestAssert.Throws<ArgumentNullException>(() => Serializer.SerializeDungeon(null!));
            TestAssert.Throws<ArgumentNullException>(() => Serializer.DeserializeDungeon(null!));
            TestAssert.Throws<ArgumentNullException>(() => new DungeonDocument(GeneratorVersion.Current, null!, SmallDungeon()));
            TestAssert.Throws<ArgumentNullException>(() => new DungeonDocument(GeneratorVersion.Current, Settings(), null!));
            Assert.That(Serializer.FormatVersion, Is.EqualTo(DungeonFormat.FormatVersion));
        });
    }
}
