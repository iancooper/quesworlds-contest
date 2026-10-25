# Requirements

> **Note**: This document captures user requirements and needs. Technical design decisions and implementation details should be documented in an Architecture Decision Record (ADR) in `docs/adr/`.

**Linked Issue**: none yet

> **Revised (v2)** after review: the port and composition-root terms are now defined, AC6 and AC8 can be tested, the speed requirement has a number, and test projects are recognised by convention. One scope question, the home of the new driven adapters, is left open for the design. See *What changed and why* at the foot of this document.

## Problem Statement

As a **conference speaker presenting this repository as an example of modular architecture** I would like **the Ports & Adapters style to be enforced by the build**, so that **what the slides claim about the code is checked on every change, not just true on the day the slide was written**.

As a **contributor adding or changing a module** I would like **a failing test that names the rule I broke and where**, so that **I find out I've put I/O in the app, or wired one adapter to another, before review rather than in it**.

As a **reader learning the style from the code** I would like **every module to declare its role, and the rules for each role to be written down as executable tests**, so that **I can see which modules are the app, which are adapters, and which way the dependencies are allowed to point**.

The repository describes itself as a Ports & Adapters architecture, but nothing enforces that. The style holds only as long as every author remembers it, and it has already drifted. The violations found while drafting this document are listed under *Additional Context*.

## Proposed Solution

A suite of **architecture tests** runs with the rest of the test suite. It fails when the code departs from the Ports & Adapters style.

Every production module is classified into exactly one role:

- **App**: the hexagon. It holds the domain and use cases and does **no I/O**. All I/O, including randomness and the clock, lies behind a port.
- **Driving (primary) adapter**: does I/O on the outside and drives the app through the app's driving ports. `QuestWorlds.Web` is one, and it is also the composition root. Test projects are driving adapters too.
- **Driven (secondary) adapter**: the app drives it through a driven port the app declares. The I/O lives in the adapter, never in the app.

The tests check each module against the rules for its role. Today's violations are fixed in this change, so the suite goes in green with no exceptions list.

Current classification, to be confirmed in the design:

| Module | Role |
|---|---|
| `Framing` | App |
| `Resolution` | App |
| `Outcome` | App |
| `Session` | App |
| `Web` | Driving adapter and composition root |
| `InMemorySessionStore` | Driven adapter |
| `SqliteSessionStore` | Driven adapter |
| `DiceRoller` | Driven adapter |
| `*.Tests`, `SessionStore.ContractTests` | Driving adapters (test), recognised by name, not declared (see *Definitions*) |

## Requirements

### Definitions

These terms are part of the requirement, because the rules mean nothing without them. How a test detects each one is a design decision.

- **Production module:** a project under `src/`.
- **Test project:** a project under `tests/` whose name ends in `.Tests` or `.ContractTests`. A test project is recognised by that convention and does not declare a role.
- **Driving port:** a public interface declared in an App module and **implemented inside the app**, which an outside caller uses to drive it. Examples: `ISessionCoordinator`, `IContestResolver`, `IOutcomeInterpreter`.
- **Driven port:** a public interface declared in an App module, **consumed by the app** and **implemented outside the app**, by a Driven adapter. Examples: `IAmASessionStore`, `IAmAContestFrameStore`.
- **Composition root:** the code in a Driving adapter that registers modules and chooses implementations, and does nothing else. In `QuestWorlds.Web` that is `Program.cs` and `ServiceCollectionExtensions.cs`. Code that handles requests, such as hubs or pages, is not composition-root code, even if it is in those files. A driving adapter has at most one composition root.

A public interface in an App module that is neither a driving port nor a driven port by these definitions, for example one the app both declares and implements but nobody outside calls, is not a port, and no rule applies to it.

### Functional Requirements

**FR1: Every production module has a declared role**
Each production module is classified as App, Driving adapter or Driven adapter, and the classification is visible in the code. A production module with no role, or more than one role, fails the suite. Adding a module therefore means deciding its role. Test projects are not classified (see FR8).

**FR2: The app does no I/O**
No App module may use any API that reaches outside the process or depends on non-deterministic input. The rule is stated by category, and the design keeps the concrete list of banned types and namespaces for each category:
- the file system (files, directories, file-backed streams). Pure in-memory types such as `Stream` and `MemoryStream` are **not** banned.
- the network, including HTTP and sockets
- databases and data-access libraries
- the console, environment variables and process control
- web or hosting frameworks (ASP.NET Core, SignalR, hosting)
- **randomness**, both pseudo-random and cryptographic, including new GUIDs
- **the clock**: the current date or time, and timers

An App module that needs any of these gets it through a driven port.

The list for each category must be complete enough that every violation V1–V5 below, and every category in this list, has at least one banned type that it catches.

