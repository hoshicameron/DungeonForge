# ADR-0018: Constraints and Validation Are Different Mechanisms

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation pipeline (M5) |

## Context

`DUNGEONFORGE_SPEC.md` §8 requires constraints and validation to be separate concepts. §5.1 step 8 also says the pipeline
must be able to accept, adjust, or reject a generated layout.

Both are "rules about a dungeon", so the temptation is to implement one mechanism with a severity flag. That collapses
two different questions — *may this dungeon be used?* and *is this dungeon correct?* — into one, and the difference
matters as soon as a rule fails.

## Problem

1. What does a constraint do that a validator cannot?
2. Where does retrying live, given that the pipeline is a straight line of stages?
3. How does a caller distinguish "the generator could not satisfy your design rules" from "the generator produced
   something broken"?
4. What happens to the dungeon when a rule fails?

## Alternatives considered

**One mechanism with severities.** Rejected: a validator that can reject an attempt has to be able to re-run the
pipeline, which means every validator needs to know about pipelines and seeds. A validator that reports but is described
as a constraint invites callers to expect retries that never happen.

**Constraints as pipeline stages that repair the dungeon.** Rejected: repair means mutating a layout after assembly,
which makes the output depend on stage order and turns a rule into an algorithm. A designer who wants "at least two
loops" gets a placer change, not a post-hoc patch.

**Retry inside the pipeline.** Rejected: a pipeline is a one-way sequence with a fixed seed; retry needs a new seed and
a fresh pipeline. Putting a loop inside a stage would hide the attempt count and make stage timings meaningless.

**Retry in a separate wrapper type.** Rejected: two entry points (`DungeonGenerator` and
`RetryingDungeonGenerator`) forces every caller to know which one applies. One entry point with an attempt budget is
smaller and does the right thing when there are no constraints (exactly one attempt).

**Throw when constraints are exhausted.** Rejected: a dungeon that fails a design rule is still a dungeon, and the
caller may want to inspect it. Diagnostics plus `Succeeded == false` says everything an exception would, without
destroying the evidence.

## Decision

**Validation is a pipeline stage that only reports.** `ValidationStage` runs every `IDungeonValidator` and passes the
dungeon through unchanged. The default set is fixed and documented: bounds, spacing, connectivity, room count, required
roles, role uniqueness. Because the stage is part of every pipeline `DungeonGenerator` builds, a generator cannot return
an unvalidated dungeon. A validator never throws for a bad dungeon and never repairs one.

**Constraints are evaluated outside the pipeline, and they retry.** `IGenerationConstraint` answers one question —
`IsSatisfied(dungeon, out violation)` — and `DungeonGenerator.Generate` uses it to accept or reject an attempt:

```text
attempt 0: settings            ──▶ pipeline ──▶ dungeon ──▶ constraints ──▶ accept
attempt 1: settings.WithSeed(derive(seed, "retry.1")) ──▶ pipeline ──▶ ... ──▶ accept or next attempt
```

The attempt budget is `MaxAttempts` (8 by default) and applies only when constraints exist. Retries are deterministic:
the derived seeds are a pure function of the original seed and the attempt index, so the same configuration always
produces the same sequence of attempts.

**Failures are reported, never hidden.** Three distinct outcomes exist:

| Situation | Result |
|---|---|
| Pipeline failed validation | `Succeeded == false`, validator diagnostics, dungeon returned |
| A constraint rejected every attempt | `Succeeded == false`, `constraints.exhausted` plus the last violations |
| A constraint rejected some attempts, then one passed | `Succeeded == true`, `constraints.retried` info diagnostic |

**Validation failures are not retried.** A broken placer or a configuration that cannot fit the requested rooms will
fail the same way every time, and eight attempts would only make the failure eight times slower. Constraints describe
design preferences, which are satisfiable by a different layout; validation describes defects, which are not.

## Consequences

**Positive**

- The two mechanisms cannot be confused: one changes the outcome, the other describes it.
- `Succeeded` remains the single source of truth (ADR-0013), now covering design rules as well.
- Retry is deterministic and its cost is bounded and visible.

**Negative**

- Two vocabularies to learn, and the same rule may exist twice — `RequiredRolesValidator` and
  `RequiredRolesConstraint` both exist, deliberately, because one reports and one retries.
- Retry multiplies generation cost by up to `MaxAttempts` when constraints are tight.
- Constraints cannot adjust anything; they can only reject. "Adjust" from §5.1 step 8 is not implemented and is recorded
  as a limitation.

## Known limitations

- No adjustment strategy (for example, relaxing a size range) when constraints are exhausted.
- Retry budget is global, not per constraint.
- Constraint diagnostics from rejected attempts are discarded except for the final attempt, so a caller cannot see the
  full attempt history.
- `DungeonGenerator.Generate` rebuilds the pipeline per attempt, which is cheap but not free.

## Status

Accepted. Implemented in M5 (`Generation/Validation/`, `Generation/Constraints/`, `Stages/ValidationStage.cs`, and the
retry loop in `DungeonGenerator.Generate`).
