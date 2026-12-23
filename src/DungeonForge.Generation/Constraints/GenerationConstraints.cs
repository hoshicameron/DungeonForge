using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Constraints
{
    /// <summary>
    /// A design rule that can influence generation by rejecting a finished attempt.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Constraints and validation are deliberately different concepts (<c>DUNGEONFORGE_SPEC.md</c> §8):
    /// </para>
    /// <list type="bullet">
    /// <item>A <b>constraint</b> is a requirement the generator must satisfy. When it is violated the attempt is
    /// rejected and generation runs again with a derived seed.</item>
    /// <item>A <b>validator</b> describes what was produced. It never changes the outcome; it reports.</item>
    /// </list>
    /// <para>
    /// A constraint therefore has to be cheap, deterministic, and satisfiable in principle. "At least two loops" is a
    /// constraint; "rooms are not too close" is validation, because a retry cannot fix a broken placer.
    /// </para>
    /// </remarks>
    public interface IGenerationConstraint
    {
        /// <summary>
        /// Gets the stable identifier of the constraint.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Checks a generated dungeon.
        /// </summary>
        /// <param name="dungeon">Dungeon to check.</param>
        /// <param name="violation">Diagnostic describing the violation, when the constraint is not satisfied.</param>
        /// <returns><see langword="true"/> when the dungeon satisfies the constraint.</returns>
        bool IsSatisfied(LogicalDungeon dungeon, out Diagnostic? violation);
    }

    /// <summary>
    /// Requires at least one room of every listed role.
    /// </summary>
    public sealed class RequiredRolesConstraint : IGenerationConstraint
    {
        private readonly IReadOnlyList<RoomRole> _roles;

        /// <summary>
        /// Initializes a new instance of the <see cref="RequiredRolesConstraint"/> class.
        /// </summary>
        /// <param name="roles">Roles that must be present.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="roles"/> is <see langword="null"/>.</exception>
        public RequiredRolesConstraint(params RoomRole[] roles)
        {
            _roles = roles ?? throw new ArgumentNullException(nameof(roles));
        }

        /// <inheritdoc />
        public string Id => "constraint.required-roles";

        /// <inheritdoc />
        public bool IsSatisfied(LogicalDungeon dungeon, out Diagnostic? violation)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            foreach (var role in _roles)
            {
                var found = false;
                foreach (var room in dungeon.Rooms)
                {
                    if (room.Role == role)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    violation = new Diagnostic(
                        "constraint.unsatisfied",
                        DiagnosticSeverity.Warning,
                        FormattableString.Invariant($"role:{role.Key}"),
                        FormattableString.Invariant($"The attempt produced no room with role '{role.Key}'."));
                    return false;
                }
            }

            violation = null;
            return true;
        }
    }

    /// <summary>
    /// Requires a minimum number of loops in the topology.
    /// </summary>
    /// <remarks>
    /// The cycle count of a connected graph is <c>edges - rooms + 1</c>. A tree has none; each extra link adds one. A
    /// designer who wants a dungeon that cannot be disconnected by removing a single corridor asks for at least one.
    /// </remarks>
    public sealed class LoopConstraint : IGenerationConstraint
    {
        private readonly int _minimumLoops;

        /// <summary>
        /// Initializes a new instance of the <see cref="LoopConstraint"/> class.
        /// </summary>
        /// <param name="minimumLoops">Minimum number of independent cycles; must not be negative.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="minimumLoops"/> is negative.</exception>
        public LoopConstraint(int minimumLoops = 1)
        {
            if (minimumLoops < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumLoops), minimumLoops, "The loop count must not be negative.");
            }

            _minimumLoops = minimumLoops;
        }

        /// <inheritdoc />
        public string Id => "constraint.loops";

        /// <summary>
        /// Gets the minimum number of independent cycles required.
        /// </summary>
        public int MinimumLoops => _minimumLoops;

        /// <inheritdoc />
        public bool IsSatisfied(LogicalDungeon dungeon, out Diagnostic? violation)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            var loops = dungeon.Connections.Count - dungeon.Rooms.Count + dungeon.Graph.GetConnectedComponents().Count;
            if (loops >= _minimumLoops)
            {
                violation = null;
                return true;
            }

            violation = new Diagnostic(
                "constraint.unsatisfied",
                DiagnosticSeverity.Warning,
                "dungeon",
                FormattableString.Invariant($"The attempt produced {loops} loop(s) but {_minimumLoops} are required."));
            return false;
        }
    }
}
