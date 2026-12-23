# ADR-0023: Compiling the Unity Adapter Against a Stub API Surface

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Verification tier for the Unity integration layer (amends ADR-0005) |

## Context

ADR-0005 established three verification tiers for Unity: structural checks in CI, manual Editor verification, and no
claim without the latter. M7 added real adapter code — `MonoBehaviour` components, a `ScriptableObject`, a
`Tilemap` painter, and an `EditorWindow` — that ADR-0005's structural checks do not touch. Structural checks prove the
`.asmdef` files are well formed; they say nothing about whether the adapter compiles, whether it paints the right
cells, or whether it logs the right error.

The environment still has no Unity Editor.

## Problem

How do we get evidence about adapter code without an Editor, without pretending that evidence proves Unity
compatibility?

## Alternatives considered

1. **Leave the adapter untested.** Cheapest, but it means the most engine-coupled code in the repository — the code most
   likely to break — is the only code with no automated verification.
2. **Install Unity in CI.** Rejected in ADR-0005 and still rejected: licence activation, multi-gigabyte images, and
   headless GPU/Editor requirements.
3. **Compile the adapter sources against a hand-written stub of the Unity API surface, and test behaviour against it
   (chosen).** A test project includes `src/DungeonForge.Unity.*/**/*.cs` and provides minimal `UnityEngine` /
   `UnityEditor` stand-ins. The adapter's logic — settings mapping, generation, error logging, tile mapping, spawn
   placement, window preview — becomes executable and assertable.

## Decision

`tests/DungeonForge.Unity.Compatibility.Tests` compiles the Unity adapter sources against stubs and runs behavioural
tests against them. The results are labelled **compiled and behaviourally tested against a stub of the Unity API**, never
**verified in Unity**.

Rules for the stub:

- Stubs model the documented contract of each member the adapter uses, not Unity's implementation: a `Tilemap` records
  `SetTile` calls, `Object.Instantiate` records the instance, position, and parent, `Debug` records messages.
- A stub exists only because the adapter calls that member. Adding a Unity API to the adapter without adding a stub
  breaks the build, which is the intended signal.
- Stubs live in the test assembly only. No stub type is ever referenced by `src/`.
- Behaviour that depends on Unity internals — serialization of inspector fields, lifecycle message order, `Tilemap`
  rendering, asset import — is explicitly out of scope and stays on the manual checklist.

## Advantages

- Adapter logic is verified in CI: the painter maps kinds to assets, the spawner places prefabs at room centres, the
  behaviour fails loudly without a settings asset, the window's preview is deterministic.
- The compiler proves the adapter's API usage is consistent across the whole surface it touches.
- Writing the tests found two real defects: `DungeonGeneratorBehaviour.Generate()` returned `false` without logging when
  no settings asset was assigned, and the cellular-automata placer regularly failed to reach its room count in tight
  bounds. Both are fixed.

## Disadvantages

- The stub can drift from Unity: a member may be stubbed with a signature Unity does not have, or with different
  semantics. Nothing here detects that.
- The stubs are test-only code that must be maintained alongside the adapter.
- It creates a temptation to treat "green in CI" as "works in Unity". The labelling rule exists to prevent that.

## Consequences

- ADR-0005's tier list gains a tier between structural validation and manual verification. The manual checklist remains
  mandatory before any compatibility claim, and it now includes adapter-specific steps.
- Any new Unity API usage requires a matching stub, keeping the stub surface equal to the adapter's real surface.
- `DungeonForge.Unity.Runtime` and `.Editor` are still outside the .NET solution; the test project includes their
  sources instead of referencing their assemblies, because they cannot be built outside Unity.

## Known limitations

- The stubs are not Unity. Signature or semantic drift between a stub and the real API is invisible here, and only the
  manual checklist catches it.
- Lifecycle behaviour (`Awake`, `Start`, `OnValidate`, `Reset`, editor serialization, undo) is not exercised. The adapter
  keeps those methods trivial for that reason.
- IL2CPP-specific concerns — AOT compilation of generic instantiation, reflection stripping — remain untested. The
  adapter avoids reflection and generics beyond `ScriptableObject.CreateInstance<T>`, which Unity supports.
- The test project duplicates the adapter sources into a different assembly. An assembly-level mistake (a missing
  `.asmdef` reference) would not surface here; that is what `UnityPackageStructureTests` covers.

## Status

Accepted. Implemented in M7.
