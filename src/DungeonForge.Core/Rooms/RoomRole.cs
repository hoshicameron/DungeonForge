using System;

namespace DungeonForge.Core.Rooms
{
    /// <summary>
    /// A semantic room role such as <see cref="Start"/> or <see cref="Boss"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Role identity is a string key rather than an enumeration so that callers can introduce custom roles
    /// without modifying this library (<c>DUNGEONFORGE_SPEC.md</c> §7.2). The well-known roles required by
    /// 1.0 are exposed as static properties.
    /// </para>
    /// <para>
    /// Keys are compared with ordinal, case-sensitive semantics. <c>Boss</c> and <c>boss</c> are different
    /// roles; pick one spelling per project and stay with it.
    /// </para>
    /// </remarks>
    public readonly struct RoomRole : IEquatable<RoomRole>
    {
        private readonly string? _key;

        private RoomRole(string key) => _key = key;

        /// <summary>
        /// Gets the key that identifies the role.
        /// </summary>
        /// <remarks>
        /// The value is never empty for a constructed instance. <c>default(RoomRole)</c> has no key; treat it
        /// as an unassigned role and check <see cref="IsEmpty"/> before comparing it.
        /// </remarks>
        public string Key => _key ?? string.Empty;

        /// <summary>
        /// Gets a value indicating whether the role carries no key, which only happens for
        /// <c>default(RoomRole)</c>.
        /// </summary>
        public bool IsEmpty => _key is null;

        /// <summary>
        /// Gets the generic room role.
        /// </summary>
        public static RoomRole Normal { get; } = new("normal");

        /// <summary>
        /// Gets the player entry point role.
        /// </summary>
        public static RoomRole Start { get; } = new("start");

        /// <summary>
        /// Gets the dungeon egress role.
        /// </summary>
        public static RoomRole Exit { get; } = new("exit");

        /// <summary>
        /// Gets the reward room role.
        /// </summary>
        public static RoomRole Treasure { get; } = new("treasure");

        /// <summary>
        /// Gets the climactic encounter role.
        /// </summary>
        public static RoomRole Boss { get; } = new("boss");

        /// <summary>
        /// Gets the commerce room role.
        /// </summary>
        public static RoomRole Shop { get; } = new("shop");

        /// <summary>
        /// Gets the optional high-difficulty room role.
        /// </summary>
        public static RoomRole Challenge { get; } = new("challenge");

        /// <summary>
        /// Creates a role from a custom key.
        /// </summary>
        /// <param name="key">Role key; must be non-empty and free of surrounding whitespace.</param>
        /// <returns>The role identified by <paramref name="key"/>.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="key"/> is <see langword="null"/>, empty, whitespace, or padded with
        /// whitespace.
        /// </exception>
        public static RoomRole Create(string key)
        {
            if (key is null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Role key must not be empty or whitespace.", nameof(key));
            }

            if (!string.Equals(key, key.Trim(), StringComparison.Ordinal))
            {
                throw new ArgumentException("Role key must not have leading or trailing whitespace.", nameof(key));
            }

            return new RoomRole(key);
        }

        /// <summary>
        /// Attempts to create a role from a custom key.
        /// </summary>
        /// <param name="key">Role key.</param>
        /// <param name="role">Receives the role when the key is valid.</param>
        /// <returns><see langword="true"/> when the key is valid; otherwise <see langword="false"/>.</returns>
        public static bool TryCreate(string? key, out RoomRole role)
        {
            if (key is null || string.IsNullOrWhiteSpace(key) || !string.Equals(key, key.Trim(), StringComparison.Ordinal))
            {
                role = default;
                return false;
            }

            role = new RoomRole(key);
            return true;
        }

        /// <inheritdoc />
        public bool Equals(RoomRole other) => string.Equals(Key, other.Key, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is RoomRole other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Key);

        /// <summary>
        /// Determines whether two roles are identical.
        /// </summary>
        /// <param name="left">Left operand.</param>
        /// <param name="right">Right operand.</param>
        /// <returns><see langword="true"/> when both roles share the same key.</returns>
        public static bool operator ==(RoomRole left, RoomRole right) => left.Equals(right);

        /// <summary>
        /// Determines whether two roles differ.
        /// </summary>
        /// <param name="left">Left operand.</param>
        /// <param name="right">Right operand.</param>
        /// <returns><see langword="true"/> when the roles have different keys.</returns>
        public static bool operator !=(RoomRole left, RoomRole right) => !left.Equals(right);

        /// <summary>
        /// Returns the role key.
        /// </summary>
        /// <returns>The role key, or an empty string for <c>default(RoomRole)</c>.</returns>
        public override string ToString() => Key;
    }
}
