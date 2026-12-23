# ADR-0007: Deterministic Random Number Generation

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation infrastructure |

## Context

Reproducibility is a core product requirement: the same seed, configuration, and generator version must produce the
same dungeon. Reproducibility underpins regression testing, bug reports, sharing seeds between players, and reliable
benchmarks.

## Problem

Common randomness sources are unsuitable:

- `System.Random`'s algorithm is not contractually stable across .NET versions and platforms; its sequence can change.
- `UnityEngine.Random` is global mutable state, unavailable outside Unity, and unsuitable for parallel or nested use.
- Any static/ambient RNG makes results depend on call order across unrelated code.

Additionally, if a single RNG stream is shared by all pipeline stages, then reordering, adding, or removing a stage
changes every downstream draw, so "same seed" no longer means "same dungeon".

## Alternatives considered

1. **`System.Random` behind an interface.** Minimal work, but the sequence guarantee is missing; rejected.
2. **A single shared RNG stream passed to all stages.** Simple, but fragile against pipeline changes (see above).
3. **Explicit RNG abstraction with per-stage derived seeds (chosen).**
4. **Cryptographic RNG.** Unnecessary cost, no benefit for content generation.

## Decision

- An `IRandomSource` abstraction in the core; all generation code takes it as an explicit dependency. No ambient,
  static, or global RNG.
- The implementation is a small, fully specified, self-contained PRNG (PCG32-style) with a documented algorithm, so
  results are stable across runtimes. The algorithm is part of the compatibility surface.
- Seeds are derived deterministically: each pipeline stage receives a stream seeded from
  `derive(masterSeed, stageId)`. Stage results therefore do not depend on execution order or on which other stages ran.
- A **generator version** identifier is recorded on every result so output changes can be detected.
- Ambient randomness (`System.Random`, `Guid.NewGuid`, `UnityEngine.Random`) is banned in core sources and enforced by
  an automated source scan.

## Consequences

### Positive

- Reproducibility survives pipeline edits: unchanged stages keep their streams.
- No hidden state; tests can construct any RNG they need.
- Determinism can be asserted across processes, not just within one.

### Negative

- Slightly more plumbing (each stage receives its stream).
- The PRNG algorithm becomes frozen; changing it requires a generator version bump.

## Known limitations

- Bitwise reproducibility is guaranteed for the same library build on supported runtimes. Floating-point-heavy
  algorithms added later may differ across platforms; such cases must be documented when introduced.
- Cross-version reproducibility is not guaranteed by design; the generator version is the detection mechanism.

## Status

Accepted.