**FR3: The app depends only on the app**
An App module may reference other App modules and an explicit, short allow-list of packages with no I/O, such as dependency-injection abstractions. It must not reference any adapter module, or any package outside that allow-list.

**FR4: The app owns its driven ports**
Every driven port is declared in an App module. A port belongs to the module that owns the concept it serves, as `IAmASessionStore` belongs to `Session` and `IAmAContestFrameStore` to `Framing`. An adapter module never declares a port that the app drives.

**FR5: Driven adapters implement the app's ports and depend only on the app**
Each Driven adapter module implements at least one driven port declared in an App module. It may reference App modules and its own I/O packages. It must not reference another adapter module, driving or driven.

**FR6: Driving adapters drive the app only through driving ports**
A Driving adapter calls the app only through its driving ports, meaning the use-case interfaces the app exports. It must not call a driven port or a driven adapter directly. Only the app calls driven ports.

**FR7: Only the composition root knows the driven adapters**
A Driving adapter may name a Driven adapter, or a driven port, **only** in its composition root (see *Definitions*), and only to register it. `QuestWorlds.Web`'s choice of session store is the case in point. A reference anywhere else in the driving adapter is a violation, and so is putting request-handling code in the composition-root files to get round that.

**FR8: Test projects are driving adapters, and nothing references them**
Test projects are recognised by name (see *Definitions*), not by declaring a role. No production module may reference a test project. Test projects are driving adapters but are exempt from FR6 and FR7, because an adapter's own tests, such as the SQLite store tests or the store contract tests, have to drive that adapter directly. FR1–FR7 do not apply to test projects.

**FR9: Failures name the rule and the offender**
A failing architecture test names the rule broken and the type, member or reference that broke it, in terms a contributor can act on without reading the test's source.

**FR10: Today's violations are fixed**
Every violation listed under *Additional Context* is removed in this change, so the suite passes on the merged code without exceptions or suppressions. Behaviour seen by players and the GM does not change.

### Non-functional Requirements

- **Runs with the normal suite:** the architecture tests run under `dotnet test` on the solution, with no extra tool, step or service.
- **Fast:** the architecture test project completes in **under 5 seconds** on a developer machine, excluding build time.
- **Readable as documentation:** each rule is a separately named test whose name states the rule, following the repository's `When_…_should_…` naming. A reader can learn the style from the test list alone.
- **Hard to bypass quietly:** there is no attribute, comment or config switch that silences a rule for one type. Changing a rule means editing the rule's test, which shows up in review.
- **Deterministic:** the suite gives the same result on every machine and every run.

### Constraints and Assumptions

- **Assumption:** randomness and the clock count as I/O, as decided while drafting this document. Both are input from outside the program that a test cannot control, and that is why `DiceRoller` exists as a module.
- **Assumption:** in-memory storage is still a driven adapter. A role is declared by where the module sits in the hexagon, not inferred from whether it touches a disk.
- **Assumption:** the module boundary is the project (assembly), as it has been in every earlier spec.
- **Constraint:** the test framework stays xUnit, matching the existing test projects.
- **Constraint:** the fixes must keep the store contract tests and all existing behavioural tests passing, though a test may move or change where it currently drives a driven port it should not.
- **Constraint:** the repository supports a talk, so rules should be few and explainable on a slide rather than exhaustive.

### Out of Scope

- Enforcing rules **inside** a module, such as layering within `Web` or naming conventions for internal classes.
- Coupling or instability metrics (Ce/Ca/I) as tests. They stay as analysis in the documents.
- Checking Razor views, JavaScript or `wwwroot` assets.
- Reconnection of restored sessions (ADR-0009 D8), and any other new feature.
- Enforcing the rules on repositories other than this one.
- Changing what a player or GM sees.

## Acceptance Criteria

**AC1:** A test fails if a production module has no declared role or more than one.
**AC2:** A test fails if an App module uses an API from any category listed in FR2. The categories covered include file system, network, database, console/environment/process, web/hosting framework, randomness (including `Random`, `RandomNumberGenerator` and `Guid.NewGuid`) and clock (current date/time).
**AC3:** A test fails if an App module references an adapter module, or a package outside the App allow-list.
**AC4:** A test fails if an adapter module declares a port that an App module consumes, or if a driven port is declared anywhere other than an App module.
**AC5:** A test fails if a Driven adapter implements no App-declared port, or references another adapter module.
**AC6:** A test fails if any type in a Driving adapter, other than its composition-root types as defined in *Definitions*, uses a driven port or a driven adapter's type. A test also fails if a Driving adapter has more than one composition root.
**AC7:** A test fails if a production module references a test project.
**AC8:** Each rule is shown to bite. For every rule in AC1–AC7 there is a permanent test that runs the rule against a deliberately non-conforming fixture. The test asserts both that the rule reports a violation and that the report names the offending type, member or reference (FR9). These tests run in the normal suite, so a rule that silently stops detecting anything fails the build.
**AC9:** The following hold on the merged code:
- `ContestResolver` has no random-rolling overload.
- `Session` gets session ids through a driven port declared in `Session`.
- The dice-roller port is declared in an App module and called only by the app.
- `ContestHub` no longer calls `IAmAContestFrameStore`, `IDiceRoller` or any other driven port directly. It drives the contest through a driving port.
- Every driven port has at least one implementation in a Driven adapter, and the composition root registers it.
**AC10:** `dotnet test` on the solution is green. That includes the new architecture tests and every pre-existing test, moved or changed only as FR10 allows.
**AC11:** The README's *Design* section shows each module's role and points to the architecture tests as the definitive statement of the rules.

