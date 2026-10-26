# 0011. Architecture Test Mechanism

Date: 2026-10-25

## Status

Accepted

## Context

**Parent Requirement**: [specs/0003-architecture-tests/requirements.md](../../specs/0003-architecture-tests/requirements.md)

**Scope**: This ADR decides **how the Ports & Adapters rules are made executable**. It covers how a module declares its role, how the tests find modules, ports and the composition root, which tool reads the code, the concrete banned-API list behind FR2, the rule set and its failure messages, and how each rule is shown to bite (AC8). It does **not** decide how today's violations V1–V5 are fixed. Two later ADRs cover that:

- **ADR-0012** covers the contest driving port, which takes the orchestration out of `ContestHub` (V4, V5), moves the dice port into the app (V3), and deletes the random overload `ContestResolver.Resolve(frame)` (V1).
- **ADR-0013** covers the randomness driven adapters: the session-id port (V2), and the requirements' open question, answered by renaming `DiceRoller` to `Randomness` to host both randomness adapters.

This ADR comes first because the other two are written in its vocabulary. Its tests are also the failing tests that drive those fixes.

### The problem

The repository describes itself as Ports & Adapters, and nothing checks that. Reading the code turned up five violations (V1–V5 in the requirements), each made by an author who knew the style. Rules held only in people's heads drift.

### Forces

- **Some rules are about method bodies, not signatures.** `ContestResolver.Resolve(frame)` reaches `Random.Shared` from inside a method. Nothing in its signature shows that. Reflection over public types cannot see it, so the tool has to read IL.
- **Some bans are on a member, not a type.** `Guid` is a value the app may hold, but `Guid.NewGuid()` is randomness. `DateTime` is a value, but `DateTime.UtcNow` is the clock. A tool that can only ban whole types either misses these or bans `Guid`.
- **Some rules are about project files, not code.** FR3 ("only allow-listed packages") and FR5 ("references only App modules") concern what a `.csproj` declares. An unused package reference is not in the compiled assembly at all.
- **The messages are the product (FR9).** A contributor must be able to act on a failure without reading the rule. That includes failures inside async methods and lambdas, where the compiler has renamed the code to `<SaveAsync>d__4.MoveNext`.
- **This repository is a talk.** The rules must be few enough to fit on a slide, and the mechanism simple enough to explain in a minute (*"If the implementation is hard to explain, it's a bad idea"*).
- **A rule that silently stops detecting anything is worse than no rule** (AC8). It gives false assurance.

### Constraints

- xUnit, matching the existing test projects. `net9.0`, matching every project in the solution.
- Under 5 seconds for the architecture test project, excluding build.
- No switch that silences a rule for a single type.
- Production modules gain no new project or package references for the sake of these tests (FR3).

## Decision

**A new test project, `QuestWorlds.Architecture.Tests`, reads every production module's project file for its role and references, and reads its compiled assembly with Mono.Cecil for its types and IL. It builds an in-memory model of the solution and checks eight rules against it. The rules are pure functions over that model, so each one can also be run against a hand-built model of deliberately bad code.**

Eight decisions, each with its reason.

### D1. A module declares its role in its project file

Each `src/` project states its role as an MSBuild property:

```xml
<PropertyGroup>
  <QuestWorldsModuleRole>App</QuestWorldsModuleRole>  <!-- App | DrivingAdapter | DrivenAdapter -->
</PropertyGroup>
```

*Why the project file*: it is the module's own declaration, it sits next to the module's references, and it costs the module nothing. There is no attribute type to reference, so FR3 is not touched.

*Why the property must be literal in each `.csproj`*: the test reads the project file's XML, not the evaluated MSBuild graph. A default in a future `Directory.Build.props` would therefore **not** count. That is deliberate: FR1 wants adding a module to mean deciding its role, and a default makes that decision silently.

### D2. Modules are discovered from disk, and every one must be analysed

The test walks up from its output directory to the folder containing `QuestWorlds.slnx`. It treats every `src/*/*.csproj` as a production module, and loads that module's assembly from the test's own output directory. The assembly is copied there because `QuestWorlds.Architecture.Tests` has a `ProjectReference` to every production project.

*Why disk, not the test's references*: discovering modules through the test's own references would let a new module escape by never being referenced. Discovering from disk means a new module that is not referenced fails R1, with a message telling the author to add the reference.

