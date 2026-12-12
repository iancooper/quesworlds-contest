# QuestWorlds.Randomness

Driven adapter that supplies the application's randomness: dice rolls and session-id choices.

## Overview

This module is a driven adapter (role `DrivenAdapter`). It implements two ports the app owns: `IAmADiceRoller` (declared in `Resolution`) and `IAmARandomSource` (declared in `Session`). It isolates randomness to the edge of the system, so the app stays free of `Random` and `RandomNumberGenerator` and is easily tested (ADR-0013).

## Architecture

```
┌──────────────────────────────────┐
│     QuestWorlds.Randomness       │
│                                  │
│  DiceRoller : IAmADiceRoller     │
│  - Roll() → DiceRolls            │
│                                  │
│  CryptographicRandomSource       │
│    : IAmARandomSource            │
│  - Next(exclusiveMax) → int      │
└──────────────────────────────────┘
```

## Key Types

| Type | Description |
|------|-------------|
| `DiceRoller` | Internal implementation of `IAmADiceRoller`, which `Resolution` declares |
| `CryptographicRandomSource` | Internal implementation of `IAmARandomSource`, which `Session` declares; uses `RandomNumberGenerator` and chooses only within range |
| `RandomnessModule` | Factory for creating a dice roller without DI |
| `ServiceCollectionExtensions` | `AddRandomnessModule()` registers both ports |

## Responsibilities

**Role**: Driven adapter (Randomness)

- **Knowing**: Valid D20 range (1-20)
- **Doing**: Generate random dice rolls for both player and resistance
- **Deciding**: Nothing (pure randomness). The session id format stays in `Session`; this module only chooses

## Usage

### With Dependency Injection

```csharp
services.AddRandomnessModule();

// Then inject IAmADiceRoller where needed
public class MyService(IAmADiceRoller diceRoller)
{
    public void DoSomething()
    {
        var rolls = diceRoller.Roll();
        // rolls.PlayerRoll and rolls.ResistanceRoll contain 1-20 values
    }
}
```

### Without Dependency Injection

```csharp
var diceRoller = RandomnessModule.CreateRoller();
var rolls = diceRoller.Roll();
```

## Design Decisions

- Dice use `Random.Shared` which is thread-safe in .NET 6+; session-id choices use `RandomNumberGenerator`, because a session id must not be guessable
- Returns a `DiceRolls` value object (defined in Resolution module) containing both roll results
- The module is intentionally minimal - it has a single responsibility

## Related ADRs

- [ADR-0013: Randomness Driven Adapters](../../docs/adr/0013-randomness-driven-adapters.md)
- [ADR-0011: Architecture Test Mechanism](../../docs/adr/0011-architecture-test-mechanism.md)
- [ADR-0006: DiceRoller Module](../../docs/adr/0006-diceroller-module.md) - Superseded in part
- [ADR-0004: Resolution Module](../../docs/adr/0004-resolution-module.md) - Consumes the DiceRolls output
