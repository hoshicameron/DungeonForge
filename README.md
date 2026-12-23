# DungeonForge

A modular, deterministic procedural dungeon generation framework for C# — with an engine-independent core and a
separate Unity integration layer.

> **Status: v1.0.0 — M0–M7 complete.**
> The library is feature complete — four placement algorithms, spanning-tree connectivity with loops, role assignment, a
> fixed validator set, constraint-driven retries, tile-grid rasterization, and versioned JSON, all deterministic from an
> explicit seed — and the Unity adapter that consumes it is implemented. Unity runtime compatibility is **not verified**
> in a real Editor; see [Unity compatibility](#unity-compatibility--read-this-before-relying-on-it). See
> [Roadmap](#roadmap) or the [v1.0.0 completion report](docs/reports/v1.0.0-release-report.md).

## What it is

DungeonForge generates 2D top-down dungeons at **runtime** from an explicit seed and configuration. The logical
dungeon (rooms, connections, topology, semantic roles) is authoritative; a rasterization stage derives a tile grid for
engines to consume.

| Property | Value |
|---|---|
| Language | C# (LangVersion 12) |
| Core target | `netstandard2.1` |
| Development / test target | `net10.0` |
| Unity targets | Unity 2022.3 LTS, Unity 6 (.NET Standard 2.1 API profile) |
| Testing | NUnit |
| Benchmarking | BenchmarkDotNet |
| Serialization | Versioned JSON (behind an abstraction) |
| License | MIT |

## Quick start

```csharp
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;

var settings = new GenerationSettings(
    seed: 20240601UL,
    bounds: new GridRect(0, 0, 80, 60),
    roomCount: new IntRange(8, 12),
    roomWidth: new IntRange(4, 8),
    roomHeight: new IntRange(4, 8));

var result = DungeonGenerator.CreateBsp(settings).Generate();

if (!result.Succeeded)
{
    foreach (var diagnostic in result.Diagnostics)
    {
        Console.WriteLine(diagnostic);
    }

    return;
}

foreach (var room in result.Dungeon!.Rooms)
{
    Console.WriteLine($"{room.Id} {room.Bounds} {room.Role}");
}
```

The same seed and settings always produce the same dungeon, on every platform. Four factories choose the layout
strategy — `CreateRandom`, `CreateBsp`, `CreateCellularAutomata`, `CreateRandomWalk` — and all return the same result
type with a minimum spanning tree plus loops as the default topology.

Every run is validated before it can succeed: rooms are checked against the bounds, spacing, connectivity, room count,
and role rules, and the rooms carry roles (start, exit, boss, treasure, shop) assigned from the graph. Design rules that
should change the layout rather than reject it are expressed as constraints:

```csharp
var generator = new DungeonGenerator(
    settings,
    new BspRoomPlacer(),
    constraints: new IGenerationConstraint[] { new LoopConstraint(minimumLoops: 1) });

var result = generator.Generate(); // retries with derived seeds until a dungeon has a loop
```

From a dungeon, the tile grid and a JSON file are one call each:

```csharp
var grid = new CorridorRasterizer().Rasterize(result.Dungeon!, new RasterizationSettings());
Console.WriteLine(grid.ToAscii());

var json = new DungeonJsonSerializer().Serialize(
    new DungeonDocument(result.Version, result.Settings, result.Dungeon!));
```

In Unity, generation, painting, and spawning are three components plus a settings asset; the library decides what goes
where through an engine-agnostic render plan:

```csharp
using DungeonForge.Unity.Runtime;

public sealed class DungeonBootstrap : MonoBehaviour
{
    [SerializeField] private DungeonGeneratorBehaviour generator;
    [SerializeField] private DungeonTilemapPainter painter;
    [SerializeField] private DungeonRoomSpawner spawner;

    private void Start()
    {
        if (!generator.Generate())
        {
            return; // Diagnostics are already in the Console.
        }

        painter.Paint(generator.Plan!);
        spawner.Spawn(generator.Plan!);
    }
}
```

See [docs/guides/unity-integration.md](docs/guides/unity-integration.md) for the scene setup, coordinate mapping, and
failure behaviour.

## Non-negotiables

1. **Determinism.** Same seed + configuration + generator version ⇒ same dungeon. No ambient randomness.
2. **Engine independence.** The core never references `UnityEngine`; Unity consumes it through an adapter.
3. **Hybrid spatial model.** Logical model is authoritative; the grid is derived.
4. **Constraints ≠ validation.** Constraints steer generation; validation evaluates the result and reports structured
   diagnostics.
5. **Invalid output is never reported as success.**

## Repository layout

```text
src/
  DungeonForge.Core/            domain model, spatial primitives, contracts   (netstandard2.1)
  DungeonForge.Generation/      RNG, pipeline, algorithms, constraints,        (netstandard2.1)
                                rasterization, render plan
  DungeonForge.Serialization/   versioned persistence                         (netstandard2.1)
  DungeonForge.Unity.Runtime/   Unity runtime adapter (asmdef, compiled by Unity)
  DungeonForge.Unity.Editor/    Unity editor tooling  (asmdef, compiled by Unity)
tests/
  DungeonForge.Core.Tests/               unit tests + engine-independence guards
  DungeonForge.Generation.Tests/         generation tests + dependency-boundary guards
  DungeonForge.Integration.Tests/        pipelines, serialization, structure validation
  DungeonForge.Unity.Compatibility.Tests/ adapter compiled and tested against Unity API stubs
  DungeonForge.Performance.Tests/        BenchmarkDotNet console project
samples/
  DungeonForge.Sample/          console walkthrough: generate, print, save, reload, verify
docs/{adr,architecture,guides}   build/   .github/workflows/
```

The Unity projects are intentionally **not** part of the .NET solution: they require `UnityEngine` and are compiled by
Unity. See [ADR-0009](docs/adr/ADR-0009-repository-structure.md). Their sources are compiled by
`DungeonForge.Unity.Compatibility.Tests` against a stub of the Unity API, so adapter logic is covered in CI
([ADR-0023](docs/adr/ADR-0023-stub-compiled-unity-verification.md)).

## Build and test

Requires .NET SDK 10.0.405 (pinned in `global.json`); SDK 8.0.428 is used for compatibility builds.

```bash
dotnet restore
dotnet build --configuration Release -warnaserror
dotnet test  --configuration Release
```

Benchmarks (BenchmarkDotNet; generation at two sizes, rasterization, render plan, JSON round trip):

```bash
dotnet run --project tests/DungeonForge.Performance.Tests -c Release
```

Sample walkthrough — generates, prints an ASCII map, saves JSON, reloads it, and proves the reload is identical. It
exits non-zero on failure, so CI runs it as a smoke test:

```bash
dotnet run --project samples/DungeonForge.Sample -c Release -- --seed 7
```

## Unity compatibility — read this before relying on it

**Unity runtime compatibility is NOT verified.** Unity Editor is not available in the development environment, so the
integration layer is validated in three tiers:

1. **Structural (automated)** — library assemblies must not reference Unity assemblies; `.asmdef` files must be valid,
   correctly separated, and player-compatible.
2. **Compiled against stubs (automated)** — the adapter sources in `src/DungeonForge.Unity.*` are compiled against a
   stub of the Unity API surface and tested for behaviour: settings mapping, generation, error logging, tile mapping,
   spawn placement, editor preview. This proves adapter logic; it proves nothing about Unity itself
   ([ADR-0023](docs/adr/ADR-0023-stub-compiled-unity-verification.md)).
3. **Editor verification (manual)** — a checklist in
   [docs/guides/unity-verification.md](docs/guides/unity-verification.md) must be executed in Unity 2022.3 LTS and
   Unity 6 before any compatibility claim.

Every statement in this repository is labelled **Verified**, **Structurally validated**, **Assumed**, or
**Not tested**.

## Roadmap

| Milestone | Scope | Status |
|---|---|---|
| M0 | Project foundation, toolchain, CI, ADRs, build/test infrastructure | ✅ Complete |
| M1 | Core domain model (logical dungeon, rooms, connections, graph) | ✅ Complete |
| M2 | Generation infrastructure (RNG, pipeline contracts, configuration, results) | ✅ Complete |
| M3 | Random placement, BSP, basic connectivity | ✅ Complete |
| M4 | MST, loops, branching, dead ends, cellular automata, random walk | ✅ Complete |
| M5 | Constraints and validation, failure reporting | ✅ Complete |
| M6 | Rasterization and versioned serialization | ✅ Complete |
| M7 | Unity integration and tooling, manual Unity verification | ✅ Complete (Editor verification pending) |

Release: **v1.0.0** — see the [completion report](docs/reports/v1.0.0-release-report.md) for evidence and open items.

## Documentation

- [Product & Architecture Specification](DUNGEONFORGE_SPEC.md) — authoritative product baseline
- [Operating instructions](OPENHANDS_INSTRUCTIONS.md) — engineering governance and authorization boundaries
- [Architecture overview](docs/architecture/overview.md)
- [Architecture Decision Records](docs/adr/README.md)
- [Toolchain record](docs/guides/toolchain.md)
- [Unity integration guide](docs/guides/unity-integration.md)
- [Unity verification checklist](docs/guides/unity-verification.md)
- [v1.0.0 completion report](docs/reports/v1.0.0-release-report.md)
- [v1.0.0 independent technical audit](docs/audits/v1.0.0/README.md) — verdict, findings, remediation plan
- [Changelog](CHANGELOG.md)

## License

MIT — see [LICENSE](LICENSE).
