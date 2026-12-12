# 0013. Randomness Driven Adapters

Date: 2026-10-25

## Status

Accepted

## Context

**Parent Requirement**: [specs/0003-architecture-tests/requirements.md](../../specs/0003-architecture-tests/requirements.md)

**Scope**: This ADR decides **how `Session` gets the randomness its ids need, and which module supplies randomness to the app**. It fixes violation **V2** and answers the requirements' *open question for the design*: should `DiceRoller` widen, or should a new module be added? It builds on [ADR-0012](0012-contest-driving-port.md), which moved the dice port into `Resolution` as `IAmADiceRoller` and fixed V1, V3, V4 and V5. The rule that detects V2 is R2 in [ADR-0011](0011-architecture-test-mechanism.md).

### The problem

`SessionIdGenerator`, internal to `Session`, calls `RandomNumberGenerator.Fill` (V2). Randomness is I/O under FR2, so it must come through a driven port. But the class does two things, and only one of them is I/O:

```csharp
internal class SessionIdGenerator : ISessionIdGenerator
{
    private const string ALPHABET = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";   // ← product rule (ADR-0002)
    private const int ID_LENGTH = 6;                                     // ← product rule (ADR-0002)

    public string Generate()
    {
        var bytes = new byte[ID_LENGTH];
        RandomNumberGenerator.Fill(bytes);                               // ← I/O (V2)
        return new string(bytes.Select(b => ALPHABET[b % ALPHABET.Length]).ToArray());
    }
}
```

[ADR-0002](0002-session-management.md) made the **format** a product decision. Ids are six characters, with 0/O and 1/I/L excluded, because a GM reads them aloud to players. Longer ids were rejected as "harder to share verbally", and shorter ones for "higher collision risk". `Session.Tests` pin that format through the coordinator (`Session_id_should_be_six_characters`, `Session_id_should_contain_only_valid_characters`). The **unpredictability** is a different property. A session id is the only thing standing between a stranger and joining someone's game, so it must not be guessable. That is why this code uses a cryptographic generator rather than `Random`.

Separately, once ADR-0012 lands, `DiceRoller` implements `Resolution.IAmADiceRoller`. Whatever implements the new port has to live in a Driven adapter. FR1 rules out `Web`, because that would give it two roles.

### Forces

- **Ports carry only the I/O.** The port should be no wider than the thing the app cannot do itself. Making a choice the app cannot predict is I/O. Knowing that ids are six characters from a 31-letter alphabet is not.
- **Format knowledge belongs to `Session`.** ADR-0002 assigned *"Knowing: ID generation algorithm/format"* to the id generator inside `Session`. Moving the format into an adapter would mean every adapter, test doubles included, re-states a product rule.
- **The unpredictability requirement must survive the move.** Once randomness is behind a port, the strength of the generator is a promise the port's contract has to make, because the type system cannot.
- **Precedent for grouping adapters.** [ADR-0010](0010-contest-frame-storage-port.md) put both storage ports in one adapter class per technology. The rule it set was: *one technology, one adapter module, implementing every port that technology serves*. The README already apologises for granularity, and ADR-0012 added a module.
- **`Session` stays at efferent coupling 0.** Its port is declared in `Session`, and the adapter references `Session`, never the reverse.

## Decision

**`Session` declares a driven port, `IAmARandomSource`, that makes one uniform choice: an integer in `[0, n)`. `SessionIdGenerator` stays in `Session`, keeps the alphabet and the length, and asks the port six times. Both randomness ports are implemented in one driven adapter module. `QuestWorlds.DiceRoller` is renamed `QuestWorlds.Randomness`, and it implements `Resolution.IAmADiceRoller` and `Session.IAmARandomSource`.**

Six decisions, each with its reason.

### D1. The port makes a single uniform choice

```csharp
namespace QuestWorlds.Session;

/// <summary>
/// Makes choices the application cannot predict. Implemented by a driven adapter;
/// QuestWorlds.Session declares this port and implements none of it.
/// </summary>
/// <remarks>
/// Session ids are the only barrier to joining someone else's game, so a production
/// implementation must be cryptographically strong: no caller may be able to predict
/// a choice from earlier ones. A predictable implementation is acceptable only as a test double.
/// </remarks>
public interface IAmARandomSource
{
    /// <summary>Returns an integer chosen uniformly from 0 (inclusive) to <paramref name="exclusiveMax"/> (exclusive).</summary>
    int Next(int exclusiveMax);
}
```