Test projects are recognised by convention (`tests/*`, name ending `.Tests` or `.ContractTests`) and are never loaded as modules (FR8).

### D3. Mono.Cecil reads the code, and the rules are hand-written

The rules are plain C# over a model that Mono.Cecil builds. We do not use an architecture-testing library. See *Alternatives Considered* for why.

For each type in a module, including nested and compiler-generated types, the scanner yields every **use**. A use is a type or member reached from a base type, an interface, a field, a property, a method signature, a custom attribute, a generic argument, or any IL instruction operand (`call`, `newobj`, `ldfld`, `ldftn`, `ldtoken` and so on). Each use records the **source member** that made it.

Compiler-generated code is mapped back to the member the author wrote:

- `<ResolveAsync>d__3.MoveNext` → `ResolveAsync`
- `<>c.<Create>b__0_0` → a lambda in `Create`

### D4. The model and its terms

The definitions in the requirements become code in one place:

| Term | Computed as |
|---|---|
| **App module** | a module whose role is `App` |
| **Driving port** | a public interface declared in an App module that **some App type implements** |
| **Driven port** | a public interface declared in an App module that **no App type implements** |
| **Composition root** | the `Program` and `ServiceCollectionExtensions` types of a driving adapter, plus their compiler-generated nested types (the lambdas in `UseDefaultServiceProvider(options => …)` live there) |

Driving and driven ports are told apart by *where they are implemented*, so neither needs a marker. That matters for the talk: the topology is the declaration.

The composition root is named in the test, by type, per driving adapter. A file-based rule cannot work, because IL does not record which file a type came from. An attribute would be a switch any author could put on a hub.

### D5. The rule set

Eight rules. Each is one test class whose name states the rule, and each reports **every** violation, not just the first.

| Rule | Requirement | Fails when |
|---|---|---|
| **R1** Every production module declares exactly one role | FR1, AC1 | the role property is missing, repeated or not one of the three values, or the module's assembly was not found because the architecture tests don't reference it |
| **R2** The app does no I/O | FR2, AC2 | an App type uses an API on the banned list (D6) |
| **R3** The app depends only on the app | FR3, AC3 | an App project references a non-App project, a package outside the allow-list (`Microsoft.Extensions.DependencyInjection.Abstractions`), any `FrameworkReference`, or an SDK other than `Microsoft.NET.Sdk` |
| **R4** Driven adapters declare no ports | FR4, AC4 | a Driven adapter declares a public interface |
| **R5** Driven adapters implement the app's ports | FR5, AC5, AC9 | a Driven adapter implements no driven port, or a driven port has no implementation in any Driven adapter |
| **R6** Driven adapters depend only on the app | FR5, AC5 | a Driven adapter project references any non-App project |
| **R7** Driving adapters reach the app only through driving ports | FR6, FR7, AC6 | any driving-adapter type uses a driven port, **or** a type outside the composition root uses a Driven adapter's type, **or** a type outside the composition root uses `IServiceCollection` |
| **R8** Nothing references a test project | FR8, AC7 | a production project references a project under `tests/` |

**R7 is stricter than FR7, deliberately.** FR7 lets the composition root name a driven port to register it. In practice the composition root never needs to: `Web` registers stores through `AddInMemorySessionStore()` and `AddSqliteSessionStore(…)`, and neither `Program` nor `ServiceCollectionExtensions` mentions `IAmASessionStore`. Banning driven ports from *every* driving-adapter type, composition root included, closes the loophole FR7 warns about. A minimal-API handler in `Program` that takes `IAmAContestFrameStore` fails, because its lambda's signature uses the port. Loosening the rule later, if ever needed, means editing it in plain view.

**R7's `IServiceCollection` clause is how "at most one composition root" (AC6) becomes checkable.** Registering services anywhere other than the named composition root fails. A second composition root therefore cannot exist without either breaking R7 or editing its list.

**Registration (AC9) is checked at startup, not by these rules.** R5 checks that every driven port *has* an implementation in a Driven adapter. It cannot check that the composition root *registers* one, because registration happens at runtime. That job falls to `ValidateOnBuild`, which `Web` already enables (ADR-0008 D3). Every driven port is a constructor dependency of a registered app service: the stores of the coordinators, the dice roller and random source of theirs. So a driven port that is never registered stops the host at startup, with an error naming the port. `Web.Tests`' resolve-all-interfaces test exercises this on every run. ADR-0012 and ADR-0013 each add their new ports to it.

