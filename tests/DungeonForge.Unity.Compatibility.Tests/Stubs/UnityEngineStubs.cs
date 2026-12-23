using System;
using System.Collections.Generic;

// This namespace exists only in the test assembly. It stands in for the parts of UnityEngine the DungeonForge adapter
// touches, so the adapter sources can be compiled and exercised without an Editor. Behaviour here is faithful to the API
// contract as documented by Unity, not a reimplementation of Unity.
namespace UnityEngine
{
    /// <summary>Base of the object model; carries a name like Unity's.</summary>
    public class Object
    {
        /// <summary>Gets or sets the object name.</summary>
        public string name { get; set; } = string.Empty;

        /// <summary>Records every instantiation for assertions.</summary>
        public static List<Object> Instantiated { get; } = new();

        /// <summary>Creates an instance, recording it.</summary>
        /// <typeparam name="T">Object type.</typeparam>
        /// <param name="original">Object to copy.</param>
        /// <param name="position">World position.</param>
        /// <param name="rotation">World rotation.</param>
        /// <param name="parent">Parent transform.</param>
        /// <returns>The instance.</returns>
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation, Transform parent)
            where T : Object
        {
            var instance = (T)Activator.CreateInstance(typeof(T))!;
            instance.name = original.name;
            LastSpawn = new SpawnRecord(instance, position, parent);
            Instantiated.Add(instance);
            return instance;
        }

        /// <summary>Gets the most recent spawn, for assertions.</summary>
        public static SpawnRecord LastSpawn { get; private set; }

        /// <summary>Destroys an object, recording it.</summary>
        /// <param name="target">Object to destroy.</param>
        public static void Destroy(Object target) => Destroyed.Add(target);

        /// <summary>Gets every destroyed object.</summary>
        public static List<Object> Destroyed { get; } = new();

