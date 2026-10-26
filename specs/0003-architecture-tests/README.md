# Architecture Tests

**Spec ID**: 0003
**Created**: 2026-10-25
**Status**: All phases approved — ready for implementation (`/spec:implement`)

## Overview

Make the Ports & Adapters style executable: every module declares a role (App, Driving adapter, Driven adapter), and architecture tests fail when the app does I/O (randomness and the clock included), when the app depends on an adapter, when a port lives outside the app, or when a driving adapter bypasses the app to reach a driven port. The five violations on `main` are fixed in the same change.

## Status Checklist

- [x] **Requirements** — `requirements.md` drafted (`/spec:requirements`)
- [x] **Requirements approved** — `.requirements-approved` (`/spec:approve requirements`)
- [x] **Design** — ADRs recorded in `docs/adr/`, listed in `.adr-list` (`/spec:design`)
- [x] **Design approved** — `.design-approved` (`/spec:approve design`)
- [x] **Tasks** — `tasks.md` drafted (`/spec:tasks`)
- [x] **Tasks approved** — `.tasks-approved` (`/spec:approve tasks`)
- [ ] **Implementation** — TDD implementation complete (`/spec:implement`)

## Artifacts

| Artifact | Location | State |
|---|---|---|
| Requirements | `specs/0003-architecture-tests/requirements.md` | Approved (v2) |
| Design (ADRs) | `docs/adr/0011`–`0013` (see `.adr-list`) | All three accepted |
| Tasks | `specs/0003-architecture-tests/tasks.md` | Approved (v2): 30 tasks, 6 phases |
