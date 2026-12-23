# ADR-0004: Target Framework Strategy

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Build and distribution |

## Context

The libraries must run in Unity (2022.3 LTS and Unity 6, whose API compatibility profile is .NET Standard 2.1) and in
modern .NET applications. Tests and benchmarks want a current, supported runtime.

## Problem

A single target framework cannot serve both constraints:

- Targeting `net10.0` makes the libraries unusable in Unity.
- Targeting only `netstandard2.1` is fine for libraries, but test projects and BenchmarkDotNet need a runnable,
  supported runtime, and `netstandard2.1` is not runnable on its own.

## Alternatives considered

1. **Everything on `net10.0`.** Modern and supported, but incompatible with Unity. Rejected.
2. **Libraries on `netstandard2.1`, tests on `net8.0`.** Works today, but .NET 8 is end-of-life (verified against the
   official release index: 8.0 = EOL, 10.0 = active LTS). Rejected as the primary target.
3. **Libraries on `netstandard2.1`, tests/benchmarks on `net10.0` (chosen).**
4. **Multi-targeting libraries** (`netstandard2.1;net10.0`). Rejected for 1.0: doubles build surface and API-difference
   risk for no current benefit; can be added later without breaking consumers.

## Decision

| Project kind | Target framework |
|---|---|
| Libraries (`Core`, `Generation`, `Serialization`) | `netstandard2.1` |
| Test projects, benchmarks | `net10.0` |

Supporting decisions:

- `global.json` pins SDK **10.0.405** with `rollForward: latestFeature`.
- SDK **8.0.428** is also installed and used by a dedicated CI job to prove the libraries build on an older toolchain.
- Because the libraries compile against `netstandard2.1` reference assemblies, use of .NET 10-only APIs is a compile
  error rather than a runtime surprise. That compiler check is the primary enforcement mechanism.
- A structural test asserts the built libraries actually report `.NETStandard,Version=v2.1`.

## Consequences

### Positive

- One artifact family usable by Unity and by .NET applications.
- Tests run on a supported LTS runtime.
- API drift toward modern-only APIs is caught at compile time.

### Negative

- Library code cannot use newer BCL APIs without a compatibility shim or a polyfill.
- Two SDKs must be maintained in the development environment.

## Known limitations

- `netstandard2.1` is a compatibility floor, not a guarantee of Unity compatibility; see ADR-0005.
- Multi-targeting may become necessary if consumers need modern-only APIs; that would require a new ADR.

## Status

Accepted.