*Why an index, not bytes*: bytes would force `Session` to turn them into a choice, and the obvious way to do that, `b % 31`, is what the code does today. It is biased: 256 is not a multiple of 31, so the first eight letters come up more often than the rest. An index from `[0, n)` is the choice `Session` actually needs, and `RandomNumberGenerator.GetInt32` provides it without bias.

*Why not the whole id* (`IAmASessionIdGenerator.Generate()`): the adapter would then own the format, which is a product rule (*Forces*). A test double would have to invent ids, and nothing would stop it inventing ones the product forbids. See *Alternatives Considered*.

*Why the strength requirement is in the doc comment*: it is a contract the type system cannot express. ADR-0007 states the store's copy semantics the same way, in the doc comment on `GetAsync` ("The result may be a copy").

### D2. `SessionIdGenerator` stays in `Session`, without its interface

```csharp
internal class SessionIdGenerator(IAmARandomSource random)
{
    private const string ALPHABET = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int ID_LENGTH = 6;

    public string Generate() =>
        new(Enumerable.Range(0, ID_LENGTH).Select(_ => ALPHABET[random.Next(ALPHABET.Length)]).ToArray());
}
```

It still **knows** the format and still **does** the generating. It **delegates** the unpredictable choice. `ISessionIdGenerator` is deleted, because it was internal and had a single implementation. Per the design principles: *for internal classes, only provide an interface if there is optionality*. The optionality now sits at the port, one level down. `SessionCoordinator` takes `SessionIdGenerator` directly.

### D3. One randomness adapter module: `DiceRoller` is renamed `QuestWorlds.Randomness`

The module implements both of the app's randomness ports. Each has its own internal class:

| Class | Implements | Uses | Why that generator |
|---|---|---|---|
| `DiceRoller` | `Resolution.IAmADiceRoller` | `Random.Shared` | Dice must be fair, not secret. Nothing is protected by a roll being unpredictable to an attacker. This is unchanged from today. |
| `CryptographicRandomSource` | `Session.IAmARandomSource` | `RandomNumberGenerator.GetInt32` | Ids must be unguessable (D1). This is the same generator as today, used without the modulo bias. |

*Why one module*: this follows ADR-0010's rule that one technology, the runtime's random number generators, goes in one adapter module. That module implements every port the technology serves, just as `SqliteSessionStore` implements both storage ports. It also keeps the module count where ADR-0012 left it.

*Why rename*: a module called `DiceRoller` that also secures session ids would describe half of what it does. The README already carries one such note ("Both stores hold contest frames as well as sessions, which the name does not say"). Adding a second would mean doing on purpose what that note apologises for.

*Why two classes, not one class implementing both ports*: `SqliteSessionStore` implements both of its ports in one class because they share a unit of work (ADR-0010). These two share nothing, not even a generator. Each class implements one role.

The module references `Resolution` and `Session`, both App modules, so R6 passes. It declares no public interface, so R4 passes, and it implements two driven ports, so R5 passes.

### D4. Registration follows the store precedent

`AddRandomnessModule()` replaces `AddDiceRollerModule()` and registers both ports. `AddSessionModule()` stops registering an id generator implementation. It registers `SessionIdGenerator` and `SessionCoordinator`, and leaves `IAmARandomSource` to the host.

A host that forgets the randomness module gets a container that fails at startup, naming `IAmARandomSource`. This is the same `ValidateOnBuild` behaviour ADR-0008 D3 relies on for a forgotten store. `SessionModule.CreateCoordinator(store)` becomes `CreateCoordinator(store, random)`, for the same reason ADR-0008 D6 gave for the store parameter: the module implements none of its ports, so it cannot supply a default.

### D5. Session ids become fair; nothing visible changes

`GetInt32` removes the modulo bias, so every character of the alphabet is now equally likely. Ids keep the same length and alphabet. Players can't see any difference, and `Session.Tests`' format and distinctness tests pass unchanged. This is a behaviour change only in the statistical sense, and it is the one the cryptographic generator was presumably chosen to give.

### D6. `Session`'s tests gain a deterministic test for the format