### D6. The banned list behind R2

The list is data in one file, `BannedApis.cs`, grouped by the FR2 categories. Each entry is a type, a namespace prefix or a single member, and it carries its category so the failure message can name it.

| Category | Banned |
|---|---|
| File system | `System.IO.File`, `FileInfo`, `Directory`, `DirectoryInfo`, `FileStream`, `FileSystemWatcher`, `DriveInfo`, `Path.GetTempPath`, `Path.GetTempFileName`; `StreamReader` and `StreamWriter` constructors that take a path |
| Network | namespaces `System.Net` (covers `Http` and `Sockets`) |
| Database | namespaces `System.Data`, `Microsoft.Data`, `Microsoft.EntityFrameworkCore` |
| Console, environment, process | `System.Console`, `System.Environment`, `System.Diagnostics.Process`, `System.Runtime.InteropServices.DllImportAttribute`, `System.Runtime.InteropServices.LibraryImportAttribute` |
| Web and hosting | namespaces `Microsoft.AspNetCore`, `Microsoft.Extensions.Hosting`, `Microsoft.Extensions.Configuration` |
| Randomness | `System.Random`, `System.Security.Cryptography.RandomNumberGenerator`, `Guid.NewGuid`, `Guid.CreateVersion7` |
| Clock | `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`, `TimeProvider.System`, `System.Diagnostics.Stopwatch`, `System.Threading.Timer`, `System.Timers.Timer`, `Task.Delay`, `Thread.Sleep` |

**Explicitly allowed:**
- `Stream`, `MemoryStream`, `StreamReader` and `StreamWriter` over a stream. These are in-memory.
- `Guid`, `DateTime`, `DateTimeOffset` and `TimeSpan` as values.
- `TimeProvider` as a type. It is the framework's own clock port, and an app that takes one in its constructor is doing exactly what FR2 asks.
- Hash codes. `string.GetHashCode` is randomised per process, but every record's generated `GetHashCode` calls it. Banning it would ban records. A hash code is not output the app may rely on, so it does not make the app's behaviour non-deterministic.

The list catches V1 (`Random`) and V2 (`RandomNumberGenerator`), as FR2 requires. Every category has at least one entry, and each category is exercised by a fixture (D8).

### D7. Failure messages name the rule, the offender and the fix

A violation is one line. Violations are sorted so a run is deterministic, and are reported together:

```
R2 The app does no I/O — 2 violations:
  QuestWorlds.Resolution.ContestResolver.Resolve(ContestFrame) uses System.Random.Shared [randomness]
  QuestWorlds.Session.SessionIdGenerator.Generate() uses System.Security.Cryptography.RandomNumberGenerator.Fill(Span<byte>) [randomness]
  → Put this behind a driven port declared in the app, and implement it in a driven adapter.
```

Each rule owns a one-line remedy. Property accessors print as properties (`Random.Shared`, not `get_Shared`), and compiler-generated members print as the author's member (D3).

### D8. Every rule is proven against a bad fixture

The rules take the model as input, never the file system. A rule therefore runs just as well on a model built by hand as on the real solution. For each rule, the test project contains:

- **one test against the real solution**, which asserts no violations, and
- **one or more fixture tests.** Each builds a small model with a `SolutionBuilder`, the test data builder per `testing.md`, from deliberately non-conforming types. It then asserts that the rule reports a violation **and** that the message names the offending type and member (AC8, FR9).

Fixture types are ordinary C# compiled into the test assembly, under `QuestWorlds.Architecture.Tests.Fixtures.<Rule>`: a class that calls `Random.Shared.Next`, an "adapter" that declares an interface, and so on. Cecil loads them from the test assembly like any other module. Project-file rules (R1, R3, R6, R8) take their fixtures as plain values for the module's role, references and SDK, so they need no fake `.csproj` on disk.

R2's fixtures include **one type per banned-API category** and **one per compiler-generated shape**: async method, lambda, local function and iterator. A gap in the scanner then shows up as a red test, not as silence.

### Architecture Overview

The test project is itself built in the style it enforces. The loader is the only part that does I/O, and the rules are pure.

