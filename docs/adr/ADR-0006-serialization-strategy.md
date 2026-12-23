# ADR-0006: Serialization Strategy

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Persistence of configuration and generated output |

## Context

DungeonForge must persist generation configuration and generated dungeon output in a versioned format. The
specification forbids writing a JSON parser/serializer from scratch and requires the decision to be recorded with its
trade-offs.

Two different concerns exist and must not be conflated: **configuration** (input, authored by humans or tools) and
**generated output** (derived, potentially large).

## Problem

Unity cannot restore NuGet packages. A dependency chosen for .NET convenience becomes a packaging problem in Unity:
the assembly must be shipped inside the package, may conflict with a version already present in the host project, and
must survive IL2CPP.

## Alternatives considered

1. **`System.Text.Json` everywhere.** Fast, familiar, in-box for .NET. In Unity it must be shipped as a DLL
   (assembly-conflict risk) and has reflection/AOT considerations under IL2CPP.
2. **`Newtonsoft.Json`.** Ubiquitous in Unity, but an external dependency with its own conflict profile and a heavier
   AOT story.
3. **Custom hand-written serializer.** Rejected by the specification (and by good sense): it is a large, security-
   sensitive surface with no product differentiation.
4. **Abstraction over `System.Text.Json`, confined to the serialization layer (chosen).**

## Decision

- Serialization lives only in `DungeonForge.Serialization`. Domain types do not reference any serializer.
- The wire format is JSON with an explicit schema version; deserialization rejects unknown major versions and reports
  a structured diagnostic rather than throwing raw exceptions at callers.
- `System.Text.Json` is the implementation for .NET tooling. It is referenced **only** by
  `DungeonForge.Serialization`, never by `Core` or `Generation`.
- Configuration and output have separate serializers and separate version fields.
- The Unity package must not take a dependency on `System.Text.Json` until that dependency is verified inside a real
  Editor (ADR-0005). If verification fails, the Unity adapter may instead emit/consume the same JSON through a
  pluggable serializer interface, or ship a vetted copy of the assembly.

## Consequences

### Positive

- One well-tested serializer for .NET; no bespoke parser.
- Domain stays serializer-agnostic and testable.
- The Unity packaging risk is isolated to a single assembly and explicitly deferred rather than guessed.

### Negative

- An extra abstraction boundary (small, but real).
- Unity consumers may need an adapter-specific path until the dependency is verified.

## Known limitations

- The concrete `System.Text.Json` version and its Unity viability are **not yet verified**; verification is scheduled
  for M6 (implementation) and M7 (Unity packaging).
- No migration tooling between schema versions exists yet; only rejection and version reporting are planned for 1.0.

## Status

Accepted.