The format tests keep driving the coordinator against the real `CryptographicRandomSource`. Like `InMemorySessionStore`, it is a real module, so `Session.Tests` references `QuestWorlds.Randomness`. A new test uses a fixed `IAmARandomSource` double (a double for *another module*, which `testing.md` permits) to state the mapping with evident data. For example: a source that always answers 0 yields `"AAAAAA"`, and one that always answers 30 yields `"999999"`. The format rule then has an exact executable statement, where today it has only a probabilistic one.

### Architecture Overview

```mermaid
flowchart LR
  subgraph App
    SC["SessionCoordinator<br/>Session"] --> SIG["SessionIdGenerator<br/>Session · knows the format"]
    SIG --> RS["IAmARandomSource<br/>Session · driven port"]
    CC["ContestCoordinator<br/>Contest (ADR-0012)"] --> DRP["IAmADiceRoller<br/>Resolution · driven port"]
  end
  subgraph Driven["QuestWorlds.Randomness (was DiceRoller)"]
    CRS["CryptographicRandomSource<br/>RandomNumberGenerator"]
    DR["DiceRoller<br/>Random.Shared"]
  end
  CRS -. implements .-> RS
  DR -. implements .-> DRP
```

### Key Components

| Component | Module | Stereotype | Responsibilities |
|---|---|---|---|
| `IAmARandomSource` | Session | role (driven port) | Make a uniform choice the app cannot predict |
| `SessionIdGenerator` | Session | service provider | **knows** the id format. **Does** compose an id from six choices. |
| `SessionCoordinator` | Session | coordinator (unchanged role) | Gets its id from `SessionIdGenerator` |
| `CryptographicRandomSource` | Randomness | interfacer | **does** the unguessable choice |
| `DiceRoller` | Randomness | interfacer | **does** the fair roll (unchanged, moved with its module) |

### Coupling

Measured after ADR-0012 and this ADR together:

| Module | Ce | Ca | I | Change |
|---|---|---|---|---|
| Session | 0 | 5 | 0.00 | Ca +1 (Randomness). Ce stays 0. |
| Resolution | 1 | 4 | 0.20 | `Randomness` replaces `DiceRoller` as a dependant |
| **Randomness** | **2** | **1** | **0.67** | was DiceRoller (Ce 1, I 0.50). It now also references `Session`. |
| Web | 8 | 0 | 1.00 | unchanged: `Randomness` replaces `DiceRoller` |

The two stores, also at Ce 2 and I 0.67, are the only other driven adapters, and Randomness matches their profile.

### Technology Choices

- **`System.Security.Cryptography.RandomNumberGenerator.GetInt32(int)`** for the random source. It is inbox, cryptographically strong and unbiased.
- **`System.Random.Shared`** for dice. This is unchanged.

No packages are added.

### Implementation Approach

Structural before behavioural, per *Tidy First*:

1. **Structural.** Rename `QuestWorlds.DiceRoller` to `QuestWorlds.Randomness`, and its test project to `QuestWorlds.Randomness.Tests`. Update the namespace, `AddDiceRollerModule` → `AddRandomnessModule`, `QuestWorlds.slnx`, `Web`'s references, and the README. Every test passes unchanged. This rename comes after ADR-0012's dice-port move, so it renames a module that already conforms.
2. **Behavioural, test-first.** Add `IAmARandomSource` to `Session`, and the deterministic format test (D6), red. Make `SessionIdGenerator` use the port, delete `ISessionIdGenerator`, and change `CreateCoordinator`'s signature. R2 goes green for `Session`.
3. **Behavioural.** Add `CryptographicRandomSource` to `Randomness`, with a test that its answers stay in range. Register it in `AddRandomnessModule()`. `Session.Tests` references `Randomness`, and `Web.Tests`' resolve-all-interfaces test gains `IAmARandomSource`.
4. Update the README's module table: `Randomness` replaces `DiceRoller`, and its purpose reads *"Supplies the app's randomness: dice rolls and session-id choices"*. Add a superseded-in-part note to ADR-0006's status.

## Consequences

### Positive

- `Session` does no I/O. Its id format is stated exactly by a deterministic test, not only probabilistically.
- The id format stays a product rule held in one place, the module ADR-0002 gave it to.
- Session ids lose their modulo bias, so all characters are equally likely.
- The randomness of the whole app is in one adapter module, named for what it supplies, and the module count doesn't grow.
- Adapter grouping now follows a single rule throughout: one technology, one module, every port it serves.

