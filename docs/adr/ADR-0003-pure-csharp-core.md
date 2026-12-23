# ADR-0003: Pure C# Engine-Independent Core

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Layering and dependencies |

## Context

DungeonForge targets both standalone .NET applications and Unity projects. Unity code cannot be unit-tested outside
the Editor without additional harnesses, and it cannot be reused by non-Unity consumers.

## Problem

If the core references `UnityEngine`, then:

- Tests require the Unity Editor (slow, licence-bound, not available in CI).
- The library cannot be used from console tools, servers, or other engines.
- Core logic becomes coupled to Unity's lifecycle, serialization, and object model.

## Alternatives considered

1. **Unity-first core** (core is a Unity package using `UnityEngine`). Rejected: destroys portability and testability.
2. **Conditional compilation** (`#if UNITY_2019_1_OR_NEWER`) inside the core. Rejected: makes the core's behaviour
   depend on the compilation environment, which conflicts with determinism and with test coverage parity.
3. **Engine-independent core plus a thin Unity adapter (chosen).** Unity concerns live only in adapter assemblies.

## Decision

`DungeonForge.Core`, `DungeonForge.Generation`, and `DungeonForge.Serialization` are pure C# targeting
`netstandard2.1`. They must not reference `UnityEngine`, `UnityEditor`, or any Unity assembly.

Unity concerns (MonoBehaviours, ScriptableObjects, Tilemaps, editor windows) live exclusively in
`DungeonForge.Unity.Runtime` and `DungeonForge.Unity.Editor`, which depend on the core and never the reverse.

The rule is enforced mechanically, not by convention:

- A test loads the built library assemblies and fails if any references a Unity assembly.
- A test scans core sources for Unity API usage and for ambient randomness.
- A dependency-boundary test fails if `Core` references `Generation`/`Serialization`, or if `Generation` references
  `Serialization`/Unity.

Additional constraints adopted to keep sources portable:

- `ImplicitUsings` is disabled, so sources do not depend on generated global usings.
- No global mutable state, no service locators, no generation singletons: collaborators (including the RNG) are
  injected explicitly.

## Consequences

### Positive

- The full test suite runs without Unity, in CI, in seconds.
- The core is reusable outside Unity.
- Layering violations fail the build instead of being discovered during review.

### Negative

- Adapters carry translation cost (converting logical/grid data into Unity types).
- Some convenience APIs available only in Unity cannot be used internally.

## Known limitations

- The guard detects references and textual API usage; it cannot prove semantic compatibility with Unity's compiler or
  IL2CPP. That requires an Editor run (see ADR-0005).

## Status

Accepted.
