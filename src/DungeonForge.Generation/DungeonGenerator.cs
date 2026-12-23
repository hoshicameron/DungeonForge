using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Randomness;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Constraints;
using DungeonForge.Generation.Pipeline;
using DungeonForge.Generation.Stages;
using DungeonForge.Generation.Validation;

namespace DungeonForge.Generation
{
    /// <summary>
    /// The ready-to-use entry point: configuration and algorithms in, a validated dungeon out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a convenience wrapper, not an abstraction layer. It exists so the common case — "give me a dungeon for
    /// these settings" — does not require assembling five stages, and so samples, tests, and the Unity adapter all build
    /// the same pipeline. Callers who need a different composition use <see cref="GenerationPipeline"/> directly.
    /// </para>
    /// <para>
    /// The pipeline is placement → assembly → role assignment → validation → result. Validation always runs, so a
    /// generator cannot return an unvalidated dungeon by accident.
    /// </para>
    /// <para>
    /// Constraints are enforced by retrying: when a constraint rejects an attempt, the pipeline runs again with a seed
    /// derived from the original one, up to <see cref="MaxAttempts"/> times. Retries are deterministic — the same
    /// settings always produce the same sequence of attempts — and a failure to satisfy a constraint after the budget is
    /// spent is reported as an error, never hidden (ADR-0018).
    /// </para>
    /// </remarks>
    public sealed class DungeonGenerator
    {
        /// <summary>
        /// Diagnostic reported when a retry succeeded after at least one rejected attempt.
        /// </summary>
        public const string RetriedDiagnosticId = "constraints.retried";

        /// <summary>
        /// Diagnostic reported when no attempt satisfied the configured constraints.
        /// </summary>
        public const string ExhaustedDiagnosticId = "constraints.exhausted";

        /// <summary>
        /// The default number of attempts when constraints are configured.
        /// </summary>
        public const int DefaultMaxAttempts = 8;

        private readonly GenerationSettings _settings;
        private readonly IRoomPlacer _placer;
        private readonly IRoomConnector _connector;
        private readonly GeneratorVersion _version;
        private readonly RoleAssignmentSettings _roleSettings;
        private readonly IReadOnlyList<IDungeonValidator> _validators;
        private readonly IReadOnlyList<IGenerationConstraint> _constraints;
        private GenerationPipeline? _pipeline;

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonGenerator"/> class.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placer">Room placer.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <param name="roleSettings">Role assignment parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="validators">Validators; <see cref="DungeonValidator.Default"/> is used when <see langword="null"/>.</param>
        /// <param name="constraints">Constraints that may reject an attempt; none when <see langword="null"/>.</param>
        /// <param name="maxAttempts">Attempt budget when constraints are configured.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> or <paramref name="placer"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxAttempts"/> is less than one.</exception>
        public DungeonGenerator(
            GenerationSettings settings,
            IRoomPlacer placer,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null,
            RoleAssignmentSettings? roleSettings = null,
            IReadOnlyList<IDungeonValidator>? validators = null,
            IReadOnlyList<IGenerationConstraint>? constraints = null,
            int maxAttempts = DefaultMaxAttempts)
        {
            if (maxAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAttempts), maxAttempts, "At least one attempt is required.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _placer = placer ?? throw new ArgumentNullException(nameof(placer));
            _connector = connector ?? DefaultConnector();
            _version = version ?? GeneratorVersion.Current;
            _roleSettings = roleSettings ?? new RoleAssignmentSettings();
            _validators = validators ?? DungeonValidator.Default();
            _constraints = constraints ?? Array.Empty<IGenerationConstraint>();
            for (var index = 0; index < _constraints.Count; index++)
            {
                if (_constraints[index] is null)
                {
                    throw new ArgumentNullException(nameof(constraints), $"Constraint at index {index} is null.");
                }
            }
            MaxAttempts = maxAttempts;
        }

        /// <summary>
        /// Gets the configuration of the run.
        /// </summary>
        public GenerationSettings Settings => _settings;

        /// <summary>
        /// Gets the room placer.
        /// </summary>
        public IRoomPlacer Placer => _placer;

        /// <summary>
        /// Gets the topology connector.
        /// </summary>
        public IRoomConnector Connector => _connector;

        /// <summary>
        /// Gets the validators run after generation.
        /// </summary>
        public IReadOnlyList<IDungeonValidator> Validators => _validators;

        /// <summary>
        /// Gets the constraints that may reject an attempt.
        /// </summary>
        public IReadOnlyList<IGenerationConstraint> Constraints => _constraints;

        /// <summary>
        /// Gets the attempt budget used when constraints are configured.
        /// </summary>
        public int MaxAttempts { get; }

        /// <summary>
        /// Gets the pipeline for the configured settings.
        /// </summary>
        /// <remarks>
        /// A generator whose constraints reject an attempt builds a fresh pipeline for the retry's derived seed; this
        /// property always describes the first attempt.
        /// </remarks>
        public GenerationPipeline Pipeline => _pipeline ??= BuildPipeline(_settings);

