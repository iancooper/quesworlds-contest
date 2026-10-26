# 0012. Contest Driving Port

Date: 2026-10-25

## Status

Accepted

## Context

**Parent Requirement**: [specs/0003-architecture-tests/requirements.md](../../specs/0003-architecture-tests/requirements.md)

**Scope**: This ADR decides **where the contest use case lives and what port drives it**. That covers the new driving port, the module that implements it, where the dice port moves to, and how errors and state changes reach the hub. It fixes violations **V1, V3, V4 and V5**. It does **not** decide how session ids are generated (V2) or which module hosts that adapter. That is [ADR-0013](0013-randomness-driven-adapters.md). The rules that detect all five violations are [ADR-0011](0011-architecture-test-mechanism.md).

This ADR **partly supersedes [ADR-0006](0006-diceroller-module.md)**. That ADR decided that *"the web layer orchestrates the interaction between DiceRoller and Resolution"* and that `IDiceRoller` is the DiceRoller module's public interface, for the web layer to use. Both choices were reasonable for keeping `Resolution` deterministic. But they made the web layer the application, which is what this spec's rules forbid. ADR-0006's other decisions stand: an internal `DiceRoller`, `DiceRolls` owned by `Resolution`, and a resolver that is never mocked.

> V1 (`ContestResolver.Resolve(frame)` calling `Random.Shared`) was planned for ADR-0013. It moves here because its fix is the dice port's fix: once the app has a dice port, the random overload has no reason to exist. ADR-0011's scope line is updated to match.

### The problem

`ContestHub` is a driving adapter. Its job is to translate SignalR calls into calls on the app. Instead, it runs the contest itself:

```
ResolveContest(sessionId):
  frame   = _frameStore.GetFrameAsync(sessionId)        ← driven port, called by an adapter   (V5)
  check frame exists, check frame.IsReadyForResolution
  rolls   = _diceRoller.Roll()                          ← driven adapter, called by an adapter (V3, V4)
  result  = _contestResolver.Resolve(frame, rolls)
  outcome = _outcomeInterpreter.Interpret(result, frame)
  _sessionCoordinator.TransitionSessionStateAsync(ShowingOutcome)
  broadcast outcome and state
  _frameStore.ClearFrameAsync(sessionId)                ← driven port, called by an adapter   (V5)
```

`FrameContest`, `SubmitAbility` and `ApplyModifier` follow the same pattern. Each one loads a frame through the store port, changes it, saves it, and decides which state the session moves to next.

As a result, the contest's rules of play live in the web layer: what must be true before a contest can be resolved, the order of the steps, and which session state follows which action. A second driving adapter, a CLI or a test, could only run a contest by copying the hub. And the app never drives two of its driven ports, because the adapter drives them.

There is also a dice port, but in the wrong place. `IDiceRoller` is declared in the `DiceRoller` adapter (V3), so nothing in the app can depend on it. Instead, `ContestResolver.Resolve(frame)` rolls with `Random.Shared` inside the app (V1). No production code calls that overload.

### Forces

