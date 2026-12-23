using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Validation
{
    /// <summary>
    /// A role a dungeon must contain, and the smallest dungeon in which that requirement applies.
    /// </summary>
    /// <remarks>
    /// A one-room dungeon cannot hold both a start and an exit, and that is a property of the configuration rather than a
    /// defect in the layout. Saying so here keeps the rule explicit instead of special-casing <see cref="RoomRole.Exit"/>
    /// inside the validator (AUD-007).
    /// </remarks>
    public readonly record struct RequiredRole
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RequiredRole"/> struct.
        /// </summary>
        /// <param name="role">Role that must be present.</param>
        /// <param name="minimumRoomCount">Number of rooms the dungeon needs before the role is required; at least one.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="minimumRoomCount"/> is less than one.
        /// </exception>
        public RequiredRole(RoomRole role, int minimumRoomCount = 1)
        {
            if (minimumRoomCount < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minimumRoomCount),
                    minimumRoomCount,
                    "A role cannot be required of a dungeon with fewer than one room.");
            }

            Role = role;
            MinimumRoomCount = minimumRoomCount;
        }

        /// <summary>
        /// Gets the role that must be present.
        /// </summary>
        public RoomRole Role { get; }

        /// <summary>
        /// Gets the number of rooms the dungeon needs before this role is required.
        /// </summary>
        public int MinimumRoomCount { get; }
    }

    /// <summary>
    /// Requires at least one room of every listed role, in dungeons large enough to hold them.
    /// </summary>
    /// <remarks>
    /// A dungeon without a start and an exit cannot be played, and that is a property of the result, not of the
    /// algorithm: any placer can produce a layout too small to hold them. A role whose
    /// <see cref="RequiredRole.MinimumRoomCount"/> exceeds the number of rooms is not reported, because the room-count
    /// rule already covers that case and blaming the roles would point at the wrong thing.
    /// </remarks>
    public sealed class RequiredRolesValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for a missing required role.
        /// </summary>
        public const string DiagnosticId = "validation.missing-role";

        private readonly IReadOnlyList<RequiredRole> _requirements;

        /// <summary>
        /// Initializes a new instance of the <see cref="RequiredRolesValidator"/> class.
        /// </summary>
        /// <param name="requiredRoles">Roles that must be present in any dungeon.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="requiredRoles"/> is <see langword="null"/>.</exception>
        public RequiredRolesValidator(params RoomRole[] requiredRoles)
        {
            if (requiredRoles is null)
            {
                throw new ArgumentNullException(nameof(requiredRoles));
            }

            var requirements = new RequiredRole[requiredRoles.Length];
            for (var index = 0; index < requiredRoles.Length; index++)
            {
                requirements[index] = new RequiredRole(requiredRoles[index]);
            }

            _requirements = requirements;
        }

        private RequiredRolesValidator(IReadOnlyList<RequiredRole> requirements) =>
            _requirements = requirements ?? throw new ArgumentNullException(nameof(requirements));

        /// <summary>
        /// Creates a validator whose roles apply only to dungeons large enough to hold them.
        /// </summary>
        /// <param name="requirements">Roles that must be present, with the dungeon size each applies to.</param>
        /// <returns>The validator.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="requirements"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// A factory rather than a constructor overload: <c>new RequiredRolesValidator()</c> would be ambiguous between
        /// the <see cref="RoomRole"/> overload and a requirement list.
        /// </remarks>
        public static RequiredRolesValidator WithRoomThresholds(params RequiredRole[] requirements) =>
            new(requirements ?? throw new ArgumentNullException(nameof(requirements)));

        /// <inheritdoc />
        public string Id => "validation.required-roles";

        /// <summary>
        /// Gets the roles this validator requires.
        /// </summary>
        public IReadOnlyList<RoomRole> RequiredRoles
        {
            get
            {
                var roles = new RoomRole[_requirements.Count];
                for (var index = 0; index < _requirements.Count; index++)
                {
                    roles[index] = _requirements[index].Role;
                }

                return roles;
            }
        }

        /// <inheritdoc />
        public void Validate(LogicalDungeon dungeon, GenerationSettings settings, DiagnosticBag diagnostics)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (diagnostics is null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            foreach (var requirement in _requirements)
            {
                if (dungeon.Rooms.Count < requirement.MinimumRoomCount)
                {
                    continue;
                }

                var required = requirement.Role;
                var found = false;
                foreach (var room in dungeon.Rooms)
                {
                    if (room.Role == required)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    diagnostics.Add(
                        DiagnosticId,
                        DiagnosticSeverity.Error,
                        FormattableString.Invariant($"role:{required.Key}"),
                        FormattableString.Invariant($"The dungeon contains no room with role '{required.Key}'."));
                }
            }
        }
    }

    /// <summary>
    /// Requires at most one room per unique role.
    /// </summary>
    /// <remarks>
    /// Two start rooms, or two bosses, is a generation bug rather than a design choice: the roles are identities, not
    /// categories.
    /// </remarks>
    public sealed class RoleUniquenessValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for a role assigned to more than one room.
        /// </summary>
        public const string DiagnosticId = "validation.duplicate-role";

        private readonly IReadOnlyList<RoomRole> _uniqueRoles;

        /// <summary>
        /// Initializes a new instance of the <see cref="RoleUniquenessValidator"/> class.
        /// </summary>
        /// <param name="uniqueRoles">Roles that may appear at most once.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="uniqueRoles"/> is <see langword="null"/>.</exception>
        public RoleUniquenessValidator(params RoomRole[] uniqueRoles)
        {
            _uniqueRoles = uniqueRoles ?? throw new ArgumentNullException(nameof(uniqueRoles));
        }

        /// <inheritdoc />
        public string Id => "validation.role-uniqueness";

        /// <summary>
        /// Gets the roles this validator treats as unique.
        /// </summary>
        public IReadOnlyList<RoomRole> UniqueRoles => _uniqueRoles;

        /// <inheritdoc />
        public void Validate(LogicalDungeon dungeon, GenerationSettings settings, DiagnosticBag diagnostics)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (diagnostics is null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            foreach (var unique in _uniqueRoles)
            {
                var count = 0;
                foreach (var room in dungeon.Rooms)
                {
                    if (room.Role == unique)
                    {
                        count++;
                    }
                }

                if (count > 1)
                {
                    diagnostics.Add(
                        DiagnosticId,
                        DiagnosticSeverity.Error,
                        FormattableString.Invariant($"role:{unique.Key}"),
                        FormattableString.Invariant($"Role '{unique.Key}' is assigned to {count} rooms but must be unique."));
                }
            }
        }
    }

    /// <summary>
    /// Runs a set of validators in order.
    /// </summary>
    public sealed class DungeonValidator : IDungeonValidator
    {
        private readonly IReadOnlyList<IDungeonValidator> _validators;

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonValidator"/> class.
        /// </summary>
        /// <param name="validators">Validators to run, in order.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="validators"/> is <see langword="null"/>.</exception>
        public DungeonValidator(params IDungeonValidator[] validators)
        {
            _validators = validators ?? throw new ArgumentNullException(nameof(validators));
        }

        /// <summary>
        /// Gets the validators this one runs.
        /// </summary>
        public IReadOnlyList<IDungeonValidator> Validators => _validators;

        /// <inheritdoc />
        public string Id => "validation.composite";

        /// <summary>
        /// Creates the validator set every generator uses by default.
        /// </summary>
        /// <returns>Bounds, spacing, connectivity, room count, required roles, and role uniqueness.</returns>
        public static IReadOnlyList<IDungeonValidator> Default() =>
            new IDungeonValidator[]
            {
                new RoomBoundsValidator(),
                new RoomSpacingValidator(),
                new ConnectivityValidator(),
                new RoomCountValidator(),
                RequiredRolesValidator.WithRoomThresholds(
                    new RequiredRole(RoomRole.Start),
                    new RequiredRole(RoomRole.Exit, minimumRoomCount: 2)),
                new RoleUniquenessValidator(RoomRole.Start, RoomRole.Exit, RoomRole.Boss),
            };

        /// <inheritdoc />
        public void Validate(LogicalDungeon dungeon, GenerationSettings settings, DiagnosticBag diagnostics)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (diagnostics is null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            foreach (var validator in _validators)
            {
                validator.Validate(dungeon, settings, diagnostics);
            }
        }
    }
}