        /// <summary>
        /// Creates a generator that places rooms by rejection sampling.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Placer parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the random placement pipeline.</returns>
        public static DungeonGenerator CreateRandom(
            GenerationSettings settings,
            RandomPlacementSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            new(settings, new RandomRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator that places rooms by binary space partitioning.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Placer parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the BSP pipeline.</returns>
        public static DungeonGenerator CreateBsp(
            GenerationSettings settings,
            BspPlacementSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            new(settings, new BspRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator that places rooms where a cellular automaton finds open space.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Automaton parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the cellular automata pipeline.</returns>
        public static DungeonGenerator CreateCellularAutomata(
            GenerationSettings settings,
            CellularAutomataSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            new(settings, new CellularAutomataRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator that places rooms along a random walk.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Walker parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the random walk pipeline.</returns>
        public static DungeonGenerator CreateRandomWalk(
            GenerationSettings settings,
            RandomWalkSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            new(settings, new RandomWalkRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator from explicit components.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placer">Room placer.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the supplied algorithms and the default validator set.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> or <paramref name="placer"/> is <see langword="null"/>.</exception>
        public static DungeonGenerator Create(
            GenerationSettings settings,
            IRoomPlacer placer,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            new(settings, placer, connector, version);

        /// <summary>
        /// Creates the default connector: a minimum spanning tree with redundant links.
        /// </summary>
        /// <returns>A connector that guarantees reachability and adds loops.</returns>
        public static IRoomConnector DefaultConnector() => new LoopConnector(new MinimumSpanningTreeConnector());

        /// <summary>
        /// Runs the pipeline, retrying while a constraint rejects the attempt.
        /// </summary>
        /// <returns>
        /// The generation result. Check <see cref="GenerationResult.Succeeded"/> before using the dungeon; a rejected or
        /// failed run explains itself through diagnostics.
        /// </returns>
        public GenerationResult Generate()
        {
            var attempts = _constraints.Count == 0 ? 1 : MaxAttempts;
            var retries = 0;

            for (var attempt = 0; attempt < attempts; attempt++)
            {
                var settings = attempt == 0 ? _settings : _settings.WithSeed(RetrySeed(attempt));
                var result = BuildPipeline(settings).Execute();

                if (!result.Succeeded)
                {
                    return result;
                }

                var violations = CollectViolations(result.Dungeon!);
                if (violations.Count == 0)
                {
                    return retries == 0 ? result : WithRetryNote(result, retries);
                }

                retries++;
                if (attempt == attempts - 1)
                {
                    return Exhausted(result, violations, attempts);
                }
            }

            return WithRetryNote(BuildPipeline(_settings).Execute(), retries);
        }

        private GenerationPipeline BuildPipeline(GenerationSettings settings) =>
            GenerationPipeline
                .Create(settings, _version)
                .Then(new RoomPlacementStage(_placer))
                .Then(new DungeonAssemblyStage(_connector))
                .Then(new RoleAssignmentStage(_roleSettings))
                .Then(new ValidationStage(_validators))
                .Then(new GenerationResultStage())
                .Build();

        private List<Diagnostic> CollectViolations(LogicalDungeon dungeon)
        {
            var violations = new List<Diagnostic>();
            foreach (var constraint in _constraints)
            {
                if (constraint.IsSatisfied(dungeon, out var violation))
                {
                    continue;
                }

                // A rejection without a diagnostic would silently discard an attempt, so it is a contract violation.
                if (violation is null)
                {
                    throw new InvalidOperationException(
                        FormattableString.Invariant(
                            $"Constraint '{constraint.Id}' rejected a dungeon without reporting a diagnostic (AUD-017)."));
                }

                violations.Add(violation);
            }

            return violations;
        }

        private ulong RetrySeed(int attempt) =>
            SeedDerivation.Derive(_settings.Seed, FormattableString.Invariant($"retry.{attempt}"));

        private static GenerationResult WithRetryNote(GenerationResult result, int retries)
        {
            var diagnostics = new List<Diagnostic>(result.Diagnostics)
            {
                new(
                    RetriedDiagnosticId,
                    DiagnosticSeverity.Info,
                    "dungeon",
                    FormattableString.Invariant($"{retries} attempt(s) were rejected by constraints before this dungeon was accepted.")),
            };

            return new GenerationResult(result.Version, result.Settings, result.Dungeon, diagnostics);
        }

        private static GenerationResult Exhausted(GenerationResult result, List<Diagnostic> violations, int attempts)
        {
            var diagnostics = new List<Diagnostic>(result.Diagnostics);
            diagnostics.AddRange(violations);
            diagnostics.Add(new Diagnostic(
                ExhaustedDiagnosticId,
                DiagnosticSeverity.Error,
                "dungeon",
                FormattableString.Invariant($"None of {attempts} attempt(s) satisfied the configured constraints.")));

            return new GenerationResult(result.Version, result.Settings, result.Dungeon, diagnostics);
        }
    }
}
