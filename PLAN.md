# The Case That Fights Back: plan

Status: **approved.** Milestones 1 to 5 are built, with sound effects, music, lifelike voices, hints and play away from home (through Tailscale) added. Writing cases and the fairness test have been tested with a stand-in for Claude, not yet with the real one. Milestone 6 is proposed in [PRODUCTION.md](PRODUCTION.md).
This covers how I would build your brief, and the choices the brief left open. It does not repeat the brief.

## 1. Decisions

1. **Visual direction: A, Lamplight Desk.** Direction B stays in section 6 for reference only.
2. **Code lives in a private GitHub repository.** I push each milestone; you pull it to your computer and run it there, so your phone can reach it over your Wi-Fi.

## 2. Architecture

```
Phone browser ── HTTP + streamed replies ── Game.Api ── Game.Core   rules, validator, saves' data model
 (web/, React)                                 │
                                               └────── Game.AI     all Claude calls, behind interfaces
                                                                    (fakes used in tests)
Disk: data/cases/<id>/
```

| Part | Choice |
|---|---|
| Backend | .NET 10, the current LTS (supported to November 2028), ASP.NET Core, xUnit |
| Frontend | React 19, TypeScript, Vite 8; plain CSS and SVG; fonts bundled, so nothing loads from third parties |
| Claude | Official `Anthropic` NuGet package, using streaming, structured outputs and prompt caching |
| Run command | `./play` (Mac/Linux) or `play.cmd` (Windows): builds, starts, prints the phone address and a QR code. Your computer needs the .NET 10 SDK and Node |

**Models per role**, set in `appsettings.json`. IDs and prices are from Anthropic's docs, checked 28 December 2026.

| Role | Default | Price per million tokens, in / out | Why |
|---|---|---|---|
| Case author, plot reviewer | `claude-opus-5-6` | $4 / $20 | Plot logic matters most here |
| Suspects, AI detectives | `claude-sonnet-5-6`, low effort | $2 / $10 | Listed as faster than Opus, and you wait on every reply |
| Clerk (reads each sentence before you do) | `claude-haiku-5-5` | $0.10 / $0.50 | Tiny job for each sentence |

These Opus and Sonnet models always think briefly before speaking. The portrait shows the suspect considering, so the pause reads as part of the scene. Opus 5.6 also requires Anthropic's 30-day data retention.

## 3. Data model

**Hidden truth, frozen after validation**
- `Truth`: victim, killer, motive, method, minute-by-minute `Movement`s (person, room, from, to) and `Event`s.
- `FloorPlan`: rooms and walking times. Hand-made plans, named and dressed by the AI, so the map always draws properly and travel times are always checkable.
- `Suspect`: public profile, personality, `Knowledge` (each item points to an event they saw, did or heard), `Lie`s, and an **opening statement**.
- `Lie`: false claim, reason, the evidence that exposes it, the text for each stage, and whether it is important.
- `Evidence`: the truth event it came from, room, how it is obtained, what a close look reveals, and any innocent explanation.

**Player progress**
- `Progress`: discovered items, transcripts, lie stages, timeline entries, board, accusation, and the IDs of actions already handled.

**On disk**

| File | Contents |
|---|---|
| `truth.SPOILER.json` | Everything hidden. **Don't open** |
| `generation.SPOILER.log` | Validator and reviewer details. **Don't open** |
| `progress.json` | Your save. It holds only what you've discovered or done |

Saves are written to a temporary file and then swapped in, so a crash can't leave a half-written save. `data/` is never committed to git.

## 4. Game rules the brief leaves open

- **Finding evidence.** Some evidence is on file at the start. The rest comes from searching rooms on the map, inspecting an item closely, or breaking a lie. These are all taps handled by game code. **No essential clue ever depends on what an AI suspect happens to say.**
- **Lies are on the record.** Each suspect's opening statement contains their important lies, so there is always something concrete to disprove.
- **Breaking a lie:**
  1. Present evidence that exposes it → **denial**.
  2. Tap "Press the point" → **partial admission**.
  3. Present a second supporting item → **the truth about that lie**.

  Minor lies need only the first two steps. The killer admits the lie, never the murder.
