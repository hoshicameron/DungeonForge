using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Validation
{
    /// <summary>
    /// Requires at least one room of every listed role.
    /// </summary>
    /// <remarks>
    /// A dungeon without a start and an exit cannot be played, and that is a property of the result, not of the
    /// algorithm: any placer can produce a layout too small to hold them.
    /// </remarks>
    public sealed class RequiredRolesValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for a missing required role.
        /// </summary>
        public const string DiagnosticId = "validation.missing-role";

        private readonly IReadOnlyList<RoomRole> _requiredRoles;

        /// <summary>
        /// Initializes a new instance of the <see cref="RequiredRolesValidator"/> class.
        /// </summary>
        /// <param name="requiredRoles">Roles that must be present.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="requiredRoles"/> is <see langword="null"/>.</exception>
        public RequiredRolesValidator(params RoomRole[] requiredRoles)
        {
            _requiredRoles = requiredRoles ?? throw new ArgumentNullException(nameof(requiredRoles));
        }

        /// <inheritdoc />
        public string Id => "validation.required-roles";

        /// <summary>
        /// Gets the roles this validator requires.
        /// </summary>
        public IReadOnlyList<RoomRole> RequiredRoles => _requiredRoles;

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

            foreach (var required in _requiredRoles)
            {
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
                new RequiredRolesValidator(RoomRole.Start, RoomRole.Exit),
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
