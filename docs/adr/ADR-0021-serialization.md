# ADR-0021: Versioned JSON with System.Text.Json

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Serialization (M6) |

## Context

`DUNGEONFORGE_SPEC.md` §12 requires versioned serialization with an explicit version-rejection policy, separate
responsibilities for configuration and generated output, and an abstraction boundary. §12.2 adds two hard constraints:
**a custom JSON parser or serializer must not be written from scratch**, and an unverified runtime dependency must not be
introduced into the Unity package. `System.Text.Json` is named as the candidate, with its Unity implications to be
evaluated.

The project targets `netstandard2.1` for the libraries and must run on Unity 2022.3 LTS and Unity 6.

## Problem

1. Which serializer, given the Unity constraint?
2. Reflection-based serialization or explicit read/write?
3. How is the version policy expressed, and what does a reader do with an unknown version?
4. How are values that JSON cannot hold exactly — a `ulong` seed — represented?

## Alternatives considered

**Hand-written JSON.** Forbidden by §12.2, and rightly so: escaping, number formats, and error reporting are exactly the
kind of code that looks simple and is not.

**Newtonsoft.Json.** The most Unity-friendly option (Unity ships `com.unity.nuget.newtonsoft-json`), but it would make the
library's serialization depend on a package the host may or may not have, and it encourages reflection-based binding that
breaks under IL2CPP stripping.

**`System.Text.Json` with reflection-based `JsonSerializer`.** Simple to write, but reflection-based converters are the
first thing to break under IL2CPP/AOT and trimming, and the schema would live in attributes scattered across the model
rather than in one readable place.

**`System.Text.Json` with source-generated contexts.** AOT-safe, and a reasonable future step, but it binds the wire
format to C# property names and makes it harder to keep the document schema separate from the domain model.

**Serializing the tile grid too.** Rejected: the grid is derived (ADR-0020). A file that stores both invites them to
disagree, and the grid can be regenerated from the dungeon in microseconds.

**Numbers for the seed.** Rejected: `ulong` exceeds the exactly-representable range of a JSON number in hosts that parse
as `double`, and a silently rounded seed is a silently different dungeon.

## Decision

**`System.Text.Json`, used at the low level: `Utf8JsonWriter` to write and `JsonDocument` to read.** No reflection, no
attribute-driven binding, no custom parser. The schema is written out in `DungeonJsonSerializer` in one place, which means
it can be reviewed against the documentation and cannot drift from it.

**Serialization lives in `DungeonForge.Serialization`, behind `IDungeonSerializer`.** Core and Generation keep zero
package dependencies. The Unity package can include or omit this assembly: a host that cannot take `System.Text.Json`
(IL2CPP constraints, version conflicts with another package) implements `IDungeonSerializer` over whatever it already
uses, and the core is unaffected. That is the §12.2 requirement — the *unverified* dependency never enters the core.

**Unity implications, evaluated rather than assumed.** `System.Text.Json` is not part of Unity's .NET Standard 2.1
profile; using it in Unity requires adding the NuGet package through NuGetForUnity or a plugin folder, and its
`netstandard2.0` build is what gets used. Because the library never calls it from Core or Generation, this cost is paid
only by projects that want JSON from this assembly. AOT safety is addressed by avoiding reflection entirely. **This is an
assessment, not a verified Unity build** — the manual Unity checklist in `docs/guides/unity-verification.md` still has to
be executed, and it includes a check for exactly this.

**Three documents, three format names.** `dungeonforge.settings`, `dungeonforge.dungeon`, and `dungeonforge.document`
(settings plus dungeon plus generator version). Configuration and output have separate lifetimes and separate files; the
combined document exists because "save the whole run" is a common need, not because the other two are redundant.

**Version policy: accept exactly `1.0`, reject everything else, ignore unknown properties.** A reader that sees
`"formatVersion": "2.0"` throws `DungeonSerializationException` naming both versions rather than guessing at
compatibility. Unknown *properties* are ignored, so adding a field is a forward-compatible change; removing or changing
one requires a version bump and is then refused. This is the §12.1 policy, stated in one place.

**Seeds are strings; identifiers and coordinates are numbers.** A `ulong` round-trips exactly as a string and loses
precision as a number. Room ids, coordinates, and ranges are small integers and stay readable.

**Connections must be listed in identifier order.** The builder assigns connection identifiers sequentially, so a file
whose connection ids are out of order cannot be reproduced exactly; the reader refuses it with a message that says so
instead of silently renumbering.

## Consequences

**Positive**

- No custom parser, no reflection, no dependency in Core or Generation.
- Round trips are exact, including `ulong.MaxValue` seeds and custom room roles.
- Output is deterministic and indented, so a saved dungeon diffs readably in version control.
- Every rejection names the offending property and value.

**Negative**

- The writer and reader are hand-written mappings: two places to update per schema change, and no compiler check that
  they agree (the round-trip tests are the check).
- `System.Text.Json` is a real dependency for anyone using this assembly on Unity, with the packaging cost described
  above.
- Indented output is larger than compact JSON; a game shipping many dungeons may want a compact option later.
- The tile grid is not serialized, so a host that needs the exact grid must rasterize after loading.

## Known limitations

- No schema validation against an external schema file, and no JSON Schema published.
- No migration from a hypothetical older version; `1.0` is the first version, and the policy is to reject rather than
  migrate.
- No compression, and no binary format.
- Large dungeons produce large files because every room and connection is written explicitly.

## Status

Accepted. Implemented in M6 (`DungeonForge.Serialization`), tested in `DungeonForge.Serialization.Tests` and in
`DungeonForge.Integration.Tests.RasterizationAndSerializationTests`.
