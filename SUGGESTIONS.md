# How to make the game better

Ordered by how much I expect each one to add for the work it takes. No spoilers here. "Small" is an hour or two of my
time, "medium" an evening, "large" several.

## Do these first: they need real use

1. **Generate three cases and run the fairness test on each** (small, about $10 in API costs). The case writer has been
   tested with a stand-in, never with Claude. The first real cases will show what the instructions need. Read the fairness
   report first, play the case, and only then open `data/new-case.SPOILER.log`.
2. **Play one case on your phone from start to finish** and note every moment you hesitate. I can only test on a simulated
   phone, so touch feel, the real keyboard, battery use and how the voices sound are yours to judge.
3. **Tune the suspects from real transcripts** (small). `interview-check` measures leaks and invented facts.
   What it can't measure is whether they are fun to talk to.

## Playing

4. **Difficulty levels** (medium). Easy: three suspects and fewer herrings. Hard: a limited number of questions, or an
   important lie that needs three pieces of evidence. The game builds each case's skeleton itself, so this is mostly rules.
5. **Suspects who react to each other** (medium). "Miss Ashby says you were there." Today you can only confront them with
   evidence. Showing a suspect somebody else's statement would add a new way to crack a story.
6. **A detective's notebook** (small). Long-press any line in a conversation to pin it to the board with the speaker's name.
7. **Contradiction marks on the timeline** (small). When two entries can't both be true, let the player tie them together
   and earn a point for it.
8. **More kinds of plot** (large). Every generated case shares one shape: a gathering, a quarrel, a murder, a
   discovery. After five or six the pattern will show. Worth adding: a poisoning set up in advance, two people covering
   for each other, a victim who set a trap.
9. **Replay from your mistake** (small). After the verdict, step through the three clues you missed on the map.
10. **A second accusation at a price** (small). Being wrong now ends the case at once. Some players would rather lose
    20 points and carry on.

## Look and sound

11. **More faces** (medium). Four face shapes and six hairstyles go a long way, but ten cases in, people will look alike.
    Add hats, ages, and clothes that fit the year.
12. **Drawings that match the item exactly** (medium). The case writer picks from 22 drawings. Letting it choose
    colours and a label would make them feel made for the case.
13. **Quicker voices** (small). The pause between the first and second sentence is about a second. Preparing two sentences
    at once would hide it on a fast computer.
14. **Music that follows the case** (small). Tighter when a lie cracks, quieter during a denial.

## Under the hood

15. **A real phone and Windows in the tests** (small). Everything has been tested on Linux with a simulated phone.
16. **Install to the home screen** (small, needs HTTPS). It would open full-screen with its own icon.
17. **Suspects on Haiku** (small). It costs about a twentieth of Sonnet. Compare them with `interview-check` before
    switching, because leaks matter more than cents.
18. **Prepare cases ahead** (small). Write the next case while you play this one, so there is always one waiting. It
    spends money you didn't ask it to spend, so it should be a setting that starts switched off.

## What I would do next

1, 2 and 3 this week. Then 5 and 6, which add the most to the interrogation. Then 8, before the plots start to repeat.

## Parked ideas

**Cases inspired by real ones.** Not planned, kept for later.

- Do: borrow the kind of puzzle from a real case, with new names, a new place and a new ending. The game still builds its
  own plot and killer, so the case stays fair and can't be looked up. A short "The true story" page with sources could
  follow the verdict.
- Maybe: a very old case (1800s or earlier) with real names, clearly labelled as dramatised.
- Avoid: modern cases with real people. AI would be inventing words and guilt for them, which risks defamation and can hurt
  families. Books, photos and articles about a case are often copyrighted too.
- It needs: a way to start the case writer from a short summary of a real case (today it starts from a place only), and for
  poisonings, a plot where the murder is set up in advance (see 8).
- First: get a normal AI-written case working. Have a lawyer check the first one before selling any.
