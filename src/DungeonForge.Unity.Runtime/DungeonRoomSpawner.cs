using System;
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

        /// <summary>
        /// Gets or sets the prefab bindings.
        /// </summary>
        public DungeonRolePrefab[] Prefabs
        {
            get => prefabs;
            set => prefabs = value ?? Array.Empty<DungeonRolePrefab>();
        }

        /// <summary>
        /// Spawns a prefab in every room that has one bound.
        /// </summary>
        /// <param name="plan">Plan to spawn from.</param>
        /// <returns>Number of objects instantiated.</returns>
        public int Spawn(DungeonRenderPlan plan)
        {
            if (plan == null)
            {
                Debug.LogError("DungeonRoomSpawner received no plan.", this);
                return 0;
            }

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
                spawned++;
            }

            return spawned;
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