- **Wrong evidence** gets an in-character shrug. It costs nothing and gives no hint.
- **Questions are unlimited** in normal play. The score notes how many you used, as a small factor.
- **Timeline.** Statements appear as *claimed*; evidence and broken lies appear as *proven*. Only the opening statements count as claims; what suspects say in conversation is not added.
- **Accusation is one attempt.** Choose from several plausible motives and methods. Score out of 100: killer 40, motive 20, method 20, evidence 20. The reveal plays either way.

## 5. Keeping it fair, secret and reliable

**Generation.** Truth → knowledge → lies → evidence, one call each. Code works out who could have seen whom from the movements; the AI only writes it up. A failed check goes back to the step that caused it (up to 3 repairs per step, 2 full restarts), then stops with a clear message. Progress is shown while you wait, and you can close the browser meanwhile.

**Solvability check, in code.** The validator plays every possible search, inspection and presentation, then confirms:
- all essential evidence is reached;
- the evidence points to one killer, and still does if any single clue is removed;
- every red herring's innocent explanation can be found.

**No leaks**
- API responses are built from separate player-view types. Hidden types cannot be sent.
- IDs are random, so none can hint at guilt. Undiscovered evidence isn't listed or named; you only know there are ten.
- Tests play the sample case and search every response, including errors and streams, for every string still hidden at that moment.
- The reveal endpoint refuses until you have accused someone.
- Logs show error codes and counts only, never case content or the API key.

**Suspects**
- Each prompt is built from one suspect's own file, with a test that nothing from anyone else's hidden file appears in it.
- Your text is always passed as spoken dialogue. Stage changes come through a separate instruction channel that your text can't reach.
- Replies are released sentence by sentence. Code checks each one for wording from secrets that are still locked, for a murder confession and for talk about prompts, and swaps in a deflection if one slips. The clerk then looks for what fixed rules can't see, such as a bare "Yes" to the right question or an invented fact. If the clerk can't be reached, the sentence passes on the fixed rules alone and the log says so.

**Lost connections.** Every action carries an ID made on the phone. The server finishes and saves a reply even if the phone disconnects, and a retry with the same ID returns the saved reply instead of asking again.

## 6. Visual direction: A chosen

### A. Lamplight Desk (chosen)
You are at a desk at 2 a.m. Manila folders, clipped photos and typed statements lie in one pool of warm light on dark wood.

- **Colour:** near-black walnut `#14110E`, aged paper `#D9C7A0`, lamp cream `#E9DCC0`, string red `#D2553F`
- **Type:** typewriter for labels, a book serif for reading
- **Portraits:** ink drawings with soft wash shading, clipped to the file
- **Motion:** papers slide and settle; the lamp dips when a lie breaks
- **For:** the warmest and most tactile; instantly reads as a case file
- **Against:** the more familiar detective look; paper textures and shadows are heavier on a phone and use up space at 390px

### B. Night Print (not chosen)
The case is told in bold linocut prints: shapes carved out of black, with one colour of light. **Light means knowledge.** Unsearched rooms and unbroken lies stay in shadow, and what you prove gets lit.

- **Colour:** ink `#0D0F14`, bone `#EFE9DC`, sodium yellow `#F2B705` for what's proven, red `#E5484D` for string and exposed lies only
- **Type:** heavy condensed headings, a very legible sans for reading
- **Portraits:** half-face shadows with carved highlights; the shadow shifts with mood and splits when a lie breaks
- **Motion:** prints pull off the block; evidence slides from a black envelope; string snaps tight
- **For:** distinctive, sharp and light as SVG; expressions stay readable at small sizes; the lighting carries game information
- **Against:** starker than a paper folder; needs ink grain and uneven edges to feel handmade