### Negative

- **A module rename.** It touches `DiceRoller`'s project, namespace, test project, the solution file, `Web` and the README, and it reverses ADR-0006's naming. It is mechanical, but it is churn.
- **`SessionModule.CreateCoordinator` changes signature**, which breaks a public API. Its one caller is a test.
- **One module now holds two generators of different strengths.** A future reader might "simplify" `DiceRoller` onto the cryptographic source, which is harmless, or `CryptographicRandomSource` onto `Random`, which is a security regression. The class names, D3's table and the port's doc comment are the guard. A test cannot tell a strong generator from a weak one.
- **`Session.Tests` references the randomness adapter**, as it already references `InMemorySessionStore`.

### Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Someone backs `IAmARandomSource` with `Random`, making ids guessable | The port's contract states the requirement (D1). The class is named for its strength, and that name is what a reviewer sees in the diff. R2 does not apply to adapters, so this cannot be enforced mechanically. That limit is stated here deliberately rather than claimed away. |
| The rename breaks something not covered by tests (docs, the talk's slides) | The README and ADR-0006 are updated in the same change (Implementation step 4). The slides are outside the repository, so the commit message calls out the rename. |
| Six calls to `GetInt32` cost more than one `Fill` | The cost is microseconds per session created. Sessions are created by hand, one per game. |

## Alternatives Considered

**Port returns the whole id (`IAmASessionIdGenerator`).** This is the smallest change: make the existing interface public, rename it, and move the class to an adapter. It would also match `IAmADiceRoller`'s shape, where the port returns a domain value. It was rejected because the format is a product rule (ADR-0002) and would leave the app. The two ports really are different. A d20 roll *is* the unit of unpredictability, and nothing about it needs deciding. A session id is six unpredictable choices composed under a rule the app owns. Each port is as thin as its I/O, and that is why their shapes differ.

**Port supplies random bytes (`Fill(Span<byte>)`).** This keeps today's call almost unchanged. It was rejected because it pushes the bytes-to-choice conversion onto `Session`, and the obvious conversion is the biased one in use today (D1).

**A new module (`QuestWorlds.SessionIdRandomSource`) beside `DiceRoller`.** It needs no rename and touches less. It was rejected because it breaks the one-technology-one-module rule ADR-0010 set, and it adds a module, which the README's granularity apology argues against. It would be the right call if the two generators ever needed to be deployed or replaced independently. Nothing suggests they will.

**Widen `DiceRoller` without renaming it.** This is the least churn, but the module's name would describe half its job. The README already apologises once for a name that undersells a module, and adding a second such apology on purpose is worse.

**One generic `IAmARandomSource` shared by dice and ids.** One port for all randomness is attractive. But it needs a shared module that both `Resolution` and `Session` reference. That would be a "shared kernel" this solution doesn't have, and it would end `Session`'s efferent coupling 0. ADR-0012 also made the dice port domain-shaped on purpose.

**`TimeProvider`-style framework abstraction.** .NET has no inbox randomness abstraction comparable to `TimeProvider`. If one arrives, `CryptographicRandomSource` would be the natural adapter over it.

## References

- Requirements: [specs/0003-architecture-tests/requirements.md](../../specs/0003-architecture-tests/requirements.md), covering FR2, FR4, FR5, AC9, violation V2, and the *Open question for the design*
- Related ADRs:
  - [ADR-0011](0011-architecture-test-mechanism.md): R2, R4, R5 and R6, which this ADR satisfies
  - [ADR-0012](0012-contest-driving-port.md): the dice port this module now implements under its new name
  - [ADR-0002](0002-session-management.md): the id format, which stays with `Session`
  - [ADR-0006](0006-diceroller-module.md): **partly superseded**. The module is renamed and gains a second port.
  - [ADR-0008](0008-session-store-module-composition.md) D3 and D6: fail-at-startup registration, and the `CreateCoordinator` parameter pattern
  - [ADR-0010](0010-contest-frame-storage-port.md): one technology, one adapter module
- External references: [`RandomNumberGenerator.GetInt32`](https://learn.microsoft.com/dotnet/api/system.security.cryptography.randomnumbergenerator.getint32)
