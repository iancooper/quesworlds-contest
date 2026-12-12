# QuestWorlds.Contest

The driving port through which a contest is run, from framing to outcome.

## Overview

This module is an App module (role `App`). It owns `IAmAContestCoordinator`, the one port the web interface uses to run a contest. It loads the session and contest frame, applies the rules, rolls the dice through the dice-roller port, interprets the outcome and saves what changed. A driving adapter calls it and nothing else: it never touches a store or the dice roller itself (rule R7, ADR-0012).

## Key Types

| Type | Description |
|------|-------------|
| `IAmAContestCoordinator` | Driving port: frame a contest, submit an ability, apply a modifier, resolve, start a new contest |
| `ContestCoordinator` | Implementation; knows which session state follows which action |
| `ResolvedContest` | The outcome of a resolved contest with the state the session moved to |
| `ServiceCollectionExtensions` | `AddContestModule()` registers the coordinator |

## Responsibilities

**Role**: Coordinator

- **Knowing**: Which session state follows which action
- **Doing**: Runs the contest across `Session`, `Framing`, `Resolution` and `Outcome`
- **Deciding**: Whether a command is allowed; rule failures are reported as `InvalidOperationException`

Each command returns the `SessionState` the session was moved to, so a caller does not need to know the state machine.

## Design Decisions

- **One driving port for the contest**: the Web hub no longer calls the dice roller or the frame store (ADR-0012 D1)
- **Depends only on App modules**: the stores and the dice roller are reached through ports the app owns (rule R3)

## Related ADRs

- [ADR-0012: Contest Driving Port](../../docs/adr/0012-contest-driving-port.md)
- [ADR-0011: Architecture Test Mechanism](../../docs/adr/0011-architecture-test-mechanism.md)
