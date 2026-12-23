# Audit Report 01 — Architecture and Code Quality

**Roles:** Principal Software Architect, Senior C#/.NET Engineer
**Scope:** layering, dependency boundaries, public contracts, domain model, pipeline design, code quality, and
conformance with the architectural rules of `DUNGEONFORGE_SPEC.md` and the ADRs.
**Verdict:** the architecture is sound and disciplined; it does what the specification asks of a hybrid spatial model
and an engine-independent core. Findings here are contract-shape issues, not structural ones.

---

## 1. Layering and dependencies

**Verified.** Project references form a strict chain with no cycles and no upward dependency:

```text
DungeonForge.Core            (netstandard2.1, no package references)
   └── DungeonForge.Generation      (Core)
         ├── DungeonForge.Serialization    (Core, Generation; System.Text.Json 8.0.5)
         └── DungeonForge.Unity.Runtime    (Core, Generation, Serialization)  ← asmdef
               └── DungeonForge.Unity.Editor (… + Runtime)                    ← asmdef, Editor platform only
```

`Serialization` depends on `Generation` because it persists `GenerationSettings` and `GeneratorVersion`. That is the
only questionable edge in the graph: it means a host that wants to persist a `LogicalDungeon` also takes the whole
generation assembly. Given that settings persistence is a stated requirement (§12.1) and the alternative is a third
"configuration" assembly, the trade-off is reasonable and is recorded in ADR-0021.

The engine-independence rule (§14.1) is enforced rather than asserted: `EngineIndependenceTests` inspects the Core
assembly's referenced assemblies, greps Core sources for `UnityEngine`/`UnityEditor`, and greps for ambient randomness
(`System.Random`, `new Random(`, `Guid.NewGuid`). This is the right shape of guard — it fails on the mistake rather than
documenting it.

**Structurally validated.** No global mutable state, no singletons, no static service locators, no `async`. The only
statics are pure helpers (`SeedDerivation`, `DungeonFormat`) and factory methods. `DungeonGenerator` caches one
`GenerationPipeline` lazily (`DungeonGenerator.cs:135`) but `Generate()` rebuilds per attempt, so the cache is a
convenience for inspection, not shared mutable state.

## 2. Domain model

**Verified.** `LogicalDungeon` is authoritative; `TileGrid` is derived and never feeds back. Rooms carry
`RoomId`/`GridRect`/`RoomRole`; connections are canonicalised to ascending endpoint order so equality is order-free
(`Connection.cs`); `DungeonTopology` rejects duplicate ids, unknown endpoints, self-connections and duplicate edges.
`GridRect` is half-open on the far edges (`Right`/`Bottom` exclusive), and every consumer — validators, placers,
rasterizer, render plan — uses the same convention. The audit found no place where the convention flips.

`RoomRole` is an extensible value type with a keyed lookup, which lets a project add roles without forking the
enumeration. `RoomRole.TryCreate` is used by the deserializer, so custom roles survive a round trip (verified).

## 3. Pipeline contracts

**Verified.** `GenerationPipeline` is a typed builder (`Then<TSettings, TNext>`), validates that the last stage yields
`GenerationResult`, rejects null stage output, and gives every stage its own RNG stream derived from
`SeedDerivation.Derive(seed, stageId)`. The design is small, testable, and free of the abstraction tax the specification
warns about (§5.3): there is no stage registry, no dependency-injection container, and no lifecycle beyond
`Execute()`.

Two contract weaknesses, both Low:

- **AUD-016** — stage identifiers are not required to be unique, and they *are* the RNG stream identity. A collision
  silently shares a stream. `RoomPlacementStage.Id => _placer.Id` makes a collision possible from outside the library.
- **AUD-017** — a constraint that returns `false` with a null violation is treated as satisfied, which fails open.

The exception policy is coherent and documented (ADR-0013): expected failure produces diagnostics; exceptions are for
API misuse. The audit found exactly one exception path that violates the spirit of that rule, and it is in the Unity
adapter, where serialized data is treated as programmer input (**AUD-004**).

## 4. Result and configuration types

**Verified.** `GenerationResult` is immutable, validates its own invariants at construction (a result without a
dungeon must carry an error), and derives `Succeeded` from `Dungeon != null && !HasErrors`, so a failed run cannot
report success. That is the right default and it is the reason the constraint-retry loop cannot leak a bad dungeon as
success.

