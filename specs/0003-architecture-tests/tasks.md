# Implementation Tasks

**Spec**: 0003-architecture-tests
**Requirements**: [requirements.md](requirements.md), approved (v2)
**Design**: ADRs [0011](../../docs/adr/0011-architecture-test-mechanism.md), [0012](../../docs/adr/0012-contest-driving-port.md) and [0013](../../docs/adr/0013-randomness-driven-adapters.md), all Accepted

---

## Read this before starting

**Every commit is green.** The architecture rules fail on today's code, exactly on V1–V5, and that is the point. But a red test is never *committed*. Each IL rule (R2, R4, R5, R7) arrives in two halves:

1. **Its fixture tests come first (Phase 3).** They prove the rule detects a deliberately bad fixture. They are green the moment the rule works, whatever state the real code is in.
2. **Its real-solution test is a TEST + IMPLEMENT task of its own in Phases 4–5, and the implementation is the fix.** `/tdd:test-first` writes it, you review it, and it runs red on exactly the expected violation. Then the fix makes it green, and both are committed together: R4 and R5 in 4.1, R7 in 4.9, R2 in 5.3.

The project-file rules (R1, R3, R6, R8) pass on today's code, so their real-solution tests land with the rule.

**Tidy First.** Structural tasks (renames, moves, rewiring) are marked *(structural)*. They are checked by existing tests passing unchanged, get no new tests, and are committed alone. Behavioural tasks use `/tdd:test-first`.

**The command is `/tdd:test-first`.** Older skills and instruction files call it `/test-first`, which is the wrong name. That includes `.agent_instructions/testing.md` and the `/spec:tasks` template this list was generated from. Every TEST + IMPLEMENT task below uses the correct name. The approval gate is the same: the command stops after writing the test, and waits for review in the IDE.

**Tests use exports only.** As in spec 0002, a test exercises what an assembly exports, never internals, and never through `InternalsVisibleTo`. In the architecture test project, the rules and model are the project's own types, so its tests use them directly.

**What players see does not change (FR10).** The `Web.Tests` SignalR tests are the evidence. The only `Web.Tests` edits allowed are the ones named in tasks 4.1, 4.9 and 5.3. Task 6.3 checks this.

**Checkable at any point**:
- `QuestWorlds.Session.csproj` and `QuestWorlds.Framing.csproj` have **zero** `ProjectReference` elements.
- No App module's `.csproj` gains a package other than `Microsoft.Extensions.DependencyInjection.Abstractions`.

---

## Phase 1: Scaffold (structural)

- [x] **1.1 Add the architecture test project** *(structural)*
  - Create `tests/QuestWorlds.Architecture.Tests`: `net9.0`, xUnit 2.9.2 matching the other test projects, and `Mono.Cecil` 0.11.x pinned (ADR-0011 *Technology Choices*)
  - Add a `ProjectReference` to **every** `src/` project, so each assembly is copied to the test's output (ADR-0011 D2)
  - Add it to `QuestWorlds.slnx`
  - **Validated by**: the solution builds, and `dotnet test` runs the new project with zero tests
  - **Commit**: structural only

- [x] **1.2 Declare each production module's role** *(structural)*
  - Add `<QuestWorldsModuleRole>` to each `src/*.csproj` (ADR-0011 D1):
    - `App`: Framing, Resolution, Outcome, Session
    - `DrivingAdapter`: Web
    - `DrivenAdapter`: InMemorySessionStore, SqliteSessionStore, DiceRoller
  - Literal in each project file. **No** `Directory.Build.props` (ADR-0011 D1)
  - **Validated by**: the solution builds and every existing test passes. Nothing reads the property yet.
  - **Commit**: structural only

---

## Phase 2: Model and project-file rules (behaviour, all green on today's code)

