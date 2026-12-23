# ADR-0013: Diagnostics and Generation Result Contract

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation infrastructure (M2) |

## Context

`DUNGEONFORGE_SPEC.md` §8 requires validation failures to be reported "explicitly and structurally (identifier,
severity, subject, message)" and forbids reporting invalid output as a successful generation. §5.2 adds that "failure
reporting is a first-class output of the pipeline, not an exception-only path".

That forces three connected decisions in M2, before any algorithm exists:

1. Where the diagnostic type lives.
2. How a run reports failure without throwing.
3. What a caller must check to know a dungeon is usable.

## Problem

- If diagnostics live in `Generation`, validation and serialization would each need their own copy, or would have to
  depend on the generation layer for a data type that is not generation-specific.
- If a run throws on failure, callers must wrap generation in `try`/`catch` and lose the partial dungeon and the full
  list of problems. A single exception can only carry one message.
- If "success" is implicit — "a dungeon came back, so it worked" — a stage can return an invalid dungeon and nothing
  in the type system or the API signals it.

## Alternatives considered

**Exceptions for failure.** Simple to implement and idiomatic for programmer errors. Rejected: generation failure is an
expected outcome (a seed can produce an unplaceable layout), and callers need every problem, not the first one.
Exceptions are reserved for misuse of the API, such as a stage returning `null`.

**Diagnostics in `Generation`, re-declared in `Serialization`.** Rejected: two incompatible diagnostic types force
translation code and let identifiers drift.

**A boolean `Success` supplied by the pipeline.** Rejected: it can disagree with the diagnostics list. Deriving success
from the data removes the possibility of contradiction.

**Diagnostics as strings with a level prefix.** Rejected by §8.3: callers cannot branch on a message, and message
wording is not a stable contract.

**Throwing diagnostics away on failure and returning only the message list.** Rejected: keeping the invalid dungeon lets
callers render it, and lets tests assert on what went wrong spatially rather than only on the code.

## Decision

**Diagnostics are core data.** `Diagnostic` (a record with `Id`, `Severity`, `Subject`, `Message`) and
`DiagnosticSeverity` (`Info`, `Warning`, `Error`) live in `DungeonForge.Core.Diagnostics`, the lowest layer, so
generation, validation, and serialization share one type without layering violations. `Id` is a stable dotted code
(`validation.room-outside-bounds`); `Subject` names the thing concerned (`room:3`, `dungeon`).

**A mutable bag per run.** `DiagnosticBag` accumulates diagnostics in insertion order and is created per run, never
shared globally. Insertion order is the report order, which keeps reports reproducible for a given seed. `Items`
returns a snapshot so a result cannot change after construction.

**Errors, not exceptions, for expected failure.** Stages add diagnostics and keep running when later stages can still
produce useful information. Exceptions are used only for API misuse: a `null` stage, an empty stage identifier, a stage
that returns `null`, or a pipeline that does not end in a result stage.

**Success is derived, never supplied.** `GenerationResult.Succeeded` is `Dungeon is not null && !HasErrors`. A result
may carry an invalid dungeon together with its error diagnostics so callers can inspect it, but it still reports
`Succeeded == false`. A result with no dungeon must carry at least one error diagnostic, which the constructor enforces:
silent failure is not representable.

**Provenance travels with the result.** `GenerationResult` carries `GeneratorVersion` and the `GenerationSettings` used,
so a result is self-describing for reproduction and serialization.

## Consequences

**Positive**

- One diagnostic type across generation, validation, and persistence; no translation layer.
- Callers check exactly one thing (`Succeeded`) and can still enumerate every problem.
- Tests can assert on codes and subjects instead of message text.
- Keeping the invalid dungeon makes debugging a failing seed straightforward.

**Negative**

- Callers who ignore `Succeeded` can use an invalid dungeon; the API cannot prevent that, only document it.
- Two ways to signal a problem (diagnostic or exception) require a clear rule, which is why the rule is stated above.
- `DiagnosticBag` is mutable, so stages must not retain it beyond their execution.

## Known limitations

- `Diagnostic.Id` values are not yet declared as a public catalogue of constants; identifiers are documented per
  validator as validators are added (M5). Introducing the catalogue later is additive.
- Diagnostic ordering is deterministic per seed but is not a semantic guarantee: a reordered pipeline changes the order
  in which problems are reported.
- No localization support; messages are invariant English strings.

## Status

Accepted. Implemented in M2 (`Core/Diagnostics`, `Generation/GenerationResult`). Behaviour that changes which
diagnostics are reported for the same input changes generated output reports and requires a generator version bump only
if it also changes the dungeon itself.