`GenerationSettings` is the single configuration surface for generation and covers seed, bounds, room count, room
width, room height, and spacing — every parameter that changes layout, per §6.4. Rasterization parameters live in
`RasterizationSettings` and correctly do not affect the logical output.

**AUD-012 (Medium).** On constraint exhaustion the result keeps the last rejected dungeon while reporting
`Succeeded = false`. ADR-0013 defends keeping it, and the Unity adapter gates on `Succeeded`, so the library is
internally consistent — but `result.Dungeon!` compiles on a failed result, which is the one place a caller can obtain
an unvalidated dungeon with a null-forgiving operator. A `ValidatedDungeon` (or renaming on failure) would remove the
footgun at the next major.

## 5. Code quality

| Property | Value | Evidence |
|---|---|---|
| Source files / lines | 62 / 7,624 | `git ls-files` (**Verified**) |
| Test files / lines | 54 / 7,113 | ratio ≈ 0.93 test lines per source line (**Verified**) |
| Public types | 72 | (**Verified**) |
| Build | 0 warnings, 0 errors with `-warnaserror` | (**Verified**) |
| Nullable | enabled, `LangVersion 12` | `Directory.Build.props` (**Verified**) |
| API docs | enforced — `GenerateDocumentationFile` + warnings-as-errors | (**Verified**) |
| Largest files | `DungeonJsonSerializer` 458, `DungeonGraph` 385, `CellularAutomataRoomPlacer` 345 | (**Verified**) |

Nothing exceeds 500 lines; the largest files are cohesive (a serializer, a graph, an algorithm). Naming is consistent,
XML docs explain *why* rather than restating signatures, and comments are sparse and load-bearing. The code is
`netstandard2.1`-clean: no `Span`-only APIs, no `System.Text.Json` in Core, no C# features newer than 12.

**AUD-014 (Low).** `DungeonRenderPlan.Tiles` and `.Rooms` allocate a fresh `ReadOnlyCollection` on every read
(`DungeonRenderPlan.cs:81,86`). Cache them in the constructor.

## 6. Specification conformance (architecture rules)

| Rule | Status | Evidence |
|---|---|---|
| Logical model authoritative, grid derived (§4) | Met | rasterizer reads the model; nothing writes back |
| Core engine-independent, enforced (§14.1) | Met | assembly-reference and source guards in CI |
| Unity consumes through an adapter (§11) | Met at source level; distribution broken (see report 03) | `DungeonRenderPlan` seam |
| No hidden configuration values (§6.4) | Met for generation; two constants are undocumented — BSP depth cap (**AUD-008**) and the two-room minimum (**AUD-007**) | code + probes |
| Constraints ≠ validation (§8) | Met | `IGenerationConstraint` retries; `IDungeonValidator` reports |
| ADR per consequential decision (§17) | Met | 23 ADRs, indexed and tested for presence |
| No premature abstraction / no singletons / no async | Met | no such constructs exist |

## 7. Architectural risks

1. **The rasterizer is outside the pipeline.** Validation runs on the logical dungeon; the tile grid is produced by a
   separate call, so nothing validates "rasterized output is consistent with the logical model" at runtime (§8.2 lists
   that as an example of validation). Tests assert it (50/50 seeds verified connected), but a host that supplies its
   own rasterizer gets no guard. A `DungeonValidator`-style check over `(dungeon, grid)` would close the gap.
2. **The library has one composition seam (`DungeonGenerator`) and one lower-level seam (`GenerationPipeline`).**
   That is the right number. The risk is the opposite of over-abstraction: hosts that need a different stage order must
   assemble stages themselves, and `ValidationStage` is not obviously discoverable. The `DungeonGenerator` XML docs do
   point at it, which is adequate.
3. **`Serialization` → `Generation` coupling** (discussed in §1) is acceptable but should be revisited if a second
   consumer of `GenerationSettings` appears.

## 8. Conclusion

The architecture meets the specification's structural goals and is unusually consistent for a 1.0: one spatial
convention, one configuration surface, one result type, explicit contracts, enforced layering. The findings in this
report are contract refinements (AUD-012, AUD-014, AUD-016, AUD-017) and documentation accuracy (AUD-007, AUD-008,
AUD-023) — none of them requires re-architecting anything.
