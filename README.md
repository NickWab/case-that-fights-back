# The Case That Fights Back

A mobile-first detective game. Interrogate four suspects, examine the evidence, and accuse one of them.
The design is in [PLAN.md](PLAN.md).

**Status:** milestone 5 of 6. Two hand-written cases come with the game. With an API key, AI also writes new cases, and
the suspects answer anything you type. Without one, the hand-written cases are playable with scripted suspects who only
know certain topics. What could come next is in [SUGGESTIONS.md](SUGGESTIONS.md) and [PRODUCTION.md](PRODUCTION.md).

## Setup

Install these two:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22 or newer](https://nodejs.org)

### Turn on AI suspects and new cases (optional)

1. Create an API key at [platform.claude.com](https://platform.claude.com) and add some credit. Set a low monthly
   spending limit too, because anyone on your Wi-Fi can open the game.
   If the Console asks where your code runs, choose **Somewhere else**; the other choices don't give you a key.
2. In the terminal you will start the game from, set the key.

   macOS and Linux: run this, then paste the key and press Enter (nothing shows as you paste).
   ```
   read -rs ANTHROPIC_API_KEY && export ANTHROPIC_API_KEY
   ```
   Windows PowerShell: run this, then copy the key in your browser. It picks the key up from the clipboard.
   ```
   while ("$(Get-Clipboard)".Trim() -notlike "sk-ant-*") { Start-Sleep 1 }; $env:ANTHROPIC_API_KEY = "$(Get-Clipboard)".Trim(); "Key saved, length $($env:ANTHROPIC_API_KEY.Length)"
   ```
3. Start the game from the same window. It prints which kind of suspects you have.

The key is forgotten when you close the window. The game reads it on the server only, and never saves, logs or sends it
to the phone. Don't put it in a file in this folder.

To play with the script even though a key is set, add `--Suspects scripted`. The models are set in `appsettings.json`.

### Cost

| | |
|---|---|
| Scripted suspects | free |
| Writing a new case | estimated $0.80 to $1.90; the first real case cost $0.88. The game shows the estimate and asks first |
| Fairness test | estimated $2.00; the first real run cost $0.57. It shows the estimate and asks first |
| AI suspects, about 60 questions | about $0.15 to $0.50; the first three real replies cost $0.0073 together, and later ones cost a little more as the conversation grows |

The game logs what it has spent after every reply. Writing a case stops at `MaxCaseCost` in `appsettings.json` ($4.00).
New cases are written by Claude Opus 5.6, which requires that Anthropic may keep the requests for 30 days.

## Play

```
./play          # macOS and Linux
play.cmd        # Windows
```

It builds the game, starts it, and prints an address and a QR code. Open either on a phone that is on the same Wi-Fi.
The first run downloads packages, so it needs the internet; after that the game works without it.

To use another port, add `--Port 5090`.

### New cases

Tap **Write a new case** on the first screen and choose a place. It takes several minutes and carries on if you close the
phone's browser, as long as the game keeps running on the computer. The game itself works out who was where, what each clue
proves and how each lie breaks. AI then turns that into a story, code checks it, and a second AI reads it for plot holes. A
story that can't be put right is thrown away, which still costs what was spent on it.

Stuck? The button under the suspects gives a hint for 3 points.

### If the phone can't connect

- **Firewall:** allow the connection when your computer asks. On Windows, choose *Private networks*.
- **Guest Wi-Fi** often stops devices from seeing each other. Use the main network.
- **VPN:** switch it off on both devices.
- **More than one network** (Docker, a virtual machine): the printed address may be the wrong one. Use the address your
  computer shows in its Wi-Fi settings, followed by `:5080`.
- Type the address with `http://`, not `https://`.

### Play away from home

The computer stays at home with the game running, and the phone reaches it through [Tailscale](https://tailscale.com),
a private link between your own devices. It is free for personal use, and nothing is opened to the internet.

1. Install Tailscale on the computer and on the phone. Sign in to the **same account** on both.
2. Start (or restart) the game. It now prints an **Away from home** address, and the QR code opens that one.
3. **Test it before you leave:** switch off Wi-Fi on the phone, switch Tailscale on, and open the address.

Leave the game's window open. The computer won't go to sleep by itself while the game runs, but closing a laptop's lid,
signing out or a restart for updates still stops it. Locking the screen is fine.

If it works on Wi-Fi but not through Tailscale, the computer's firewall is probably blocking it. Allow the game on
public networks too, or run `tailscale serve --bg 5080` on the computer and open the `https://` address it prints.

### Sound, music and voices

All three are off at first. Switch them on at the bottom of the first screen, or with the speaker button inside a case.
Voices are made on your own computer by [Kokoro](https://github.com/k2-fsa/sherpa-onnx), an open voice model, so they cost nothing and nothing you hear leaves the house. The first start downloads it once (350 MB, into `data/voices`), and carries on where it stopped if the connection drops or you restart the game. While that runs, or if it can't, your phone uses its own voices. To always use the phone's, set `NaturalVoices` to `false` in `appsettings.json`.
Some browsers send the text to their maker to be spoken.

Anyone on your Wi-Fi can open the game. There is no password until milestone 6.

## Progress

Every action is saved as it happens, in `data/`. Close the browser or stop the game whenever you like. If the connection
drops, the game retries by itself, then offers a **Try again** button. A retry never asks a question twice.

## Spoilers

Files with `SPOILER` in their name contain solutions. They are in every folder under `cases/` and `data/cases/`, and `data/`
itself holds the notes from writing a case and the transcripts of the checks. Avoid opening them (or browsing their
commits) if you want to play the case. Saved games in `data/` can give things away too.

## Development

```
dotnet test                                                # all tests, no network or key needed
dotnet run --project src/Game.Api -- validate cases/sample # "Valid", or error codes that give nothing away
dotnet run --project src/Game.Api -- interview-check       # tests the real AI suspects; shows the cost and asks first
dotnet run --project src/Game.Api -- fairness-test         # AI detectives play your newest case; shows the cost and asks first
```

`interview-check` needs the API key. It asks every suspect ordinary questions and trick questions, breaks one lie each,
and reports leaks, invented facts, waiting time and cost as numbers only.

`fairness-test` sends five AI detectives through a case with 30 questions each. They can do only what a player can. It
reports how many found the killer, questions used and clues missed, without naming anything. Add a folder name from
`cases/` or `data/cases/` to choose a case, and `--Questions 20` to change the limit.

For live reloading, run `dotnet run --project src/Game.Api` and, in `web/`, `npm run dev`.
