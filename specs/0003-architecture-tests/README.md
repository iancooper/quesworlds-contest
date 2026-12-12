# Architecture Tests

**Spec ID**: 0003
**Created**: 2026-10-25
**Status**: Implementation complete, apart from the manual browser check (one contest played in the browser)

## Overview

Make the Ports & Adapters style executable: every module declares a role (App, Driving adapter, Driven adapter), and architecture tests fail when the app does I/O (randomness and the clock included), when the app depends on an adapter, when a port lives outside the app, or when a driving adapter bypasses the app to reach a driven port. The five violations on `main` are fixed in the same change.

## Status Checklist

- [x] **Requirements** — `requirements.md` drafted (`/spec:requirements`)
- [x] **Requirements approved** — `.requirements-approved` (`/spec:approve requirements`)
- [x] **Design** — ADRs recorded in `docs/adr/`, listed in `.adr-list` (`/spec:design`)
- [x] **Design approved** — `.design-approved` (`/spec:approve design`)
- [x] **Tasks** — `tasks.md` drafted (`/spec:tasks`)
- [x] **Tasks approved** — `.tasks-approved` (`/spec:approve tasks`)
- [x] **Implementation** — TDD implementation complete (`/spec:implement`). Two human-only checks remain: playing one contest in the browser (task 4.9 validation and the last bullet of task 6.3). No automated run can do this, and it has not been done.

## Artifacts

| Artifact | Location | State |
|---|---|---|
| Requirements | `specs/0003-architecture-tests/requirements.md` | Approved (v2) |
| Design (ADRs) | `docs/adr/0011`–`0013` (see `.adr-list`) | All three accepted |
| Tasks | `specs/0003-architecture-tests/tasks.md` | Approved (v2): 30 tasks, 6 phases |

## Coupling after implementation

Recalculated from the `ProjectReference` entries in every `src/` csproj. Ce is the number of distinct solution modules a module references. Ca is the number of solution modules that reference it. I = Ce / (Ca + Ce). As in ADR-0012 and ADR-0013, Web and the stores are counted, and test projects are not.

| Module | Ce | Ca | I |
|---|---|---|---|
| Framing | 0 | 6 | 0.00 |
| Session | 0 | 5 | 0.00 |
| Resolution | 1 | 4 | 0.20 |
| Outcome | 2 | 2 | 0.50 |
| Contest | 4 | 1 | 0.80 |
| Randomness | 2 | 1 | 0.67 |
| InMemorySessionStore | 2 | 1 | 0.67 |
| SqliteSessionStore | 2 | 1 | 0.67 |
| Web | 8 | 0 | 1.00 |

Compared with ADR-0013 *Coupling* (measured after ADR-0012 and ADR-0013 together): Session (0, 5, 0.00), Resolution (1, 4, 0.20), Randomness (2, 1, 0.67) and Web (8, 0, 1.00) all match exactly. Compared with ADR-0012 *Coupling*: Framing (0, 6), Resolution, Outcome (2, 2, 0.50), Contest (4, 1, 0.80) and Web match. The two stores at Ce 2 and I 0.67, which ADR-0013 mentions, also match. Session stays at Ce 0.

Two entries in ADR-0012 differ from the table, and both are expected. Session Ca is 4 in ADR-0012 and 5 now, because ADR-0013 adds Randomness as a dependant, and ADR-0013 states 5. `DiceRoller` (Ce 1, Ca 1, I 0.50 in ADR-0012) no longer exists, because it became Randomness (Ce 2, Ca 1, I 0.67), also as ADR-0013 states.

No differences from what the ADRs predict for the final state.