- **The use case spans four app modules.** It frames (`Framing`), stores frames (`Framing`'s port), moves the session state (`Session`), resolves (`Resolution`), interprets (`Outcome`) and rolls dice. Whatever implements it must reference `Framing`, `Session`, `Resolution` and `Outcome`.
- **No existing module can take it on.**
  - `Session` has efferent coupling 0 by design (ADR-0007 and ADR-0008), and the store modules rely on that.
  - `Resolution` cannot reference `Outcome`, because `Outcome` already references `Resolution` and that would make a cycle.
  - `Outcome` and `Framing` would be given a responsibility unrelated to what they are.
- **A port belongs to the module that owns the concept it serves** (ADR-0007, ADR-0010). `DiceRolls` is declared in `Resolution`, so the dice port belongs there too.
- **What players see must not change** (FR10). Error texts reach the browser verbatim through `Clients.Caller.Error(ex.Message)`, so the messages are part of the behaviour.
- **Ports speak the domain, adapters translate.** Parsing `"15M"` from a SignalR string argument is the adapter's job. Deciding whether a contest can be resolved is not.
- **The state machine should be known in one place** (*do not duplicate knowledge*). Today the hub both makes each transition and hard-codes the state it broadcasts.

## Decision

**Add an App module, `QuestWorlds.Contest`, whose driving port `IAmAContestCoordinator` runs the contest from framing to outcome. The dice port moves into `Resolution` as `IAmADiceRoller`, and the coordinator drives it. `ContestHub` keeps only translation and broadcasting: it calls `ISessionCoordinator` for the lobby and `IAmAContestCoordinator` for the contest, and nothing else.**

Seven decisions, each with its reason.

### D1. A new App module, `QuestWorlds.Contest`, holds the use case

It references `Framing`, `Session`, `Resolution` and `Outcome`, and declares role `App` (ADR-0011 D1). It has one public interface, `IAmAContestCoordinator`. Its implementation, `ContestCoordinator`, is internal and is registered by `AddContestModule()`.

*Why a new module*: it is the only home that creates no cycle and adds no references to `Session`, which stays at efferent coupling 0. It is also cohesive. Every one of its responsibilities is about playing a contest, and none is about what a contest *is*, which stays in `Framing`.

*Why "Contest"*: it names what the module runs. The README's description of `Resolution` already calls a framed contest the unit of play.

### D2. The driving port

```csharp
namespace QuestWorlds.Contest;

public interface IAmAContestCoordinator
{
    Task<SessionState> FrameContestAsync(string sessionId, string prize, TargetNumber resistance, CancellationToken cancellationToken = default);
    Task<SessionState> SubmitAbilityAsync(string sessionId, string abilityName, Rating rating, CancellationToken cancellationToken = default);
    Task ApplyModifierAsync(string sessionId, Modifier modifier, CancellationToken cancellationToken = default);
    Task<ResolvedContest> ResolveAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<SessionState> StartNewContestAsync(string sessionId, CancellationToken cancellationToken = default);
}

public sealed record ResolvedContest(ContestOutcome Outcome, SessionState State);
```

- **Domain types in, not strings.** The hub parses `Rating`, `TargetNumber` and `Modifier` from its string arguments. This keeps the port in the app's own language and leaves translation in the adapter. `Rating.Parse` is already public in `Framing`, so parsing costs the hub nothing new.
- **Each command returns the state it moved the session to.** The hub broadcasts `SessionStateChanged(state)` with what it is handed, so knowledge of which state follows which action lives only in the coordinator. `ApplyModifierAsync` returns nothing because it changes no state, as today.
- **`ResolvedContest` is the one new type.** Resolving yields two things the hub must broadcast. A record says that more plainly than a tuple, and it doesn't need `Outcome` to know about `Session`.
- **`StartNewContestAsync` moves here too.** It is the contest lifecycle's first transition (`FramingContest`). Leaving it in the hub would split the state machine across two places, which is the duplication this ADR exists to remove.
- **Async with a defaulted `CancellationToken`**, for the same reasons as ADR-0007 D3.
- **`IAmA…` naming**, per the design principles and as ADR-0007 D2 applied to new interfaces. `ISessionCoordinator` keeps its name: renaming it is a separate structural change.

### D3. Rule failures are exceptions carrying today's messages

The coordinator throws `InvalidOperationException` when a contest cannot proceed. The messages are exactly the texts the hub sends today:

| Condition | Message |
|---|---|
| no such session | `Session '{sessionId}' not found` |
| no frame | `No contest has been framed` |
| frame not ready | `Contest is not ready for resolution - player ability required` |

The hub's existing `catch (Exception ex) → Clients.Caller.Error(ex.Message)` therefore keeps the browser's behaviour unchanged. `StartNewContest` gains the same `try/catch`, because today it checks for a missing session inline.

An invalid modifier type (`Invalid modifier type: {type}`) is a **parsing** failure and stays in the hub. It concerns the adapter's input, not the contest.

*Why exceptions, not a result type*: `ISessionCoordinator` already reports "session not found" this way, and the hub already handles it this way. A result type would introduce a second error convention into a five-method port. *There should be one obvious way to do it.*

### D4. The dice port moves into `Resolution` as `IAmADiceRoller`

```csharp
namespace QuestWorlds.Resolution;

public interface IAmADiceRoller
{
    DiceRolls Roll();
}
```

`Resolution` owns `DiceRolls`, so it owns the port that produces them. The `DiceRoller` module deletes `IDiceRoller`. Its internal `DiceRoller` class implements `Resolution.IAmADiceRoller`, and `AddDiceRollerModule()` registers it under that interface. `DiceRoller` already references `Resolution`, so no reference changes. No App type implements `IAmADiceRoller`, which makes it a driven port by ADR-0011 D4, and `DiceRoller` declares no interface of its own. R4 and R5 therefore pass.

*Why the coordinator calls the roller, not the resolver*: `ContestResolver.Resolve(frame, rolls)` is a pure function, and every Resolution test relies on that. Giving the resolver a dice dependency would make it impure to remove a method nobody calls. The coordinator is already the component that sequences the steps, so rolling is one more step in that sequence.

The port stays synchronous. Rolling does no awaitable I/O, and a future adapter that did could still complete synchronously behind `Roll()`. Making it `Task`-returning is a later change if one is ever needed. That change would be to an interface with exactly one caller.

### D5. `ContestResolver.Resolve(frame)` is deleted (V1)

The overload and its declaration on `IContestResolver` are removed, together with the "convenience method for production use" doc comment. Production never used it, and the dice port is now the way the app gets rolls. This is a breaking change to `Resolution`'s public surface. No caller exists in the repository.

### D6. `ContestHub` becomes translation and broadcast only

The hub's dependencies go from five to two:

```csharp
public ContestHub(ISessionCoordinator sessionCoordinator, IAmAContestCoordinator contestCoordinator)
```

Each contest method follows the same three-step shape: parse the string arguments into domain types, call the coordinator, broadcast what it returns. For example:

```csharp
public async Task ResolveContest(string sessionId)
{
    try
    {
        var resolved = await _contestCoordinator.ResolveAsync(sessionId);
        await Clients.Group(sessionId).ContestResolved(resolved.Outcome);
        await Clients.Group(sessionId).SessionStateChanged(resolved.State);
    }
    catch (Exception ex)
    {
        await Clients.Caller.Error(ex.Message);
    }
}
```

`CreateSession` and `JoinSession` are unchanged. They are lobby operations on `ISessionCoordinator`, which is a driving port.

### D7. One observable ordering change: the frame is cleared before the broadcast

Today `ResolveContest` broadcasts the outcome and *then* clears the frame. Once the coordinator owns the clear, it happens before `ResolveAsync` returns, and so before the hub broadcasts. No player-visible message, text or state changes. The difference shows only if a broadcast fails mid-send. In that case the frame is now already cleared, which is the more consistent result: the contest *was* resolved, and a stale frame would let it be resolved again.

### Architecture Overview

Before: the driving adapter reaches past the app to the driven side.

```mermaid
flowchart LR
  Hub["ContestHub<br/>(driving adapter)"]
  Hub --> SC["ISessionCoordinator"]
  Hub --> CR["IContestResolver"]
  Hub --> OI["IOutcomeInterpreter"]
  Hub -. V5 .-> FS["IAmAContestFrameStore<br/>(driven port)"]
  Hub -. V3/V4 .-> DR["IDiceRoller<br/>(declared in DiceRoller adapter)"]
  CR -. V1 .-> RND["Random.Shared"]
```

After: the hub drives only driving ports, and the app drives every driven port.

```mermaid
flowchart LR
  subgraph Driving
    Hub["ContestHub"]
  end
  subgraph App
    CC["IAmAContestCoordinator<br/>QuestWorlds.Contest"]
    SC["ISessionCoordinator<br/>Session"]
    CR["IContestResolver<br/>Resolution"]
    OI["IOutcomeInterpreter<br/>Outcome"]
    FSP["IAmAContestFrameStore<br/>Framing"]
    DRP["IAmADiceRoller<br/>Resolution"]
  end
  subgraph Driven
    Stores["InMemory / Sqlite stores"]
    Dice["DiceRoller"]
  end
  Hub --> SC
  Hub --> CC
  CC --> SC
  CC --> CR
  CC --> OI
  CC --> FSP
  CC --> DRP
  Stores -. implements .-> FSP
  Dice -. implements .-> DRP
```

### Key Components

| Component | Module | Stereotype | Responsibilities |
|---|---|---|---|
| `IAmAContestCoordinator` | Contest | role (driving port) | The contest use case as the outside world sees it |
| `ContestCoordinator` | Contest | coordinator | **does** load, change and save the frame. **Decides** whether the contest may proceed and which session state follows each action. **Delegates** resolving to `IContestResolver`, interpreting to `IOutcomeInterpreter`, and rolling to `IAmADiceRoller`. |
| `ResolvedContest` | Contest | information holder | **knows** the outcome and the state the session is now in |
| `IAmADiceRoller` | Resolution | role (driven port) | Supply a pair of D20 rolls |
| `DiceRoller` | DiceRoller | interfacer | **does** the randomness. It is the only place `Random` is used for contests. |
| `ContestHub` | Web | interfacer | **does** translate SignalR strings into domain types, and broadcast results and errors |
| `ContestFrame` | Framing | information holder (unchanged) | **knows** the contest's terms, and **decides** whether it is ready for resolution (`IsReadyForResolution`). The coordinator asks it rather than re-deriving the answer. |

`ContestCoordinator` delegates every piece of domain arithmetic: successes and winner to the resolver, benefits and consequences to the interpreter, readiness to the frame. It holds sequence and policy only. That keeps it a coordinator, not a second home for the rules.

### Coupling

| Module | Ce | Ca | I | Change |
|---|---|---|---|---|
| Framing | 0 | 6 | 0.00 | Ca +1 (Contest) |
| Session | 0 | 4 | 0.00 | Ca +1 (Contest). Ce stays 0. |
| Resolution | 1 | 4 | 0.20 | Ca +1 (Contest) |
| Outcome | 2 | 2 | 0.50 | Ca +1 (Contest) |
| **Contest** | **4** | **1** | **0.80** | new |
| DiceRoller | 1 | 1 | 0.50 | unchanged |
| Web | 8 | 0 | 1.00 | Ce +1 (Contest) |

`Contest` is the least stable App module, and that is right for it. It is the application-service layer: it depends on the domain modules, and nothing in the domain depends on it. The stable modules stay stable.

`Web` keeps its references to `Resolution`, `Outcome` and `DiceRoller`. Its composition root registers those modules, and the hub still uses `ContestOutcome` (from `Outcome`) as a broadcast payload. Those uses are permitted by R7, which bans only driven ports and driven-adapter types outside the composition root.

### Technology Choices

None new. The module uses the same `Microsoft.Extensions.DependencyInjection.Abstractions` registration pattern as every other module, which is the only package on ADR-0011's App allow-list.

### Implementation Approach

Structural changes come before behavioural ones, per *Tidy First*:

1. **Structural.** Move the dice port: add `Resolution.IAmADiceRoller`, have `DiceRoller` implement it, and delete `IDiceRoller`. Update the hub and `Web.Tests` to the new name. No behaviour changes. R4 and R5 go green.
2. **Behavioural, test-first.** Create `QuestWorlds.Contest` and grow `ContestCoordinator` one behaviour at a time. Its tests use the real `InMemorySessionStore` and real app modules, plus a fixed `IAmADiceRoller` test double. That is a double for *another module*, which `testing.md` permits.
3. **Structural.** Point `ContestHub` at the coordinator and delete its direct dependencies. Register `AddContestModule()` in `Program`. Add `IAmAContestCoordinator` to `Web.Tests`' resolve-all-interfaces test, so a missing registration fails a test as well as the startup check (ADR-0011, *Registration*). The `Web.Tests` SignalR tests must pass unchanged, which proves FR10. R7 goes green.
4. **Behavioural.** Delete `Resolve(frame)` (V1). R2 goes green for `Resolution`.
5. Update the README's module table with `Contest` and its role.

## Consequences

### Positive

- The rules of play live in the app. A second driving adapter, or a test, can run a whole contest through one interface without copying the hub.
- The contest's state machine is in one class. The hub no longer knows which state follows which action.
- The app now drives every driven port: frames, sessions, dice. That is the shape the talk's Ports & Adapters slide claims.
- `ContestHub` shrinks to translation and broadcast, and two constructor parameters.
- The coordinator's tests can pin the dice, so the whole contest flow is tested deterministically, which was previously possible only at the resolver.

### Negative

- **One more module**, and `Web` goes to Ce 8. The solution's module count already makes the README apologise for granularity, and this adds to it.
- **`IContestResolver` loses an overload.** It is a breaking change to a public interface, with no caller in the repository.
- **`IAmAContestCoordinator` and `ISessionCoordinator` now use different naming conventions side by side**, until the boy-scout rename lands.
- **The frame save and the state transition are still two writes.** That was true in the hub and remains true in the coordinator. Fixing it is not in scope (FR10).

### Risks and Mitigations

| Risk | Mitigation |
|---|---|
| A player-visible error text changes by accident | Today only `Session '…' not found` is asserted, in `Complete_contest_workflow_tests`, so the other texts are unguarded. The coordinator's tests therefore assert each D3 message **exactly**, so a changed text is a red test, not a surprise in the browser. The existing `Web.Tests` run unchanged against the new hub (Implementation step 3). |
| The coordinator grows into a "god service" as features arrive (sequences, reconnection) | It delegates every rule to the module that owns it (*Key Components*). A sequence would be a new use case, so a new coordinator or a new method, not new arithmetic here. |
| The clear-before-broadcast ordering (D7) surprises a reader | It is recorded here, with its reason. |

## Alternatives Considered

**Put the coordinator in `Web`, as an application-service class beside the hub.** It is still the adapter. The architecture tests would classify it as driving-adapter code calling driven ports, and R7 fails exactly as it does today. Moving the code without moving it out of the adapter fixes nothing.

**Put the coordinator in `Resolution`.** It would need `Outcome`, which already references `Resolution`, making a cycle. It would also need `Session`, which drags lobby concerns into the rules engine.

**Put the coordinator in `Session`.** That breaks `Session`'s efferent coupling 0, which ADR-0007 and ADR-0008 built the store modules around, and makes the most stable module in the solution depend on four others.

**Have the resolver call the dice port** (`Resolve(frame)` backed by `IAmADiceRoller`). It keeps the overload, but makes a pure function impure, and every Resolution test would have to supply a roller. The sequencing belongs to the coordinator (D4).

**Keep `IDiceRoller` in `DiceRoller` and let `Contest` reference the adapter.** That is an App-to-adapter reference, which breaks R3. It is also V3 restated.

**Strings in the port, parsing in the coordinator.** That would keep the hub thinner still, but put SignalR's wire format in the app's interface, and every other driving adapter would have to speak in strings. Translation is what an adapter is for.

**A result type (`ContestResult<T>`) instead of exceptions.** It is more explicit, but it is a second error convention beside `ISessionCoordinator`'s, for no behaviour gain (D3).

**One port per action (`IAmAContestFramer`, `IAmAContestResolver`, …).** They would be finer roles, but they share one state machine and one frame. Splitting them would spread the state transitions across classes again.

## References

- Requirements: [specs/0003-architecture-tests/requirements.md](../../specs/0003-architecture-tests/requirements.md), covering FR4, FR6, FR10, AC9, and violations V1, V3, V4, V5
- Related ADRs:
  - [ADR-0011](0011-architecture-test-mechanism.md): the rules (R2, R4, R5, R7) that go green because of this ADR
  - [ADR-0013](0013-randomness-driven-adapters.md): the session-id port (V2), and `DiceRoller` renamed `Randomness` to host both randomness adapters
  - [ADR-0006](0006-diceroller-module.md): **partly superseded**. The web layer no longer orchestrates DiceRoller and Resolution, and the dice port moves into `Resolution`.
  - [ADR-0004](0004-resolution-module.md): the original `Resolution` design. It loses `Resolve(frame)` and gains `IAmADiceRoller`.
  - [ADR-0007](0007-session-storage-port.md) D2 and D3: `IAmA…` naming and async ports
  - [ADR-0010](0010-contest-frame-storage-port.md): the frame store port the coordinator now drives
- External references: Alistair Cockburn, *Hexagonal Architecture*, on driving ports as the application's use-case boundary
