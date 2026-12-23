using System;
using System.Collections.Generic;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Presentation;
using UnityEngine;

namespace DungeonForge.Unity.Runtime
{
    /// <summary>
    /// Prefab to place for a room role.
    /// </summary>
    /// <remarks>
    /// A string key rather than a <see cref="RoomRole"/> enum because roles are open-ended in the core: a project can
    /// introduce its own role in a custom stage and bind a prefab to it without changing this assembly.
    /// </remarks>
    [Serializable]
    public struct DungeonRolePrefab
    {
        // Unity's serializer assigns these fields; the compiler cannot see that.
#pragma warning disable CS0649
        [Tooltip("Role key, such as 'start', 'exit', 'boss', or a custom role.")]
        [SerializeField]
        private string role;

        [Tooltip("Prefab to instantiate in rooms with this role.")]
        [SerializeField]
        private GameObject? prefab;
#pragma warning restore CS0649

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonRolePrefab"/> struct.
        /// </summary>
        /// <param name="role">Role key, such as <c>treasure</c>.</param>
        /// <param name="prefab">Prefab to instantiate in rooms with that role.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="role"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// The inspector writes the fields directly; this constructor is for code that builds a binding table at runtime,
        /// which was impossible before 1.1.0 (AUD-006).
        /// </remarks>
        public DungeonRolePrefab(string role, GameObject prefab)
        {
            this.role = role ?? throw new ArgumentNullException(nameof(role));
            this.prefab = prefab;
        }

        /// <summary>
        /// Gets the role key.
        /// </summary>
        public string Role => role;

        /// <summary>
        /// Gets the prefab.
        /// </summary>
        public GameObject? Prefab => prefab;
    }

    /// <summary>
    /// Instantiates a prefab in every room whose role is bound to one.
    /// </summary>
    /// <remarks>
    /// Spawn positions are room centres, on the same plane as the tile grid: cell <c>(x, y)</c> becomes world position
    /// <c>(x + 0.5, 0, y + 0.5)</c>, which is the centre of that cell for a one-unit grid. Rotation and scale are the
    /// prefab's own; this component only decides where things go.
    /// </remarks>
    [AddComponentMenu("DungeonForge/Dungeon Room Spawner")]
    public sealed class DungeonRoomSpawner : MonoBehaviour
    {
        [Tooltip("Prefabs by role. Rooms with an unbound role are skipped.")]
        [SerializeField]
        private DungeonRolePrefab[] prefabs = Array.Empty<DungeonRolePrefab>();

        [Tooltip("Parent for spawned objects. Defaults to this transform.")]
        [SerializeField]
        private Transform? parent = null!;

        private readonly List<GameObject> _spawned = new();

        /// <summary>
        /// Gets or sets the prefab bindings.
        /// </summary>
        public DungeonRolePrefab[] Prefabs
        {
            get => prefabs;
            set => prefabs = value ?? Array.Empty<DungeonRolePrefab>();
        }

        /// <summary>
        /// Gets the objects spawned by the most recent call to <see cref="Spawn"/>.
        /// </summary>
        public IReadOnlyList<GameObject> Spawned => _spawned;

        /// <summary>
        /// Spawns a prefab in every room that has one bound, replacing whatever this component spawned before.
        /// </summary>
        /// <param name="plan">Plan to spawn from.</param>
        /// <returns>Number of objects instantiated.</returns>
        /// <remarks>
        /// Spawning twice replaces the first set instead of adding to it, so regenerating a dungeon cannot accumulate
        /// prefab instances (AUD-005). Only objects this component created are destroyed; anything else in the scene is
        /// left alone.
        /// </remarks>
        public int Spawn(DungeonRenderPlan plan)
        {
            if (plan == null)
            {
                Debug.LogError("DungeonRoomSpawner received no plan.", this);
                return 0;
            }

            Clear();

            var spawned = 0;
            foreach (var room in plan.Rooms)
            {
                var prefab = PrefabFor(room.Role);
                if (prefab == null)
                {
                    continue;
                }

                var centre = room.Center;
                var position = new Vector3(centre.X + 0.5f, 0f, centre.Y + 0.5f);
                var instance = Instantiate(prefab, position, Quaternion.identity, parent != null ? parent : transform);
                instance.name = FormattableString.Invariant($"{prefab.name} ({room.Id})");
                _spawned.Add(instance);
                spawned++;
            }

            return spawned;
        }

        /// <summary>
        /// Destroys every object this component spawned.
        /// </summary>
        /// <returns>Number of objects destroyed.</returns>
        public int Clear()
        {
            var destroyed = 0;
            foreach (var instance in _spawned)
            {
                if (instance != null)
                {
                    Destroy(instance);
                    destroyed++;
                }
            }

            _spawned.Clear();
            return destroyed;
        }

        /// <summary>
        /// Finds the prefab bound to a role.
        /// </summary>
        /// <param name="role">Room role.</param>
        /// <returns>The prefab, or <see langword="null"/> when nothing is bound.</returns>
        public GameObject? PrefabFor(RoomRole role)
        {
            foreach (var entry in prefabs)
            {
                if (entry.Prefab != null && string.Equals(entry.Role, role.Key, StringComparison.Ordinal))
                {
                    return entry.Prefab;
                }
            }

            return null;
        }
    }
}
