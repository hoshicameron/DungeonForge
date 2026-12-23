# ADR-0019: Role Assignment Is a Stage, Not a Placer Concern

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation pipeline (M5) |

## Context

`RoomRole` has existed since M1 and every room was `Normal` until now. Roles are what make a dungeon playable: without a
start and an exit, validation cannot say anything useful about the result, and the Unity adapter has nothing to spawn
the player on.

`DUNGEONFORGE_SPEC.md` §5.1 step 7 places role assignment after assembly, and §7.2 says roles are semantic information
rather than geometry.

## Problem

1. Who assigns roles — the placer, the connector, or a separate stage?
2. What rules produce defensible roles without a designer?
3. How are roles kept deterministic when some of them (shop, challenge) should vary with the seed?
4. What happens when the dungeon is too small to hold every role?

## Alternatives considered

**Placers assign roles.** Rejected: a placer produces footprints and knows nothing about the graph, so it cannot know
which room is farthest from the start. It would also force every future placer to reimplement the rules.

**The connector assigns roles.** Rejected: the connector decides topology, and mixing "which rooms are linked" with
"which room is the boss" makes both harder to test and makes the connector's output depend on role policy.

**Random role assignment.** Rejected: a randomly placed exit may be next to the start, which defeats the point. Randomness
is reserved for the roles whose position does not matter (shop, challenge).

**Roles as a post-processing step outside the pipeline.** Rejected: it would be optional, so some dungeons would reach
validation without roles and fail for a reason the caller cannot fix.

## Decision

**A dedicated stage, `RoleAssignmentStage`, runs after assembly and before validation.** Its rules are fixed and
documented rather than configurable, because a designer who wants different rules wants a different stage:

| Role | Rule |
|---|---|
| Start | Lowest room identifier |
| Exit | Farthest from the start in graph hops; ties to the lowest identifier |
| Boss | Farthest from the exit; only when the dungeon has at least four rooms |
| Treasure | Dead ends first (they are rewards you must walk to), then the rooms farthest from the start |
| Shop, Challenge | Drawn from the remaining rooms using the stage's own random stream |

Distance is measured in graph hops, not cells: a long detour is what makes an exit feel far, and hops are what the
player experiences.

**Counts are configuration.** `RoleAssignmentSettings` exposes `TreasureCount`, `ShopCount`, and `ChallengeCount`; the
graph-derived roles are not configurable because they are consequences of topology, not preferences.

**A room keeps at most one role, and priority resolves conflicts.** Start, exit, boss, treasure, shop, challenge — in
that order. When there are fewer rooms than roles, the higher-priority roles win and validation reports the missing ones.
The alternative — silently dropping the start — would produce a dungeon that cannot be played and does not say why.

**Role assignment rebuilds the dungeon rather than mutating it.** Rooms are immutable, so the stage constructs a new
`LogicalDungeon` with the same bounds, identifiers, bounds, and connections, and the new roles. Immutability is worth the
copy: nothing downstream can be surprised by a room changing under it.

## Consequences

**Positive**

- Every generated dungeon has a start and an exit whenever it has at least two rooms, so validation means something.
- Roles are deterministic for a given seed and independent of placer and connector implementation.
- A future role policy is a new stage, not a change to three existing types.

**Negative**

- The rules are opinions. "Exit farthest from start" is a good default and a poor universal truth.
- Rebuilding the dungeon allocates a second graph per run.
- The stage reads `GetDegree`, so it assumes the graph is final; a later stage that prunes dead ends would invalidate
  treasure placement.

## Known limitations

- No room-count-driven scaling of shop and challenge counts; they are absolute numbers.
- No support for multiple floors, keys, or locked doors, which is where role assignment usually grows next.
- Treasure is limited to dead ends when they exist, so a dungeon with many dead ends may place treasure in rooms that are
  hard to reach by design.

## Status

Accepted. Implemented in M5 (`Generation/Stages/RoleAssignmentStage.cs`), enabled by default in `DungeonGenerator`.
