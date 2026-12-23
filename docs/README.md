# Documentation

| Document | Purpose |
|---|---|
| [`../DUNGEONFORGE_SPEC.md`](../DUNGEONFORGE_SPEC.md) | Authoritative product and architecture baseline |
| [`../OPENHANDS_INSTRUCTIONS.md`](../OPENHANDS_INSTRUCTIONS.md) | Engineering governance, authorization boundaries |
| [`architecture/overview.md`](architecture/overview.md) | Layering, data flow, invariants, deliberate simplifications |
| [`adr/README.md`](adr/README.md) | Architecture Decision Records index |
| [`guides/toolchain.md`](guides/toolchain.md) | Installed SDKs, commands, package versions |
| [`guides/unity-integration.md`](guides/unity-integration.md) | Unity adapter setup, coordinates, failure behaviour |
| [`guides/unity-verification.md`](guides/unity-verification.md) | Manual Unity Editor verification checklist |
| [`reports/v1.0.0-release-report.md`](reports/v1.0.0-release-report.md) | v1.0.0 completion report: evidence, limits, next steps |

## Documentation rules

- The specification is the source of truth; documentation must not contradict it.
- Consequential decisions get an ADR, not a comment.
- Claims are labelled: **Verified**, **Structurally validated**, **Assumed**, **Not tested**.
- Documentation for behaviour that does not exist yet must say so explicitly.
