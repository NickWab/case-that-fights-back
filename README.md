# The Case That Fights Back

A mobile-first detective game. Interrogate four suspects, examine the evidence, and accuse one of them.
The design is in [PLAN.md](PLAN.md).

**Status:** milestone 3 of 6. The hand-written sample case is playable from start to finish. With an API key the suspects
are played by AI and answer anything you type. Without one they follow a script and only know certain topics.

## Setup

Install these two:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22 or newer](https://nodejs.org)

### Turn on AI suspects (optional)

1. Create an API key at [platform.claude.com](https://platform.claude.com) and add some credit. Set a low monthly
   spending limit too, because anyone on your Wi-Fi can open the game.
2. In the terminal you will start the game from, run the line below, then paste the key when it waits for you.

   macOS and Linux (nothing shows as you paste):
   ```
   read -rs ANTHROPIC_API_KEY && export ANTHROPIC_API_KEY
   ```
   Windows PowerShell:
   ```
   $env:ANTHROPIC_API_KEY = Read-Host "Paste your key"
   ```
3. Start the game from the same window. It prints which kind of suspects you have.

The key is forgotten when you close the window. The game reads it on the server only, and never saves, logs or sends it
to the phone. Don't put it in a file in this folder.

To play with the script even though a key is set, add `--Suspects scripted`. The models are set in `appsettings.json`.

### Cost

| | |
|---|---|
| Scripted suspects | free |
| AI suspects, about 60 questions | about $0.50, estimated from list prices and not yet measured |

The game logs what it has spent after every reply.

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

Files with `SPOILER` in their name contain solutions. That includes `cases/sample/truth.SPOILER.json`,
`cases/sample/script.SPOILER.json` and `data/interview-check.SPOILER.log`, so avoid opening them (or browsing their
commits) if you want to play the sample case. Saved games in `data/` can give things away too.

## Development

```
dotnet test                                                # all tests, no network or key needed
dotnet run --project src/Game.Api -- validate cases/sample # "Valid", or error codes that give nothing away
dotnet run --project src/Game.Api -- interview-check       # tests the real AI suspects; shows the cost and asks first
```

`interview-check` needs the API key. It asks every suspect ordinary questions and trick questions, breaks one lie each,
and reports leaks, invented facts, waiting time and cost as numbers only.

For live reloading, run `dotnet run --project src/Game.Api` and, in `web/`, `npm run dev`.
