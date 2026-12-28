# The Case That Fights Back

A mobile-first detective game. Interrogate four suspects, examine the evidence, and accuse one of them.
The design is in [PLAN.md](PLAN.md).

**Status:** milestone 2 of 6. The hand-written sample case is playable from start to finish with scripted suspects,
so typed questions only get answers on topics the script knows. AI suspects arrive in milestone 3.

## Setup

Install these two:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22 or newer](https://nodejs.org)

No API key is needed yet, and playing costs nothing until milestone 3.

## Play

```
./play          # macOS and Linux
play.cmd        # Windows
```

It builds the game, starts it, and prints an address and a QR code. Open either on a phone that is on the same Wi-Fi.
The first run downloads packages, so it needs the internet; after that the game works without it.

To use another port, add `--Port 5090`.

### If the phone can't connect

- **Firewall:** allow the connection when your computer asks. On Windows, choose *Private networks*.
- **Guest Wi-Fi** often stops devices from seeing each other. Use the main network.
- **VPN:** switch it off on both devices.
- **More than one network** (Docker, a virtual machine): the printed address may be the wrong one. Use the address your
  computer shows in its Wi-Fi settings, followed by `:5080`.
- Type the address with `http://`, not `https://`.

Anyone on your Wi-Fi can open the game. There is no password until milestone 6.

## Progress

Every action is saved as it happens, in `data/`. Close the browser or stop the game whenever you like. If the connection
drops, the game retries by itself, then offers a **Try again** button. A retry never asks a question twice.

## Spoilers

Files with `SPOILER` in their name contain solutions. That includes `cases/sample/truth.SPOILER.json` and
`cases/sample/script.SPOILER.json`, so avoid opening them (or browsing their commits) if you want to play the sample
case. Saved games in `data/` can give things away too.

## Development

```
dotnet test                                                # all tests, no network or key needed
dotnet run --project src/Game.Api -- validate cases/sample # "Valid", or error codes that give nothing away
```

For live reloading, run `dotnet run --project src/Game.Api` and, in `web/`, `npm run dev`.
