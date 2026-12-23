using System;

// Test-assembly stand-in for the parts of UnityEditor the DungeonForge editor tooling touches.
namespace UnityEditor
{
    /// <summary>A dockable editor window.</summary>
    public class EditorWindow : UnityEngine.ScriptableObject
    {
        /// <summary>Gets the window title as last set.</summary>
        public string title { get; private set; } = string.Empty;

        /// <summary>Opens or focuses a window of the given type.</summary>
        /// <typeparam name="T">Window type.</typeparam>
        /// <param name="title">Window title.</param>
        /// <returns>The window.</returns>
        public static T GetWindow<T>(string title)
            where T : EditorWindow, new()
        {
            var window = new T { title = title };
            Opened = window;
            return window;
        }

        /// <summary>Gets the window most recently opened, for assertions.</summary>
        public static EditorWindow? Opened { get; private set; }
    }

    /// <summary>Marks a method as a menu item.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute
    {
        /// <summary>Initializes a new instance of the <see cref="MenuItem"/> class.</summary>
        /// <param name="itemName">Menu path.</param>
        public MenuItem(string itemName) => ItemName = itemName;

        /// <summary>Gets the menu path.</summary>
        public string ItemName { get; }
    }

    /// <summary>Kind of help box.</summary>
    public enum MessageType
    {
        /// <summary>Informational.</summary>
        Info,

        /// <summary>Warning.</summary>
        Warning,

        /// <summary>Error.</summary>
        Error,
    }

    /// <summary>Layout option for a control.</summary>
    public sealed class GUILayoutOption
    {
    }

    /// <summary>Immediate-mode layout.</summary>
    public static class GUILayout
    {
        /// <summary>Gets the buttons drawn, for assertions.</summary>
        public static System.Collections.Generic.List<string> Buttons { get; } = new();

        /// <summary>Draws a button.</summary>
        /// <param name="text">Label.</param>
        /// <param name="options">Layout options.</param>
        /// <returns>Always <see langword="false"/>; tests drive the window directly.</returns>
        public static bool Button(string text, params GUILayoutOption[] options)
        {
            Buttons.Add(text);
            return false;
        }

        /// <summary>Expands a control to fill available height.</summary>
        /// <param name="expand">Whether to expand.</param>
        /// <returns>A layout option.</returns>
        public static GUILayoutOption ExpandHeight(bool expand) => new();
    }

    /// <summary>Editor-aware layout.</summary>
    public static class EditorGUILayout
    {
        /// <summary>Draws a help box.</summary>
        /// <param name="message">Message.</param>
        /// <param name="type">Message type.</param>
        public static void HelpBox(string message, MessageType type)
        {
        }

        /// <summary>Draws a 64-bit integer field.</summary>
        /// <param name="label">Label.</param>
        /// <param name="value">Current value.</param>
        /// <returns>The edited value.</returns>
        public static long LongField(string label, long value) => value;

        /// <summary>Draws an enum popup.</summary>
        /// <param name="label">Label.</param>
        /// <param name="value">Current value.</param>
        /// <returns>The edited value.</returns>
        public static Enum EnumPopup(string label, Enum value) => value;

        /// <summary>Draws a read-only label.</summary>
        /// <param name="label">Label.</param>
        public static void LabelField(string label)
        {
        }

        /// <summary>Draws an object reference field.</summary>
        /// <param name="label">Label.</param>
        /// <param name="value">Current value.</param>
        /// <param name="objectType">Type the field accepts.</param>
        /// <param name="allowSceneObjects">Whether scene objects may be assigned.</param>
        /// <returns>The edited value.</returns>
        public static UnityEngine.Object? ObjectField(
            string label,
            UnityEngine.Object? value,
            System.Type objectType,
            bool allowSceneObjects) => value;

        /// <summary>Draws a multi-line text area.</summary>
        /// <param name="text">Current text.</param>
        /// <param name="options">Layout options.</param>
        /// <returns>The edited text.</returns>
        public static string TextArea(string text, params GUILayoutOption[] options) => text;
    }

    /// <summary>Asset database access.</summary>
    public static class AssetDatabase
    {
        /// <summary>Gets the number of refreshes requested.</summary>
        public static int Refreshes { get; private set; }

        /// <summary>Requests an asset refresh.</summary>
        public static void Refresh() => Refreshes++;
    }
}
