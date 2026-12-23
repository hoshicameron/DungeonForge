# Audit Report 02 — Algorithms, Determinism, and Performance

**Roles:** Procedural Generation Specialist, Performance Engineer
**Scope:** the four placers, the connectors, role assignment, rasterization, determinism guarantees, and measured
runtime cost.
**Verdict:** determinism is real and demonstrable; the algorithms are correct within their documented contracts; the
two documented capacity limits (BSP depth, walker budget) and the cost profile of rasterization are the parts a user
will hit first.

---

## 1. Determinism

**Verified, three independent ways.**

1. **Repeatability in one process.** The same settings produced identical dungeons on repeated calls for all four
   placers, including after 1,000 draws from an unrelated `Pcg32Random`.
2. **Repeatability across processes.** Two separate invocations of the same binary produced byte-identical
   fingerprints for Random, BSP, CellularAutomata, RandomWalk, and a constraint-driven run:

   ```text
   random           ok=True rooms=10 diag=0 sha=4DA05BC742E396BB
   bsp              ok=True rooms=12 diag=0 sha=AE535BA388C7AE98
   ca               ok=True rooms=8  diag=0 sha=7B4BC76E7A9E9BA0
   walk             ok=True rooms=11 diag=0 sha=D878A80364D3C186
   loop-constraint  ok=True rooms=12 diag=0 sha=AE535BA388C7AE98
   ```

3. **Pinned goldens in CI.** `GenerationInvariantTests` pins SHA-256 fingerprints for BSP and Random at seed
   20240601 and fails with an instruction to bump `GeneratorVersion` when output changes.

**Structural evidence.** `SeedDerivation.Derive` is FNV-1a over the UTF-8 stage identifier plus a splitmix64
finalizer — integer-only. `Pcg32Random` is XSH-RR with fixed constants (ADR-0007). Every stage receives its own
stream, so adding a stage does not shift another stage's sequence. BSP splits on integer percentages, not floats
(ADR-0014). The only floating-point surface in the libraries is `IRandomSource.NextDouble`, which multiplies by
2^-32 — an exact operation in IEEE-754 — and no algorithm calls it.

**Not tested.** Cross-platform equality (Mono/IL2CPP vs .NET) is claimed in the README but cannot be verified here;
the design makes it likely (no floats, no unordered dictionary iteration in the algorithms, no culture-sensitive
formatting). The claim should keep its current "Assumed" label until a Unity run confirms it.

**AUD-018 (Low).** Goldens exist only for Random and BSP. CellularAutomata and RandomWalk would change output without
a CI failure.

## 2. Placement algorithms

| Placer | Strategy | Complexity | Notes |
|---|---|---|---|
| `RandomRoomPlacer` | rejection sampling, `AttemptsPerRoom` per room | O(target² · attempts) worst case | no spatial index; fine to ~200 rooms |
| `BspRoomPlacer` | one-leaf-at-a-time partition, inset rooms | O(leaves²) from `List.Remove` | exact room count up to `2^MaxDepth` |
| `CellularAutomataRoomPlacer` | 45% noise + 5 smoothing passes, flood fill, region → bounding box | O(W·H·iterations + W·H) per mask, up to 8 masks | caves approximated by rectangles (ADR-0017) |
| `RandomWalkRoomPlacer` | random walker, room attempt every `StepsPerRoom` steps | O(stepBudget · attempts) | bounded by `StepBudget`, not by target |

**Correctness observations**

- Spacing semantics are identical across all four placers (`Separation(...) < spacing` → reject), and
  `RoomSpacingValidator` uses the same definition. No placer can produce a dungeon that the validator rejects for
  spacing — confirmed by 4,800 generations with zero overlap violations.
- `RandomRoomPlacer.IsTooClose` implements the same gap rule with a different formulation (AABB expansion). The audit
  checked the boundary: at `spacing = 0` the placer accepts rooms that touch (observed minimum gap 0), which is the
  documented meaning of zero spacing, and the validator agrees — no spacing violation appeared in 4,800 generations.
- CA region bounding boxes can overlap each other (U-shaped regions), but the separation check rejects the overlap, so
  no invalid dungeon escapes.
- BSP's `leaves.Remove(leaf)` uses record equality; identical leaves are interchangeable, so removing the first match
  is harmless.
- The walker reflects at the bounds rather than clamping the step, so it cannot leave the map; when it is pinned in a
  corner the placement attempts fail and the step budget drains — reported as shortfall, not hidden.

**AUD-008 (Medium).** BSP cannot exceed `2^MaxDepth` rooms: 70–80 requested in 300×200 produced 64 and
`layout.room-shortfall`. ADR-0014's claim that "BSP honours the room count exactly" is true only below the ceiling.

**AUD-007 (Medium).** A one-room dungeon can never satisfy `RequiredRolesValidator(Start, Exit)`. Confirmed:
`IntRange.Exactly(1)` fails with `validation.missing-role [role:exit]`, and the `1..2` configuration failed on
95–180 of 200 seeds depending on placer.

**AUD-013 (Low).** `corridorWidth = 2` yields a three-cell corridor (measured 1 → 1, 2 → 3, 3 → 3). The XML doc's
formula is correct; its prose is not.

## 3. Connectivity and roles

**Verified.** `MinimumSpanningTreeConnector` is Prim's algorithm over Manhattan distance between room centres, seeded
at the lowest identifier and tie-broken by identifier pairs, so the tree is independent of input order. `LoopConnector`
adds `ExtraLinkPercent` of `n-1` links, preferring dead ends, then shortest links within `MaximumExtraLinkLength`.