```
A  ┌──────────────────────┐   B  ┌──────────────────────┐
   │ ▒ CASE FILE No. 014 ▒│      │ ████████▓▓░          │
   │ ┌───────┐ typed      │      │ ██████▓▓░  THE       │
   │ │ photo │ statement  │      │ █████▓░ ●  WITNESS   │
   │ └──📎───┘ on manila  │      │ ██████▓░  ‿          │
   │ "I never left the    │      │ "I never left the    │
   │  dining room."       │      │  dining room."       │
   │ [Present]  [Ask... ] │      │ [Present]  [Ask... ] │
   └──────────────────────┘      └──────────────────────┘
```

In both, main text contrast is at least 10:1, and colour is never the only signal. Portraits and evidence are assembled from hand-drawn SVG parts. The AI picks from a fixed list of features, never tied to guilt, so generated cases look as finished as the sample.

## 7. Screens

**Bottom bar inside a case:** Suspects · Evidence · Board · Timeline · Accuse. Cases and Briefing sit in the top bar.

| Screen | Main decision |
|---|---|
| Cases | Resume is the biggest button; new cases show generation progress |
| Briefing | Victim, opening facts, and the tappable location map used for searching |
| Suspects | Four portraits with status, such as "statement on file" or "story changed" |
| Interrogation | Portrait on top, a transcript styled as a record rather than chat bubbles, input fixed above the keyboard |
| Evidence | Card grid; open one to zoom, turn it over and inspect marked details |
| Board | Drag, pinch, tap two items to tie string; switch to list view |
| Timeline | One vertical evening, filterable by person, claimed or proven |
| Accusation | Four steps, then a deliberate hold-to-confirm |
| Reveal | Lit reconstruction on the map, then score, lies and missed clues |

On desktop, Interrogation and Evidence sit side by side and the bar moves to the left edge.

## 8. Risks

| Risk | What I'll do |
|---|---|
| A suspect says too much or invents a fact | Isolated prompts, the sentence check, and scripted attack tests. Can't be made impossible, so nothing essential depends on their words |
| Generated cases are valid but dull | Reviewer scores motive and surprise too; the fairness report shows which clues do the work |
| iPhone keyboard covers the input | Size the screen to the visible area. Emulation can't fully prove this, so it's the first thing to try on your phone in milestone 2 |
| Phone can't connect | README covers firewall prompts and guest Wi-Fi. Plain HTTP also disables some browser features; I'll avoid relying on them |
| Others on your Wi-Fi could open the game and spend credit | Accepted until milestone 6. Set a monthly limit in the Claude Console |
| I spoil a case for you | Solutions stay in `.SPOILER` files, including the sample case's. I won't mention them in chat or screenshots |
| Claude declines a request (crime theme) | Non-graphic wording, automatic fallback model, then a clear retry message |

## 9. Estimated API cost

These are calculated from list prices and assumed message sizes, not measured. I'll replace them with real numbers in milestones 3 to 5.

| Item | Estimate |
|---|---|
| Generate one case | $1–3, depending on repairs |
| Play one case, about 60 questions | about $0.15 to $0.50 (first three real replies: $0.0073 together) |
| Fairness test, 5 attempts of 40 questions | $2–4; shows its own estimate and asks first |
| Milestones 1 and 2, and all automated tests | $0, no key needed |

## 10. Milestones

I stop for your feedback after each one.

| # | You get | Finished when |
|---|---|---|
| 1 | Data model, validator, hand-written sample case | Tests pass; deliberately broken cases are each rejected for the right reason |
| 2 | Full sample case on your phone, scripted suspects | Played start to finish; screenshots at 390px and desktop; leak, reload and retry tests pass |
| 3 | AI suspects | Isolation, leak, attack and lie-stage tests pass; real cost per question measured |
| 4 | Generated cases | Several cases pass validation and review, with solutions kept from both of us |
| 5 | AI detectives and fairness report | 5-attempt report, cost confirmation first |
| 6 | Hosting proposal, then deployment if you want it | Options and prices approved before anything goes online |
