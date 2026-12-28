# The Case That Fights Back

A mobile-first detective game. Interrogate four suspects, examine the evidence, and accuse one of them.
The design is in [PLAN.md](PLAN.md).

**Status:** milestone 1 of 6. The case model, validator and sample case exist. There is nothing to play yet;
the phone version arrives in milestone 2.

## Spoilers

Files with `SPOILER` in their name contain solutions. That includes `cases/sample/truth.SPOILER.json`, so avoid
opening it (or browsing its commit) if you want to play the sample case.

## Setup

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). No API key is needed yet.

```
dotnet test
dotnet run --project src/Game.Api -- validate cases/sample
```

The second command prints `Valid`, or error codes without giving anything away.