`RoleAssignmentStage` assigns Start to the first room, Exit to the BFS-farthest room, Boss to the BFS-farthest room
from Exit when at least four rooms exist, Treasure to dead ends (then farthest rooms), and Shop/Challenge randomly from
the remainder. Deterministic, and it never overwrites an assigned role.

Consequence worth knowing: Start is always room 0, which for BSP is the top-left-most room and for Random is the first
placed room. That is deterministic but not "most central". Acceptable; it should be stated in the role documentation
rather than discovered.

**Verified.** Every successful dungeon in the sweep had exactly one Start and one Exit, and a single connected
component (2,400 successful generations, 0 violations).

## 4. Rasterization

**Verified.** Corridors are L-shaped (horizontal first) from centre to centre, carved with a square stamp; room cells
are never overwritten, so a corridor crossing a room merges into it. Doors are corridor cells 4-adjacent to a room
cell. Walls are void cells within `thickness` (8-neighbour ray) of a walkable cell.

Connectivity after rasterization holds: 50/50 BSP seeds produced grids where every room centre is reachable from room 0
by 4-neighbour flood fill.

Known cosmetic limits (consistent with the ADRs): L-corridors produce a small number of wide door clusters when a
corridor runs alongside a room, and a corridor that passes next to a room it does not connect still becomes a door
because door marking is global, not per connection.

## 5. Performance

**BenchmarkDotNet, `--job short`, 4 logical cores, .NET 10.0.16, Release** (Verified):

| Method | Mean | Allocated |
|---|---:|---:|
| `GenerateSmall` (64×48, 8–10 rooms, BSP) | 10.99 µs | 28.4 KB |
| `GenerateLarge` (200×160, 40–50 rooms, BSP) | 81.9 µs | 116.8 KB |
| `Rasterize` (64×48 dungeon) | 64.2 µs | 26.4 KB |
| `BuildRenderPlan` | 7.3 µs | 33.0 KB |
| `Serialize` | 4.1 µs | 13.9 KB |
| `Deserialize` | 12.5 µs | 8.6 KB |

**Scaling probe** (single warm run per row, `Stopwatch` + `GC.GetAllocatedBytesForCurrentThread`; Verified):

| Size | Placer | Generate | Rasterize | Plan | JSON | Allocated | Rooms | Tiles |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 64×48 | BSP | 0.22 ms | 4.61 ms¹ | 1.29 ms¹ | 9.91 ms² | 0.13 MB | 8 | 753 |
| 200×160 | BSP | 0.79 ms | 2.14 ms | 0.31 ms | 0.10 ms | 0.66 MB | 45 | 4,954 |
| 400×300 | Random | 2.00 ms | 4.90 ms | 0.67 ms | 0.26 ms | 1.66 MB | 90 | 11,652 |
| 400×300 | CA | 19.13 ms | 6.55 ms | 0.45 ms | 0.13 ms | 2.09 MB | 97 | 16,004 |
| 800×600 | Random | 4.19 ms | 20.78 ms | 1.13 ms | 0.21 ms | 4.59 MB | 157 | 26,902 |
| 800×600 | CA | 49.87 ms | 16.06 ms | 1.24 ms | 0.34 ms | 7.28 MB | 182 | 38,309 |

¹ First-call JIT for the rasterizer/plan paths. ² First-call JIT for `System.Text.Json`; later rows show 0.1–0.3 ms.

Reading of the numbers:

- **Generation is cheap** — tens of microseconds at game scale, low hundreds at 800×600. The budget is fine for
  runtime generation during a loading screen.
- **Rasterization dominates** at every size, and it is the only stage that is O(W·H) with a large constant:
  `AddWalls` scans every cell, probes 8 directions × thickness, and buffers wall coordinates in a `List`. For 800×600
  that is 480k cells × 8 probes plus a ~50k-entry list.
- **CellularAutomata is the most expensive placer** by an order of magnitude at 400×300 and above (up to 8 mask
  attempts × 2 `bool[W·H]` buffers).
- **Allocations** reach 4.6–7.3 MB per generate+raster+plan at 800×600. That is one GC generation per level in Unity,
  acceptable at load time, unacceptable per frame.

**AUD-010 (Medium).** The benchmark suite covers only the 64×48 configuration, so the dominant cost and its scaling are
invisible in CI. The recommendation is to add a large-size benchmark *before* optimizing, per the repository's own
rule, then make the three targeted changes listed in the register.

**AUD-014 (Low).** The render plan re-allocates its read-only wrappers on every property read, which matters to hosts
that iterate tiles per frame.

## 6. Algorithmic gaps against §6 and §8

| Specification item | Status |
|---|---|
| §6.1 Random, BSP | Implemented, tested |
| §6.2 Cellular automata, random walk | Implemented as *placement* strategies returning rectangles (ADR-0017, documented honestly) |
| §6.3 MST connectivity, loops, dead ends | Implemented (`MinimumSpanningTreeConnector`, `LoopConnector`, degree-based treasure placement) |
| §8.1 Constraints (required roles, loop count) | Two constraints implemented; "minimum corridor width" and "path length" are examples, not implemented |
| §8.2 Validation of bounds, overlap, connectivity, room count, roles | Implemented |
| §8.2 "rasterized output consistent with the logical model" | Asserted by tests, not validated at runtime — see report 01 §7 |

## 7. Conclusion

The generation core is deterministic by construction and correct across 4,800 audited generations. The two limits a
user will meet are BSP's 64-room ceiling (AUD-008) and the impossibility of a one-room dungeon (AUD-007); both are
reporting-quality problems rather than algorithmic ones. Performance is adequate for runtime generation; the work
worth doing is measurement at scale (AUD-010), not speculative optimization.