**Definition of done:** AC1–AC11 met, the ADR(s) accepted, tasks approved and completed TDD-style, and the README updated.

## Additional Context

### Violations found while drafting

These were found by reading the code on `main` at `f31f724`. The design may find more, and FR10 covers those too.

| # | Where | Rule | What |
|---|---|---|---|
| V1 | `Resolution/ContestResolver.cs` `Resolve(ContestFrame)` | FR2 | Calls `Random.Shared`. No production code calls this overload; `ContestHub` uses `IDiceRoller`. |
| V2 | `Session/SessionIdGenerator.cs` | FR2 | Calls `RandomNumberGenerator.Fill` inside the app. |
| V3 | `DiceRoller/IDiceRoller.cs` | FR4 | The driven port is declared in the adapter, not in the app. |
| V4 | `Web/Hubs/ContestHub.cs` | FR6 | The driving adapter calls `IDiceRoller` itself and then passes the rolls to `IContestResolver`, so the app never drives the dice roller. |
| V5 | `Web/Hubs/ContestHub.cs` | FR6 | The driving adapter calls `IAmAContestFrameStore` directly to load and save frames, bypassing the app. |

V4 and V5 are the significant ones. Together they show that `ContestHub` is orchestrating the contest use case (load frame, roll, resolve, interpret, save) that belongs in the app. Fixing them means the app exports a driving port for running a contest and the hub calls that. Most of this change's work will be there.

### Open question for the design

**Where do the new driven adapters live?** AC9 creates driven ports for session ids and, through the dice-roller port moving into the app, for randomness in contests. Each needs an implementation in a Driven adapter. `QuestWorlds.Web` cannot host it, because that would give it two roles, which FR1 forbids. Two options:
- **Widen `DiceRoller` into a randomness adapter** that implements both the dice port and the session-id port. This gives no new module, but the module's name stops describing it.
- **Add a module** (e.g. `QuestWorlds.SessionIdGenerator`) alongside `DiceRoller`, which adds one module and one reference from `Web`.

The requirements accept either. The ADR decides, and records the consequences for the module table and coupling figures.

### Prior art in this repository

- ADR-0007 and ADR-0010 already settled that a port belongs to the module that owns the type it serves. FR4 makes that rule executable.
- `QuestWorlds.SessionStore.ContractTests` already checks behaviour shared by the driven adapters. The architecture tests check structure, and the two complement each other.

## What changed and why

**v2**, after `/spec:review requirements`:

| Change | Why |
|---|---|
| Added *Definitions*: production module, test project, driving port, driven port, composition root | FR4, FR6, FR7 and AC4–AC6 depended on terms the document never defined, so no test could check them. |
| FR7 and AC6 tied to a defined composition root (`Program.cs`, `ServiceCollectionExtensions.cs`), at most one per driving adapter, with request handling excluded | Without a limit, any code could be called "composition" and so dodge FR6. |
| AC8 now requires a permanent negative-fixture test for each rule | "Kept or recorded as the design decides" was not a pass/fail condition. A rule that silently stops detecting anything now fails the build. |
| The "Fast" requirement is now "under 5 seconds, excluding build" | "A few seconds" could not be measured. |
| FR2 is stated by category. The design keeps the concrete list, and `Stream` and `MemoryStream` are explicitly allowed | "Streams bound to files or devices" cannot be checked by inspecting types. |
| FR1 applies to production modules only. FR8 recognises test projects by name and exempts them from FR1–FR7 | v1's role table classified test projects, but FR1 spoke only of production modules. |
| AC9 says where the id port is declared and requires every driven port to have a registered adapter | It makes explicit what "through a driven port" commits to. |
| Added *Open question for the design* about where the new driven adapters live | Giving `Web` a driven role would break FR1, so the change may add a module. That is a design choice, so it is recorded rather than decided here. |

There is still no linked issue. One can be opened from the problem statement if traceability to GitHub is wanted.
