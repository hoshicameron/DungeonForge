using System;
using System.Reflection;
using DungeonForge.Unity.Runtime;
using NUnit.Framework;

namespace DungeonForge.Unity.Compatibility.Tests;

/// <summary>
/// Helpers for driving the Unity adapter in tests.
/// </summary>
/// <remarks>
/// Inspector fields are private on purpose: in a Unity project they are written by the serializer, not by game code.
/// The tests set them the same way the serializer would — through reflection — so the adapter does not need test-only
/// setters in its public API.
/// </remarks>
internal static class UnityAdapterTestAccess
{
    /// <summary>
    /// Sets a private field.
    /// </summary>
    /// <param name="target">Object to change.</param>
    /// <param name="field">Field name.</param>
    /// <param name="value">New value.</param>
    public static void SetField(object target, string field, object? value)
    {
        var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(info, Is.Not.Null, $"Field '{field}' was not found on {target.GetType().Name}.");
        info!.SetValue(target, value);
    }

    /// <summary>
    /// Creates a settings asset configured for tests.
    /// </summary>
    /// <param name="seed">Seed, as the inspector stores it.</param>
    /// <param name="placer">Layout strategy.</param>
    /// <returns>The asset.</returns>
    public static DungeonGenerationSettings CreateSettings(long seed, DungeonPlacerKind placer = DungeonPlacerKind.Bsp)
    {
        var settings = UnityEngine.ScriptableObject.CreateInstance<DungeonGenerationSettings>();
        SetField(settings, "seed", seed);
        SetField(settings, "placer", placer);
        SetField(settings, "width", 64);
        SetField(settings, "height", 48);
        SetField(settings, "minimumRooms", 6);
        SetField(settings, "maximumRooms", 8);
        SetField(settings, "minimumRoomWidth", 4);
        SetField(settings, "maximumRoomWidth", 7);
        SetField(settings, "minimumRoomHeight", 4);
        SetField(settings, "maximumRoomHeight", 7);
        SetField(settings, "minimumRoomSpacing", 1);
        SetField(settings, "wallThickness", 1);
        SetField(settings, "corridorWidth", 1);
        SetField(settings, "carveCorridors", true);
        SetField(settings, "addDoors", true);
        return settings;
    }

    /// <summary>
    /// Creates a behaviour wired to a settings asset.
    /// </summary>
    /// <param name="settings">Settings asset.</param>
    /// <returns>The behaviour.</returns>
    public static DungeonGeneratorBehaviour CreateBehaviour(DungeonGenerationSettings settings)
    {
        var behaviour = new DungeonGeneratorBehaviour();
        SetField(behaviour, "settings", settings);
        return behaviour;
    }
}
