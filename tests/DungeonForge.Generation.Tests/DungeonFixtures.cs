using System;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Tests;

/// <summary>
/// Builds dungeons directly, so validators and constraints can be tested against exact shapes instead of whatever an
/// algorithm happens to produce.
/// </summary>
internal static class DungeonFixtures
{
    internal static Room Room(int id, int x, int y, int width = 4, int height = 4, RoomRole? role = null) =>
        new(new RoomId(id), new GridRect(x, y, width, height), role ?? RoomRole.Normal);

    internal static LogicalDungeon Build(GridRect bounds, Room[] rooms, params (int From, int To)[] links)
    {
        var builder = new LogicalDungeonBuilder(bounds);
        foreach (var room in rooms)
        {
            builder.AddRoom(room);
        }

        foreach (var link in links)
        {
            builder.Connect(new RoomId(link.From), new RoomId(link.To));
        }

        return builder.Build();
    }

    /// <summary>
    /// Builds a chain of <paramref name="count"/> rooms, evenly spaced along the top of the bounds.
    /// </summary>
    internal static LogicalDungeon Line(GridRect bounds, int count, int spacing = 2, RoomRole? firstRole = null)
    {
        var rooms = new Room[count];
        var links = new (int, int)[Math.Max(0, count - 1)];
        for (var index = 0; index < count; index++)
        {
            rooms[index] = Room(
                index,
                bounds.X + (index * (4 + spacing)),
                bounds.Y,
                role: index == 0 ? firstRole : null);
            if (index > 0)
            {
                links[index - 1] = (index - 1, index);
            }
        }

        return Build(bounds, rooms, links);
    }

    internal static GenerationSettings Settings(ulong seed = 1UL) =>
        new(
            seed,
            new GridRect(0, 0, 60, 40),
            new IntRange(4, 8),
            new IntRange(4, 6),
            new IntRange(4, 6));
}