        /// <summary>Describes one instantiation.</summary>
        /// <param name="Instance">Created object.</param>
        /// <param name="Position">World position it was created at.</param>
        /// <param name="Parent">Parent transform.</param>
        public readonly record struct SpawnRecord(Object Instance, Vector3 Position, Transform Parent);
    }

    /// <summary>Base of components.</summary>
    public class Component : Object
    {
        /// <summary>Gets the transform of the object.</summary>
        /// <remarks>
        /// Unity's <c>Transform</c> is itself a component; the stub keeps it standalone so a component can own exactly
        /// one transform without a recursive constructor.
        /// </remarks>
        public Transform transform { get; } = new();
    }

    /// <summary>Base of components with enabled state.</summary>
    public class Behaviour : Component
    {
        /// <summary>Gets or sets whether the behaviour runs.</summary>
        public bool enabled { get; set; } = true;
    }

    /// <summary>Base of scene components.</summary>
    public class MonoBehaviour : Behaviour
    {
    }

    /// <summary>Base of assets.</summary>
    public class ScriptableObject : Object
    {
        /// <summary>Creates an asset instance.</summary>
        /// <typeparam name="T">Asset type.</typeparam>
        /// <returns>The instance.</returns>
        public static T CreateInstance<T>()
            where T : ScriptableObject, new() => new T();
    }

    /// <summary>A scene object.</summary>
    public class GameObject : Object
    {
    }

    /// <summary>A transform.</summary>
    public class Transform : Object
    {
    }

    /// <summary>A 3D vector.</summary>
    public readonly record struct Vector3(float x, float y, float z);

    /// <summary>An integer 3D vector.</summary>
    public readonly record struct Vector3Int(int x, int y, int z);

    /// <summary>A rotation.</summary>
    public readonly record struct Quaternion(float x, float y, float z, float w)
    {
        /// <summary>Gets the identity rotation.</summary>
        public static Quaternion identity => new(0f, 0f, 0f, 1f);
    }

    /// <summary>Captures log output for assertions.</summary>
    public static class Debug
    {
        /// <summary>Gets every logged message, prefixed with its level.</summary>
        public static List<string> Messages { get; } = new();

        /// <summary>Logs a message.</summary>
        /// <param name="message">Message.</param>
        public static void Log(object message) => Messages.Add("log: " + message);

        /// <summary>Logs an error.</summary>
        /// <param name="message">Message.</param>
        public static void LogError(object message) => Messages.Add("error: " + message);

        /// <summary>Logs an error with context.</summary>
        /// <param name="message">Message.</param>
        /// <param name="context">Context object.</param>
        public static void LogError(object message, Object context) => Messages.Add("error: " + message);

        /// <summary>Logs a warning.</summary>
        /// <param name="message">Message.</param>
        public static void LogWarning(object message) => Messages.Add("warning: " + message);

        /// <summary>Logs a warning with context.</summary>
        /// <param name="message">Message.</param>
        /// <param name="context">Context object.</param>
        public static void LogWarning(object message, Object context) => Messages.Add("warning: " + message);

        /// <summary>Clears captured messages.</summary>
        public static void Clear() => Messages.Clear();
    }

    /// <summary>Application-wide values.</summary>
    public static class Application
    {
        /// <summary>Gets the data folder path.</summary>
        public static string dataPath => System.IO.Path.GetTempPath();
    }

    /// <summary>Marks a field for serialization.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SerializeField : Attribute
    {
    }

    /// <summary>Adds an inspector header.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class HeaderAttribute : Attribute
    {
        /// <summary>Initializes a new instance of the <see cref="HeaderAttribute"/> class.</summary>
        /// <param name="header">Header text.</param>
        public HeaderAttribute(string header) => Header = header;

        /// <summary>Gets the header text.</summary>
        public string Header { get; }
    }

    /// <summary>Adds an inspector tooltip.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TooltipAttribute : Attribute
    {
        /// <summary>Initializes a new instance of the <see cref="TooltipAttribute"/> class.</summary>
        /// <param name="tooltip">Tooltip text.</param>
        public TooltipAttribute(string tooltip) => Tooltip = tooltip;

        /// <summary>Gets the tooltip text.</summary>
        public string Tooltip { get; }
    }

    /// <summary>Constrains a numeric field to a range.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RangeAttribute : Attribute
    {
        /// <summary>Initializes a new instance of the <see cref="RangeAttribute"/> class.</summary>
        /// <param name="min">Minimum value.</param>
        /// <param name="max">Maximum value.</param>
        public RangeAttribute(float min, float max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>Gets the minimum value.</summary>
        public float Min { get; }

        /// <summary>Gets the maximum value.</summary>
        public float Max { get; }
    }

    /// <summary>Constrains a numeric field to a minimum.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class MinAttribute : Attribute
    {
        /// <summary>Initializes a new instance of the <see cref="MinAttribute"/> class.</summary>
        /// <param name="min">Minimum value.</param>
        public MinAttribute(float min) => Min = min;

        /// <summary>Gets the minimum value.</summary>
        public float Min { get; }
    }

    /// <summary>Adds an asset to the Create menu.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CreateAssetMenuAttribute : Attribute
    {
        /// <summary>Gets or sets the menu path.</summary>
        public string? menuName { get; set; }

        /// <summary>Gets or sets the default file name.</summary>
        public string? fileName { get; set; }
    }

    /// <summary>Adds a component to the Add Component menu.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AddComponentMenuAttribute : Attribute
    {
        /// <summary>Initializes a new instance of the <see cref="AddComponentMenuAttribute"/> class.</summary>
        /// <param name="menuName">Menu path.</param>
        public AddComponentMenuAttribute(string menuName) => MenuName = menuName;

        /// <summary>Gets the menu path.</summary>
        public string MenuName { get; }
    }
}

namespace UnityEngine.Tilemaps
{
    /// <summary>Base of tile assets.</summary>
    public class TileBase : UnityEngine.ScriptableObject
    {
    }

    /// <summary>A tile grid component that records what was painted.</summary>
    public class Tilemap : UnityEngine.Behaviour
    {
        /// <summary>Gets the tiles painted, by cell.</summary>
        public Dictionary<Vector3Int, TileBase> Tiles { get; } = new();

        /// <summary>Sets a tile; a null tile clears the cell, as Unity does.</summary>
        /// <param name="position">Cell.</param>
        /// <param name="tile">Tile asset.</param>
        public void SetTile(Vector3Int position, TileBase tile)
        {
            if (tile == null)
            {
                Tiles.Remove(position);
            }
            else
            {
                Tiles[position] = tile;
            }
        }

        /// <summary>Reads a tile.</summary>
        /// <param name="position">Cell.</param>
        /// <returns>The tile, or <see langword="null"/>.</returns>
        public TileBase? GetTile(Vector3Int position) => Tiles.TryGetValue(position, out var tile) ? tile : null;

        /// <summary>Removes every tile.</summary>
        public void ClearAllTiles() => Tiles.Clear();
    }
}