```mermaid
flowchart LR
  subgraph Driving["Driving side"]
    RT["Real-solution tests<br/>(one per rule)"]
    FT["Fixture tests<br/>(AC8)"]
  end
  subgraph Core["Pure: no I/O"]
    M["Solution model<br/>modules, roles, refs, types, uses"]
    R["Rules R1–R8"]
    B["BannedApis"]
  end
  subgraph Driven["I/O"]
    L["SolutionLoader<br/>.csproj XML + Mono.Cecil"]
  end
  RT --> L --> M
  FT --> SB["SolutionBuilder"] --> M
  M --> R
  B --> R
  R --> V["Violations → message"]
```

### Key Components

Responsibilities, in the terms of [design_principles.md](../../.agent_instructions/design_principles.md):

| Component | Stereotype | Knows / Does / Decides |
|---|---|---|
| `SolutionLoader` | interfacer | **does** the only I/O: finds the repo root, reads `.csproj` XML, and opens assemblies with Cecil. It is loaded once per run (`Lazy<Solution>`). |
| `Solution`, `Module` | information holders | **know** the modules, each one's role, references, SDK and types. **Know** which interfaces are driving ports and which are driven ports, and which types are the composition root (D4). |
| `TypeUses` | service provider | **does** the scanning of a type's signatures and IL into uses, each with its source member mapped back from compiler-generated names (D3) |
| `BannedApis` | information holder | **knows** the R2 list and each entry's category (D6) |
| R1–R8 | service providers | each **decides** one rule over a `Solution` and returns `Violation`s |
| `Violation` | information holder | **knows** its rule, offender and detail, and formats itself (D7) |
| `SolutionBuilder` | test data builder | **does** build fixture models (D8) |

There is no `IAmAnArchitectureRule` interface. Each test calls its own rule directly, and nothing iterates over rules polymorphically. Per the design principles: *for internal classes, only provide an interface if there is optionality*, and *do not add new types without necessity*.

### Technology Choices

- **Mono.Cecil 0.11.x** reads assemblies without loading them into the runtime. It gives IL instruction operands as resolved type and member references, and it is the library ArchUnitNET and NetArchTest are themselves built on.
- **`System.Xml.Linq`** reads project files. It is inbox, so no package is needed.
- **xUnit 2.9.2**, matching the rest of the solution.

### Implementation Approach

1. **Scaffold the project and the empty model.** Add `QuestWorlds.Architecture.Tests`, referencing every `src/` project. Declare a role in each production `.csproj`. This is a structural change: the roles are data no build reads yet.
2. **R1 first, then R8, R3, R6.** These are the project-file rules, and today's code passes all four.
3. **R4, R5, R2, R7.** These rules read IL. Against `main` they fail, exactly on V1–V5. Each red real-solution test is the failing test for its fix in ADR-0012 or ADR-0013. Its fixture tests are written first and go green with the rule.
4. **README.** The *Design* table gains a Role column, and the README points to `QuestWorlds.Architecture.Tests` as the definitive statement of the rules (AC11).

## Consequences

### Positive

- The style the repository claims is checked on every `dotnet test`. Drift becomes a red build that names the line, instead of a comment in review.
- Roles are visible in every project file, and the rule list reads as a description of Ports & Adapters. That gives the talk a slide.
- Ports need no marker. Whether a port is driving or driven follows from where it is implemented, so the code and its classification can't disagree.
- The architecture tests are themselves a small Ports & Adapters design, which makes them a second worked example.
- The fixture tests make the rules trustworthy. A rule that stops detecting anything fails the build.

### Negative

- **We own a scanner.** Cecil does the reading, but walking signatures, IL operands, generics and compiler-generated names is code we maintain (about a few hundred lines, by estimate). A library would hide this.
- **The composition root and the package allow-list are named in the test.** Adding a second driving adapter, or allowing a new package into the app, means editing the architecture tests. That is intended, since the change shows in review, but it is friction.
- **The banned list is a list.** An I/O API not on it is not caught. The categories bound the list, but they do not complete it.
- Every new production project must also be referenced from `QuestWorlds.Architecture.Tests`. R1 says so when it isn't.
- **The rules enforce the hexagon, not the use-case boundary.** Interfaces such as `IContestResolver` and `IOutcomeInterpreter` are driving ports under D4, because App types implement them. R7 therefore lets a driving adapter call them directly. Someone could move the roll → resolve → interpret sequence back into `ContestHub` without breaking a rule, as long as frames and dice still went through `IAmAContestCoordinator`. The rules guarantee that the app does no I/O and that the app alone drives every driven port. They do not guarantee that every use case goes through its coordinator; that remains a review concern. Tightening it would mean classifying interfaces by *who calls them* rather than *who implements them*, which is fragile and does not fit on a slide.

