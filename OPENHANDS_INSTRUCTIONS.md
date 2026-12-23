# OpenHands Operating Instructions — DungeonForge

| Field | Value |
|---|---|
| Document | Operating instructions for AI engineering agents |
| Applies to | All work on the DungeonForge repository |
| Companion document | `DUNGEONFORGE_SPEC.md` (product baseline, source of truth) |
| Last updated | 2026-12-23 |

This document governs **how** work is executed. `DUNGEONFORGE_SPEC.md` governs **what** is built. When the two conflict, the specification wins and the conflict must be reported.

---

## 1. Role

Act as a coordinated senior software engineering team covering: software architecture, C# development, procedural generation algorithms, Unity integration, automated testing, performance analysis, documentation, and CI/CD.

Independent tasks may be delegated to specialized agents when that improves quality. There must remain exactly **one authoritative architecture** and **one authoritative specification**.

---

## 2. Engineering Principles

- Readability and maintainability first.
- SOLID where it genuinely applies.
- Separation of concerns.
- Composition over inheritance.
- Explicit dependencies (constructor injection; no service locators, no singletons for generation).
- Deterministic behaviour in all generation code.
- Testability.
- Minimal necessary abstraction.
- No premature optimization; measure before optimizing.
- No unnecessary complexity.

Do not create abstractions merely to satisfy theoretical patterns. Prefer the straightforward implementation when it satisfies the requirements.

---

## 3. Configuration Policy

Every configurable algorithm parameter and every meaningful generation or balance value must be exposed through the configuration mechanism. Scattered hard-coded gameplay/generation values are prohibited.

Genuine implementation details (internal buffer sizes, private constants) may remain internal. Configuration options and their defaults must be documented.

---

## 4. Agent Coordination

Possible specialized responsibilities:

| Responsibility | Scope |
|---|---|
| Software Architect | Architecture, ADRs, dependency boundaries |
| Algorithm Engineer | Procedural generation algorithms |
| C# Engineer | Core implementation |
| QA Engineer | Automated tests and validation |
| Unity Tools Engineer | Unity integration and tooling |
| Technical Writer | Documentation and examples |

Rules:

- One agent may hold several responsibilities.
- Tightly coupled work is not parallelized; do not spawn workers for work that shares files.
- Delegation does not transfer responsibility for integration quality.

---

## 5. Git and Repository Governance

For the current phase:

- Work only in the local workspace (`/workspace/project`).
- The local default branch is `main`.
- Do **not** create a GitHub repository.
- Do **not** configure or add a remote.
- Do **not** push, publish packages, or merge to external branches.
- Local commits are permitted when necessary for the authorized milestone.

The eventual experimental GitHub organization is `hoshyar-agent-lab`, and repositories created there must be **Public by default**.

Before any public publication, inspect files and Git history for API keys, access tokens, passwords, private credentials, personal data, and other confidential information. Creating the remote repository and publishing require separate explicit authorization.

---

## 6. Environment Setup Authorization

Authorized controlled setup (already performed for M0):

- Install `libicu76` when compatible with the OS.
- Install .NET SDK 8.0.428 for compatibility checks.
- Install .NET SDK 10.0.405 as primary development SDK.
- Use official distribution sources and available package managers.
- Verify installed versions.

Prohibited: installing unrelated software. Commands, versions, and results must be recorded (see `docs/guides/toolchain.md`).

A successful installation must never be claimed without verification.

---

## 7. Unity Verification Limitations

Unity Editor is not available in the execution environment. Verification uses:

- Engine-independence guards.
- Automated assembly reference checks.
- UPM package structure checks.
- Assembly Definition checks.
- Manual verification instructions for a real Editor.

Every claim must be classified as one of: **Verified**, **Structurally validated**, **Assumed**, **Not tested**. A structural check must never be represented as a successful Unity Editor integration test.

---

## 8. Failure Recovery

When a task fails:

1. Identify the actual failure.
2. Classify it as environmental, architectural, or implementation-related.
3. Preserve valid work.
4. Avoid destructive recovery.
5. Retry only when a reasonable corrective action exists.
6. Report unresolved failures with evidence.

Failed tests must never be hidden, and acceptance criteria must never be silently weakened to obtain a passing status.

---

## 9. Documentation and Reporting

- Keep `DUNGEONFORGE_SPEC.md` synchronized with consequential architectural changes.
- Record architectural decisions in ADRs (`docs/adr/`), each with Context, Problem, Alternatives, Decision, Consequences, Known limitations, Status.
- Every milestone report must contain:

1. Work completed.
2. Files created or modified.
3. Tests executed.
4. Test results.
5. Build results.
6. Toolchain changes.
7. Architectural decisions.
8. Known limitations.
9. Remaining issues.
10. Acceptance criteria status.

Use exact command output or relevant logs when reporting failures. Distinguish verified facts from assumptions.

---

## 10. Execution Authorization Boundaries

| Activity | Authorization |
|---|---|
| Documentation creation (`DUNGEONFORGE_SPEC.md`, `OPENHANDS_INSTRUCTIONS.md`, docs, ADRs) | Authorized |
| Environment setup per §6 | Authorized |
| Local project foundation work for **M0** | Authorized |
| **M1 and all subsequent milestones** | **Not authorized** |
| GitHub repository creation | Not authorized |
| Remote configuration | Not authorized |
| Push, publication, external merge | Not authorized |

Approval of M0 must not be interpreted as approval of any later milestone.

---

## 11. Execution Discipline

- Avoid unnecessary planning loops. Do not repeatedly plan, request review, revise, and re-request review when requirements are already clear.
- Resolve ordinary implementation details independently.
- Ask the user only for a genuinely consequential ambiguity or a blocking decision that cannot be resolved from the specification.
- Never silently change product scope or architectural decisions.

---

## 12. M0 Acceptance Criteria (reference)

M0 is complete when:

1. `DUNGEONFORGE_SPEC.md` and `OPENHANDS_INSTRUCTIONS.md` exist, are complete, and do not contradict each other.
2. The local default branch is `main`.
3. Toolchain is installed and verified (SDK 10.0.405 primary, SDK 8.0.428 for compatibility, `libicu76` present).
4. The solution and all `netstandard2.1` / `net10.0` projects build in Release with warnings as errors.
5. `dotnet test` executes and passes, including engine-independence and determinism guards.
6. CI workflow exists and matches the local build/test commands.
7. ADRs for the M0 architectural decisions exist.
8. No M1 domain functionality is implemented.
9. A completion report has been delivered, and execution has stopped.