- [x] **2.1 TEST + IMPLEMENT: the solution model finds every production module, with its role and references**
  - **USE COMMAND**: `/tdd:test-first when loading the solution should find every production module with its role and references`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Model`
  - Test file: `When_loading_the_solution_should_find_every_production_module_with_its_role_and_references.cs`
  - Test should verify:
    - Walking up to `QuestWorlds.slnx` and scanning `src/*/*.csproj` finds **exactly** this set, asserted by name: Framing, Resolution, Outcome, Session, Web, InMemorySessionStore, SqliteSessionStore, DiceRoller. Test projects are **not** found. The set is exact, not "at least", so that a stray project being picked up fails the test. Tasks 4.2 and 5.1 update the set.
    - `QuestWorlds.Session` has role `App`, no project references, and the one package `Microsoft.Extensions.DependencyInjection.Abstractions`
    - `QuestWorlds.Web` has role `DrivingAdapter`, SDK `Microsoft.NET.Sdk.Web`, and project references that include both stores
    - Each module's types are loaded from its assembly. `QuestWorlds.Session` contains `SessionCoordinator`.
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - `SolutionLoader`, the only I/O in the project. It finds the repo root, reads `.csproj` XML with `System.Xml.Linq`, and opens assemblies from `AppContext.BaseDirectory` with Mono.Cecil (ADR-0011 D2, D3).
    - `Solution` and `Module` information holders: name, role, SDK, project references, package references, framework references, types
    - Loaded once per run via a `Lazy<Solution>`. `ModuleDefinition`s disposed at the end of the run (ADR-0011 *Risks*).
    - A `SolutionBuilder` test data builder for fixture models (ADR-0011 D8), introduced here with the model it builds

- [x] **2.2 TEST + IMPLEMENT: R1, every production module declares exactly one role**
  - **USE COMMAND**: `/tdd:test-first when a module has no single valid role should report it by name`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test files:
    - `When_a_module_has_no_single_valid_role_should_report_it_by_name.cs` (fixtures)
    - `When_checking_the_solution_every_module_should_declare_exactly_one_role.cs` (real solution)
  - Test should verify:
    - Fixture modules with **no** role, **two** roles, and an **unknown** value (`Adapter`) each produce one violation naming the module and what is wrong
    - A module whose assembly is missing from the test output produces a violation telling the author to add a `ProjectReference` to `QuestWorlds.Architecture.Tests`
    - The message starts `R1 Every production module declares exactly one role` and ends with the rule's remedy (ADR-0011 D7)
    - The real solution has no violations
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Add an R1 rule over `Solution` that returns `Violation`s, and a `Violation` that formats itself (ADR-0011 D7)
    - Sort violations so the output is deterministic
    - Add a shared assertion that fails with every violation's message, not just a count. It is reused by every later rule.

- [x] **2.3 TEST + IMPLEMENT: R8, nothing references a test project**
  - **USE COMMAND**: `/tdd:test-first when a production module references a test project should report the reference`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test files:
    - `When_a_production_module_references_a_test_project_should_report_the_reference.cs`
    - `When_checking_the_solution_no_production_module_should_reference_a_test_project.cs`
  - Test should verify:
    - A fixture App module referencing `tests/Foo.Tests/Foo.Tests.csproj` produces a violation naming both projects
    - A reference to a project ending `.ContractTests` is caught too (ADR-0011 D2 convention)
    - The real solution has no violations
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Recognise test projects by location (`tests/`) or name suffix (`.Tests`, `.ContractTests`)

- [x] **2.4 TEST + IMPLEMENT: R3, the app depends only on the app**
  - **USE COMMAND**: `/tdd:test-first when an app module references anything but app modules and allowed packages should report each reference`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test files:
    - `When_an_app_module_references_anything_but_app_modules_and_allowed_packages_should_report_each_reference.cs`
    - `When_checking_the_solution_the_app_should_depend_only_on_the_app.cs`
  - Test should verify. A fixture App module produces one violation for each of these:
    - a project reference to a Driven adapter
    - a project reference to a Driving adapter
    - a package not on the allow-list (`Microsoft.Data.Sqlite`)
    - any `FrameworkReference`
    - SDK `Microsoft.NET.Sdk.Web`

    And:
    - A fixture App module referencing another App module and `Microsoft.Extensions.DependencyInjection.Abstractions` produces **no** violation
    - The real solution has no violations
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Keep the allow-list as data, in one place, beside the rule. Changing it is an edit to the architecture tests, which shows in review (ADR-0011 *Negative*).

- [ ] **2.5 TEST + IMPLEMENT: R6, driven adapters depend only on the app**
  - **USE COMMAND**: `/tdd:test-first when a driven adapter references another adapter should report the reference`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test files:
    - `When_a_driven_adapter_references_another_adapter_should_report_the_reference.cs`
    - `When_checking_the_solution_driven_adapters_should_depend_only_on_the_app.cs`
  - Test should verify:
    - A fixture Driven adapter referencing another Driven adapter produces a violation, and so does one referencing a Driving adapter
    - A fixture Driven adapter referencing App modules and an I/O package (`Microsoft.Data.Sqlite`) produces **no** violation. Packages are not restricted for adapters.
    - The real solution has no violations
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

---

## Phase 3: The IL scanner and the IL rules, proven on fixtures (behaviour)

Fixtures live under `QuestWorlds.Architecture.Tests.Fixtures.<Rule>` in the test assembly. Real-solution tests for R2, R4, R5 and R7 are **not** written in this phase. They ride with their fixes in Phases 4–5.

- [ ] **3.1 TEST + IMPLEMENT: a type's uses are found in signatures and IL, and named for the member the author wrote**
  - **USE COMMAND**: `/tdd:test-first when scanning a type should report each use against the member that made it`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Model`
  - Test file: `When_scanning_a_type_should_report_each_use_against_the_member_that_made_it.cs`
  - Test should verify. A fixture uses `System.Random`:
    - in a field type
    - in a method parameter
    - as a base type of a nested class
    - as a generic argument (`List<Random>`)
    - in a custom attribute argument (`typeof(Random)`)
    - in a method body (`Random.Shared.Next`)

    Each use is reported with its source member. Compiler-generated code is reported against the author's member:
    - inside an `async` method → that method's name, not `MoveNext`
    - inside a lambda → the enclosing method
    - inside a local function → the enclosing method
    - inside an iterator → the iterator method

    Property accessors print as properties: `Random.Shared`, not `get_Shared`.
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - `TypeUses` walks nested and compiler-generated types, and every IL operand (`call`, `callvirt`, `newobj`, `ldfld`, `ldsfld`, `ldftn`, `ldtoken` and so on) (ADR-0011 D3)
    - It maps `<Name>d__N`, `<Name>b__N_M` and `<Name>g__Local|N_M` back to `Name`

- [ ] **3.2 TEST + IMPLEMENT: R2 reports an app type that uses a banned API, naming its category**
  - **USE COMMAND**: `/tdd:test-first when an app type uses a banned api should report the member and its category`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test file: `When_an_app_type_uses_a_banned_api_should_report_the_member_and_its_category.cs`
  - Test should verify. A `[Theory]` with one fixture per FR2 category (ADR-0011 D6), each producing a violation that names the fixture member, the API and the category:
    - file system: `File.ReadAllText`
    - network: `HttpClient`
    - database: `System.Data.IDbConnection`
    - console/environment/process: `Environment.GetEnvironmentVariable`
    - web/hosting: `Microsoft.Extensions.Hosting.IHost`
    - randomness: `Random.Shared`, `RandomNumberGenerator.Fill`, `Guid.NewGuid`
    - clock: `DateTime.UtcNow`, `Task.Delay`

    And:
    - The same fixture types in a **Driven adapter** module produce no violation. R2 applies to the app only.
    - The message matches ADR-0011 D7's shape, including the remedy line
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Put `BannedApis` in one file, entries grouped by category: type, namespace prefix, or single member (ADR-0011 D6)

- [ ] **3.3 TEST + IMPLEMENT: R2 allows in-memory and value uses of the same types it bans members of**
  - **USE COMMAND**: `/tdd:test-first when an app type uses only allowed apis should report nothing`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test file: `When_an_app_type_uses_only_allowed_apis_should_report_nothing.cs`
  - Test should verify that a fixture App type using each of these produces no violation (ADR-0011 D6 *Explicitly allowed*):
    - `MemoryStream`, and `StreamReader` over a stream
    - `Guid` as a value and `Guid.Parse`
    - `DateTime` as a value, and `TimeSpan`
    - `TimeProvider` as a constructor parameter
    - a `record` (its generated `GetHashCode`)
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

- [ ] **3.4 TEST + IMPLEMENT: R4, driven adapters declare no ports**
  - **USE COMMAND**: `/tdd:test-first when a driven adapter declares a public interface should report the interface`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test file: `When_a_driven_adapter_declares_a_public_interface_should_report_the_interface.cs`
  - Test should verify:
    - A fixture Driven adapter declaring a public interface produces a violation naming it
    - An **internal** interface in a Driven adapter produces no violation
    - A public interface in a **Driving** adapter (like `IContestHubClient`) produces no violation
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

- [ ] **3.5 TEST + IMPLEMENT: R5, driven adapters implement the app's driven ports, and every driven port has one**
  - **USE COMMAND**: `/tdd:test-first when a driven adapter implements no driven port or a driven port has no adapter should report it`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test file: `When_a_driven_adapter_implements_no_driven_port_or_a_driven_port_has_no_adapter_should_report_it.cs`
  - Test should verify:
    - An App interface implemented by an App type is classified as a **driving** port. An App interface that no App type implements is classified as a **driven** port (ADR-0011 D4).
    - A fixture Driven adapter implementing nothing from the app produces a violation naming the adapter
    - A fixture Driven adapter implementing only a **driving** port also produces a violation. That is not what a driven adapter is for.
    - A driven port with no implementation in any Driven adapter produces a violation naming the port
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Put the driving and driven classification on the model, in one place, for R5 and R7 to share (ADR-0011 D4)

- [ ] **3.6 TEST + IMPLEMENT: R7, driving adapters reach the app only through driving ports**
  - **USE COMMAND**: `/tdd:test-first when driving adapter code bypasses the app should report the type and what it used`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test file: `When_driving_adapter_code_bypasses_the_app_should_report_the_type_and_what_it_used.cs`
  - Test should verify. A fixture Driving adapter produces a violation for each of these:
    - a non-composition-root type using a driven port
    - a non-composition-root type using a Driven adapter's type
    - a non-composition-root type using `IServiceCollection`
    - a lambda **inside** the composition root whose signature uses a driven port. This is the minimal-API loophole, and ADR-0011 D5 says R7 is stricter than FR7 here.

    And it produces no violation for:
    - the composition root calling a Driven adapter's `Add…()` registration
    - a non-composition-root type using a driving port and app value types
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Name the composition root in the rule, by type, per Driving adapter: `Program` and `QuestWorlds.Web.ServiceCollectionExtensions`, plus their compiler-generated nested types (ADR-0011 D4)

---

## Phase 4: ADR-0012, the contest driving port

- [ ] **4.1 TEST + IMPLEMENT: driven adapters declare no ports and implement the app's driven ports (real solution)**
  - **USE COMMAND**: `/tdd:test-first when checking the solution driven adapters should declare no ports and implement the apps driven ports`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test files:
    - `When_checking_the_solution_driven_adapters_should_declare_no_ports.cs` (R4)
    - `When_checking_the_solution_driven_adapters_should_implement_the_apps_driven_ports.cs` (R5)
  - Test should verify:
    - R4 reports no violations for the real solution. **Red first**, on `QuestWorlds.DiceRoller.IDiceRoller` (V3).
    - R5 reports no violations for the real solution. **Red first**, on `DiceRoller` implementing no driven port.
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should *(structural, so no product behaviour changes)*:
    - Add `Resolution.IAmADiceRoller` (ADR-0012 D4). `DiceRoller`'s internal class implements it, `AddDiceRollerModule()` registers it, and `IDiceRoller` is deleted.
    - Move `ContestHub` and `Web.Tests`' resolve-all-interfaces test to the new name
    - **Validated by**: both new tests green, and every existing test passes with only the name change

- [ ] **4.2 Add the `QuestWorlds.Contest` module** *(structural)*
  - New `src/QuestWorlds.Contest`, role `App`, referencing Framing, Session, Resolution and Outcome (ADR-0012 D1)
  - Declares `IAmAContestCoordinator` and `ResolvedContest` (ADR-0012 D2). An `AddContestModule()` registers nothing yet.
  - New `tests/QuestWorlds.Contest.Tests`, referencing the module, `InMemorySessionStore` and the other app modules
  - Add both projects to `QuestWorlds.slnx`, and the module to `QuestWorlds.Architecture.Tests`' references
  - Add `QuestWorlds.Contest` to the expected module set in 2.1's test
  - **Validated by**: the solution builds, and R1 and R3 real-solution tests pass with the new module
  - **⚠️ Not committed alone.** Until 4.3 adds `ContestCoordinator`, no App type implements `IAmAContestCoordinator`. ADR-0011 D4 therefore classifies it as a *driven* port, and R5's real-solution test (added in 4.1) goes red with "driven port has no adapter". That is the classification working as designed, not a fault.
  - **Commit**: together with 4.3

The coordinator's tests (4.3–4.8) share one arrangement. A real container is built from `AddSessionModule()`, `AddInMemorySessionStore()`, `AddResolutionModule()`, `AddOutcomeModule()` and `AddContestModule()`, plus a **fixed** `IAmADiceRoller` test double (a double for another module, as `testing.md` permits). Everything is resolved through exports.

- [ ] **4.3 TEST + IMPLEMENT: framing a contest stores the frame and moves the session to awaiting the player's ability**
  - **USE COMMAND**: `/tdd:test-first when a contest is framed should store the frame and move the session to awaiting player ability`
  - Test location: `tests/QuestWorlds.Contest.Tests`
  - Test file: `When_a_contest_is_framed_should_store_the_frame_and_move_the_session_to_awaiting_player_ability.cs`
  - Test should verify:
    - `FrameContestAsync(id, "Cross the river", TargetNumber 10)` returns `AwaitingPlayerAbility`
    - The stored session's state is `AwaitingPlayerAbility`
    - The frame store holds a frame for the session with that prize and resistance
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Add an internal `ContestCoordinator`, registered in `AddContestModule()`, with framing only
    - Transition the session through `ISessionCoordinator`. The coordinator decides the state (ADR-0012 D2).

- [ ] **4.4 TEST + IMPLEMENT: submitting an ability sets it on the frame and moves the session to resolving**
  - **USE COMMAND**: `/tdd:test-first when an ability is submitted should set it on the frame and move the session to resolving`
  - Test location: `tests/QuestWorlds.Contest.Tests`
  - Test file: `When_an_ability_is_submitted_should_set_it_on_the_frame_and_move_the_session_to_resolving.cs`
  - Test should verify:
    - After framing, `SubmitAbilityAsync(id, "Swim", Rating.Parse("15M"))` returns `ResolvingContest`
    - The stored frame has ability `Swim`, rating `15M`, and `IsReadyForResolution` true
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

- [ ] **4.5 TEST + IMPLEMENT: resolving returns the outcome of the rolled dice and clears the frame**
  - **USE COMMAND**: `/tdd:test-first when a contest is resolved should return the outcome of the rolled dice and clear the frame`
  - Test location: `tests/QuestWorlds.Contest.Tests`
  - Test file: `When_a_contest_is_resolved_should_return_the_outcome_of_the_rolled_dice_and_clear_the_frame.cs`
  - Evident data: ability `15M` against resistance `10`, with fixed rolls of 5 (player) and 15 (resistance). That gives the player 1 success + 1 mastery = 2, and the resistance 0.
  - Test should verify:
    - `ResolveAsync` returns `State` = `ShowingOutcome`
    - The outcome carries the fixed rolls (5, 15), `PlayerSuccesses` 2, `ResistanceSuccesses` 0, and `Winner` = `Player`
    - Afterwards the frame store's `GetFrameAsync` returns null (ADR-0012 D7)
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Delegate readiness to `ContestFrame.IsReadyForResolution`, rolls to `IAmADiceRoller`, successes to `IContestResolver`, and benefits to `IOutcomeInterpreter`. The coordinator holds the sequence and decides the state only (ADR-0012 *Key Components*).

- [ ] **4.6 TEST + IMPLEMENT: a modifier changes the resolution and leaves the session state unchanged**
  - **USE COMMAND**: `/tdd:test-first when a modifier is applied should change the resolution and leave the session state unchanged`
  - Test location: `tests/QuestWorlds.Contest.Tests`
  - Test file: `When_a_modifier_is_applied_should_change_the_resolution_and_leave_the_session_state_unchanged.cs`
  - Evident data: ability `10` against resistance `10`, with a fixed player roll of 15. Without a modifier that roll earns **0** successes (15 > 10). A `+10` situational modifier raises the target to 20, so the same roll earns **1**.
  - Test should verify:
    - The session's state is the same before and after `ApplyModifierAsync(id, new Modifier(Situational, 10))`
    - Resolving afterwards gives `PlayerSuccesses` = 1, where the same contest without the modifier gives 0
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

- [ ] **4.7 TEST + IMPLEMENT: a contest that cannot proceed is refused with today's exact message**
  - **USE COMMAND**: `/tdd:test-first when a contest cannot proceed should throw with the message players see today`
  - Test location: `tests/QuestWorlds.Contest.Tests`
  - Test file: `When_a_contest_cannot_proceed_should_throw_with_the_message_players_see_today.cs`
  - Test should verify. Each message is asserted with `Assert.Equal`, **exactly**, not `Contains` (ADR-0012 D3 and *Risks*):

    | Call | Exception | Message |
    |---|---|---|
    | `FrameContestAsync` for an unknown session | `InvalidOperationException` | `Session 'NOSUCH' not found` |
    | `StartNewContestAsync` for an unknown session | `InvalidOperationException` | `Session 'NOSUCH' not found` |
    | `SubmitAbilityAsync` with no frame | `InvalidOperationException` | `No contest has been framed` |
    | `ApplyModifierAsync` with no frame | `InvalidOperationException` | `No contest has been framed` |
    | `ResolveAsync` with no frame | `InvalidOperationException` | `No contest has been framed` |
    | `ResolveAsync` before an ability is submitted | `InvalidOperationException` | `Contest is not ready for resolution - player ability required` |
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

- [ ] **4.8 TEST + IMPLEMENT: starting a new contest returns the session to framing**
  - **USE COMMAND**: `/tdd:test-first when a new contest is started after an outcome should return the session to framing`
  - Test location: `tests/QuestWorlds.Contest.Tests`
  - Test file: `When_a_new_contest_is_started_after_an_outcome_should_return_the_session_to_framing.cs`
  - Test should verify:
    - After a resolved contest, `StartNewContestAsync` returns `FramingContest`, and the stored session's state is `FramingContest`
    - A new contest can then be framed
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**

- [ ] **4.9 TEST + IMPLEMENT: driving adapters reach the app only through driving ports (real solution)**
  - **USE COMMAND**: `/tdd:test-first when checking the solution driving adapters should reach the app only through driving ports`
  - Test location: `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test file: `When_checking_the_solution_driving_adapters_should_reach_the_app_only_through_driving_ports.cs` (R7)
  - Test should verify:
    - R7 reports no violations for the real solution. **Red first**, on `ContestHub` using `IAmAContestFrameStore` (V5) and `IAmADiceRoller` (V4), and on nothing else.
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should *(structural, so no product behaviour changes)*:
    - The hub's constructor takes `ISessionCoordinator` and `IAmAContestCoordinator` only. Each contest method parses, calls, and broadcasts what it is returned (ADR-0012 D6).
    - The invalid-modifier-type check stays in the hub. `StartNewContest` gains the `try/catch` (ADR-0012 D3).
    - Register `AddContestModule()` in `Program`. Add `IAmAContestCoordinator` to `Web.Tests`' resolve-all-interfaces test (ADR-0011 *Registration*).
    - **Validated by**:
      - the R7 test is green
      - **every** `Web.Tests` SignalR test passes unchanged (FR10)
      - the app runs (`/run`), and one contest is played through to an outcome in the browser

- [ ] **4.10 Delete `ContestResolver.Resolve(frame)`** *(structural)*
  - Remove the overload from `ContestResolver` and `IContestResolver`, with its doc comment (ADR-0012 D5, V1)
  - **Validated by**: the solution builds, with no caller anywhere, and every test passes. R2's real-solution test is **not** added yet, because V2 still fails it. It lands in 5.3.
  - **Commit**: structural only

---

## Phase 5: ADR-0013, the randomness driven adapters

- [ ] **5.1 Rename `QuestWorlds.DiceRoller` to `QuestWorlds.Randomness`** *(structural)*
  - The project, folder, namespace and test project (`QuestWorlds.Randomness.Tests`). `AddDiceRollerModule` → `AddRandomnessModule`. Update `QuestWorlds.slnx`, `Web`'s references, the Architecture tests' references, and `Web.Tests` (ADR-0013 D3, *Implementation* step 1).
  - Role stays `DrivenAdapter`
  - Replace `QuestWorlds.DiceRoller` with `QuestWorlds.Randomness` in the expected module set in 2.1's test
  - **Validated by**: every test passes unchanged except for names
  - **Commit**: structural only. Say in the commit message that the `DiceRoller` module is now `Randomness`, for the talk's slides (ADR-0013 *Risks*).

- [ ] **5.2 TEST + IMPLEMENT: the cryptographic random source chooses only within range**
  - **USE COMMAND**: `/tdd:test-first when the random source is asked for a choice should answer within range`
  - Test location: `tests/QuestWorlds.Randomness.Tests`
  - Test file: `When_the_random_source_is_asked_for_a_choice_should_answer_within_range.cs`
  - Arrange: resolve `IAmARandomSource` from a container built with `AddRandomnessModule()`. That uses exports only.
  - Test should verify:
    - 1,000 answers to `Next(31)` all fall in `[0, 31)`
    - `Next(1)` always answers 0
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - Add `Session.IAmARandomSource` with its doc comment stating the cryptographic-strength contract, verbatim from ADR-0013 D1. Nothing in `Session` uses it yet.
    - Add an internal `CryptographicRandomSource` in `Randomness`, using `RandomNumberGenerator.GetInt32`, and register it in `AddRandomnessModule()`
    - `Randomness` gains a reference to `Session`, so R6 still passes, because `Session` is App
  - **Review point**: confirm the class uses `RandomNumberGenerator`, **not** `Random`. No test can tell the two apart (ADR-0013 *Risks*).

- [ ] **5.3 TEST + IMPLEMENT: a session id is composed from the random source's choices, and the app does no I/O (real solution)**
  - **USE COMMAND**: `/tdd:test-first when a session is created should compose its id from the random source's choices, and the solution's app should do no io`
  - Test location: `tests/QuestWorlds.Session.Tests` and `tests/QuestWorlds.Architecture.Tests/Rules`
  - Test files:
    - `When_a_session_is_created_should_compose_its_id_from_the_random_sources_choices.cs` (behaviour)
    - `When_checking_the_solution_the_app_should_do_no_io.cs` (R2, real solution)
  - Arrange (behaviour test): `SessionModule.CreateCoordinator(new InMemorySessionStore(), fixedSource)`, where `fixedSource` always answers the same index
  - Test should verify:
    - always 0 → the id is `"AAAAAA"`
    - always 30 → the id is `"999999"` (ADR-0013 D6)
    - R2 reports no violations for the real solution. **Red first**, on `SessionIdGenerator.Generate` using `RandomNumberGenerator.Fill` (V2), and on nothing else, since V1 went in 4.10.
  - **⛔ STOP HERE - WAIT FOR USER APPROVAL in IDE before implementing**
  - Implementation should:
    - `SessionIdGenerator` takes `IAmARandomSource` and keeps the alphabet and the length. `ISessionIdGenerator` is deleted (ADR-0013 D2).
    - `SessionModule.CreateCoordinator(store, random)` (ADR-0013 D4)
    - `AddSessionModule()` registers `SessionIdGenerator` and `SessionCoordinator`, and no random source
    - The existing `When_creating_session_should_generate_unique_id` tests pass the real source, resolved from `AddRandomnessModule()`. `Session.Tests` references `QuestWorlds.Randomness`.
    - Add `IAmARandomSource` to `Web.Tests`' resolve-all-interfaces test

---

## Phase 6: Finishing

- [ ] **6.1 Document the roles and the rules** *(docs)*
  - README *Design* table: add a **Role** column, add `Contest`, and replace `DiceRoller` with `Randomness` (*"Supplies the app's randomness: dice rolls and session-id choices"*) (AC11)
  - README: one paragraph naming the eight rules and pointing to `tests/QuestWorlds.Architecture.Tests` as the definitive statement of the rules (AC11)
  - Module READMEs: add `src/QuestWorlds.Contest/README.md`, update the Randomness module's README, and update `Session`'s README (it gains the random-source port)
  - ADR-0006 status: *superseded in part* by ADR-0012 and ADR-0013. ADR-0002 status: the id generator's interface is gone, and the format stays (ADR-0013 D2).

- [ ] **6.2 Verify the suite meets its non-functional requirements** *(verification)*
  - Run `dotnet test tests/QuestWorlds.Architecture.Tests` on a warm build three times, and record the timings. Each must be **under 5 s** (NFR *Fast*).
  - Search the test project for anything that silences a rule for one type: an attribute, a skip, a per-type exclusion. There must be none (NFR *Hard to bypass*).
  - Confirm each of R1–R8 has both a real-solution test and at least one fixture test (AC8)

- [ ] **6.3 Verify nothing players see has changed** *(verification)*
  - `git diff main -- tests/QuestWorlds.Web.Tests` shows only the edits named in 4.1, 4.9 and 5.3: the dice-port rename, the coordinator registration, and the random-source registration (FR10)
  - `dotnet test` on the whole solution is green (AC10)
  - Play one contest end to end in the browser, from framing through a modifier to the outcome, and then start a new contest

- [ ] **6.4 Record the loop closed** *(docs)*
  - Tick every task here and the spec README's *Implementation* box
  - Recalculate the coupling table and compare it with ADR-0012 and ADR-0013 *Coupling*. Record any difference in the spec README.

---

## Dependencies

```
1.1 → 1.2 → 2.1 → 2.2 → {2.3, 2.4, 2.5}
2.1 → 3.1 → {3.2 → 3.3, 3.4, 3.5 → 3.6}
3.4, 3.5 → 4.1 → 4.2 → 4.3 → 4.4 → 4.5 → {4.6, 4.7, 4.8} → 4.9 → 4.10
3.6 → 4.9
3.2, 3.3 → 5.3
4.1 → 5.1 → 5.2 → 5.3
4.10 → 5.3
everything → 6.1 → 6.2 → 6.3 → 6.4
```

- **4.3 → 4.4 → 4.5 in order.** Each one grows the coordinator by one step: frame, then submit, then resolve. 4.6–4.8 need a resolvable contest, so they follow 4.5.
- **Phase 3 before Phase 4.** A fix cannot land with its real-solution test until the rule exists and its fixtures prove it works.
- **4.1 before 5.1.** Rename a module that already conforms (ADR-0013 *Implementation* step 1).
- **5.2 before 5.3.** The port and its adapter exist and are registered *before* `Session` depends on the port. Every commit can then still start the host (`ValidateOnBuild`).
- **4.10 before 5.3.** R2's real-solution test can land only once both V1 and V2 are gone.

---

## Risks

| Risk | Task that mitigates it |
|---|---|
| A rule passes silently because the scanner misses an IL shape | 3.1: a fixture per compiler-generated shape. 3.2: a fixture per banned category. |
| A real-solution test is committed red, or a fix is committed without its rule | "Every commit is green" (top). 4.1, 4.9 and 5.3 make each real-solution test a `/tdd:test-first` task whose implementation is the fix. |
| A player-visible error text changes | 4.7 asserts each message exactly. 6.3 checks the `Web.Tests` diff. |
| The `ResolveContest` ordering change (clear before broadcast) breaks a client | 4.5 asserts the frame is cleared. 4.9 runs every SignalR test, plus a manual play-through. |
| `IAmARandomSource` is backed by a weak generator | 5.2 review point. The port's doc comment carries the contract. |
| Adding `Contest` turns R5 red between commits (4.2) | 4.2 is never committed alone; it commits with 4.3 |
| The architecture suite drifts slow | 6.2 times it |
| The module rename leaves stale names in docs or slides | 5.1 commit message. 6.1 README and ADR-0006 updates. |