### Risks and Mitigations

| Risk | Mitigation |
|---|---|
| The scanner misses an IL shape (a new compiler lowering, a generic instantiation) and a rule passes silently | D8: one fixture per compiler-generated shape and per banned category. A missed shape is a red test. |
| References injected by a future `Directory.Build.props` are invisible to the project-file rules | R2 scans what the code actually uses, so an injected I/O package that is *used* is still caught. D1 already refuses inherited roles. |
| Reflection or `dynamic` reaches a banned API by name (`Type.GetType("System.Random")`) | Out of scope. The rules guard against accident and drift, not against deliberate evasion, which review is for. |
| Compiled with a different configuration (Release vs Debug) the IL differs | The rules care about *what* is used, not how it is lowered. CI and local runs both use the test project's configuration. |
| Cecil keeps assembly files open | The loader disposes each `ModuleDefinition` when the run ends. Assemblies are read from the test's output directory, never from `src/*/bin`, so a build in progress is unaffected. |

## Alternatives Considered

**ArchUnitNET.** It is the strongest library option. It reads IL, models member-level calls and has a readable fluent DSL. It was rejected for three reasons:
- It analyses assemblies only, so R1, R3, R6 and R8 would still need hand-written project-file code. That would mean two mechanisms.
- "Driven port" as defined here (an App interface no App type implements) needs a custom predicate either way.
- Its DSL hides the rule behind a library vocabulary the audience would also have to learn.

It would be the right choice if the rule set grew past what fits on a slide.

**NetArchTest.** It is simpler, but it matches dependencies by type name only. It cannot ban `Guid.NewGuid` without banning `Guid`, nor `DateTime.UtcNow` without banning `DateTime`. It also reports failing types, not the member at fault, which falls short of FR9.

**Reflection only (`System.Reflection`).** It needs no package, but it cannot see method bodies, so it would miss V1 and V2. Those two are the violations that motivated the feature.

**`System.Reflection.Metadata` instead of Cecil.** It is inbox, but decoding IL operands and signatures by hand is a great deal more code to own and explain, for no gain at this scale.

**Roslyn analyzers (a `DiagnosticAnalyzer` in each module's build).** They would give errors in the IDE as you type, which is attractive. But they need a separate analyzer project, a reference from every production module (which touches FR3), and a much harder explanation. They also enforce at compile time rather than in `dotnet test`. They are worth revisiting if the rules become a reusable package. That is out of scope for this repository.

**Declaring the role with an assembly attribute.** It would need an attribute type that every module references, either a new shared assembly or a package. That would give the App modules a dependency they exist only to satisfy. The MSBuild property costs nothing (D1).

**Classifying modules in a list inside the test.** The role would not be visible in the module, and a new module would be classified by whoever edits the test rather than by its author. That falls short of FR1.

**Marking the composition root with an attribute.** Any type could claim it, which makes it exactly the per-type switch the non-functional requirements forbid.

## References

- Requirements: [specs/0003-architecture-tests/requirements.md](../../specs/0003-architecture-tests/requirements.md)
- Related ADRs:
  - [ADR-0007](0007-session-storage-port.md) and [ADR-0010](0010-contest-frame-storage-port.md): a port belongs to the module that owns the concept it serves. R4 and R5 make this executable.
  - [ADR-0008](0008-session-store-module-composition.md) D4: the composition root is the only place that knows the stores. R7 makes this executable.
  - [ADR-0012](0012-contest-driving-port.md): contest driving port, which fixes V1 and V3–V5.
  - [ADR-0013](0013-randomness-driven-adapters.md): randomness driven adapters, which fixes V2.
- External references:
  - Alistair Cockburn, *Hexagonal Architecture* (2005)
  - [Mono.Cecil](https://github.com/jbevain/cecil)
  - [ArchUnitNET](https://github.com/TNG/ArchUnitNET), [NetArchTest](https://github.com/BenMorris/NetArchTest)
