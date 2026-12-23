# ADR-0005: Unity Compatibility Verification Strategy

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Quality assurance for Unity integration |

## Context

The development environment has no Unity Editor. Unity cannot be validated by `dotnet build`, and its compiler,
API compatibility profile, and IL2CPP backend differ from the .NET SDK.

## Problem

Without an Editor we risk claiming Unity compatibility we cannot demonstrate, and we risk shipping an integration
layer that fails on first import (missing asmdef references, editor-only code in player builds, unsupported
dependencies).

## Alternatives considered

1. **Install Unity Editor in the container.** Rejected: multi-gigabyte download, licence activation, and GUI/headless
   build requirements make it impractical and non-reproducible here.
2. **No verification until a human runs it.** Rejected: defects would accumulate silently.
3. **Layered verification (chosen):** mechanical checks now, Editor verification later, with explicit labelling.

## Decision

Unity compatibility is verified in layers, and every claim must be labelled as one of: **Verified**,
**Structurally validated**, **Assumed**, or **Not tested**.

Automated checks (run in CI, no Unity required):

1. **Engine-independence guards** — library assemblies must not reference Unity assemblies; core sources must not
   mention Unity APIs (ADR-0003).
2. **Assembly definition validation** — `.asmdef` files parse as JSON, declare `name` and `rootNamespace`, keep the
   editor assembly restricted to the `Editor` platform, and reference the runtime assembly.
3. **Package structure validation** — expected folders/assemblies exist; runtime assembly is not editor-only.
4. **Dependency validation** — no unverified runtime dependency may enter the Unity-facing assemblies (see ADR-0006).

Manual verification (required before any compatibility claim):

- Import the package into Unity 2022.3 LTS and Unity 6.
- Confirm compilation in Editor and in a player build.
- Confirm runtime generation and Tilemap conversion in a sample scene.
- Record Editor version, platform, and results in `docs/guides/unity-verification.md`.

## Consequences

### Positive

- Structural regressions (broken asmdefs, Unity leakage into core) fail CI immediately.
- The distinction between "structurally validated" and "verified" is explicit in all reporting.

### Negative

- Real compatibility feedback is delayed until a human runs the checklist.
- Some classes of defect (IL2CPP behaviour, Editor API changes) cannot be caught in CI.

## Known limitations

- **Unity runtime compatibility is currently NOT verified.** Only structural validation is available in this
  environment. This limitation must be repeated in any release documentation until an Editor run is recorded.

## Status

Accepted.
