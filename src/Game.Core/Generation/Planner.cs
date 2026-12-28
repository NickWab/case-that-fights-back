using Game.Core.Validation;

namespace Game.Core.Generation;

/// <summary>
/// Lays out one night. The order is the same as for any case: what truly happened, what each person could notice,
/// what they lie about, and only then the evidence it all left behind.
/// </summary>
internal sealed class Planner(Random random)
{
    private const string Victim = "v1";

    private readonly Dictionary<string, List<Movement>> nights = [];
    private readonly List<Happening> happenings = [];
    private readonly Dictionary<string, string> briefs = [];
    private FloorPlan plan = null!;
    private ClockTime starts, ends;

    /// <summary>An event with a working name. Real IDs are given out in order of time.</summary>
    private sealed record Happening(string Name, string Room, ClockTime From, ClockTime To, string[] People, string Brief);

    private sealed record Clue(
        string Name, string Source, string Brief, Aspect? Aspect = null, string[]? Among = null, string? Herring = null, bool ProvesTime = false);

    private sealed class NotWorkableException : Exception;

    public Blueprint? TryPlan()
    {
        try { return Plan(); }
        catch (NotWorkableException) { return null; }
    }

    private Blueprint Plan()
    {
        plan = Floors.Pick(random);
        string[] ids = ["s1", "s2", "s3", "s4"];
        random.Shuffle(ids);
        var (killer, a, b, c) = (ids[0], ids[1], ids[2], ids[3]);
        string[] rooms = [.. plan.Rooms.Select(r => r.Id)];
        random.Shuffle(rooms);
        var (gather, scene, post, armoury, den, retreat) = (rooms[0], rooms[1], rooms[2], rooms[3], rooms[4], rooms[5]);
        // The later rooms may double up with rooms that have emptied by then.
        var hideaway = Any(rooms.Except([scene, gather]));
        var disposal = Any(rooms.Except([scene, post]));
        var visited = random.Next(3) > 0;
        var lockedByKiller = random.Next(3) == 0;

        // ---- The night ----
        starts = new(random.Next(17, 22) * 60 + random.Next(4) * 15);
        var parted = After(starts, 55 + random.Next(4) * 5);
        foreach (var person in ids.Append(Victim)) nights[person] = [new(person, gather, starts, parted)];
        Happen("gathering", gather, starts, parted, [Victim, .. ids],
            "Everyone together for the last time. The victim says or does something that alarms the killer, though nobody else sees its meaning.");

        var alone = Go(Victim, scene, parted);
        var noted = After(alone, random.Next(4, 8));
        Happen("note", scene, alone, noted, [Victim],
            "The victim, alone, writes, sorts or hides something that shows why the killer wanted them silenced.");

        var visit = visited ? scene : Any(rooms.Except([scene, gather, post, armoury, den, retreat, disposal]));
        var calls = Later(parted, a, visit, After(noted, random.Next(2, 6)));
        var leaves = After(calls, random.Next(7, 12));
        Stay(a, visit, calls, leaves);
        if (visited)
            Happen("secretA", scene, calls, leaves, [Victim, a],
                $"{a} has a tense private talk with the victim about something embarrassing and quite separate from the murder. The victim is alive and well when {a} leaves.");
        else
            Happen("secretA", visit, calls, leaves, [a],
                $"{a} does something secret alone that looks bad and has nothing to do with the murder.");

        var sneaks = Later(parted, b, hideaway, After(parted, random.Next(3, 8)));
        var done = After(sneaks, random.Next(8, 14));
        Stay(b, hideaway, sneaks, done);
        Happen("secretB", hideaway, sneaks, done, [b], $"{b} does something secret alone that looks bad and has nothing to do with the murder.");

        var together = Latest(After(leaves, Walk(visit, den)), After(done, Walk(hideaway, den)));
        var murder = After(Latest(together, noted), random.Next(8, 20));
        ends = After(murder, random.Next(45, 60));
        var ceases = After(murder, random.Next(20, 32));
        Stay(a, den, After(leaves, Walk(visit, den)), ends);
        Stay(b, den, After(done, Walk(hideaway, den)), ends);
        Happen("alibiAB", den, together, ceases, [a, b],
            $"{a} and {b} are together the whole time, at something that leaves a record with times on it. Neither leaves the room.");

        var hides = After(murder, -random.Next(10, 18));
        var emerges = After(murder, random.Next(12, 22));
        Later(parted, c, retreat, hides);
        Stay(c, retreat, hides, emerges);
        Happen("secretC", retreat, hides, emerges, [c],
            $"{c} is busy alone with something shameful or forbidden, which has nothing to do with the murder and leaves a record of the times.");

        // ---- The killer's round ----
        var kills = After(murder, 1);
        var out1 = After(murder, random.Next(2, 6));
        var arms = After(murder, -Walk(armoury, scene));
        var takes = After(arms, -random.Next(2, 5));
        var slips = After(takes, -Walk(post, armoury));
        var settles = Go(killer, post, parted);
        if (slips - settles < 8) throw new NotWorkableException();
        Stay(killer, post, settles, slips);
        Stay(killer, armoury, takes, arms);
        Stay(killer, scene, murder, out1);
        var clears = After(out1, Walk(scene, disposal));
        var cleared = After(clears, random.Next(3, 7));
        Stay(killer, disposal, clears, cleared);
        Happen("post", post, settles, slips, [killer],
            $"{killer} makes a show of being busy here, then slips away at {slips}, leaving something that shows, on a close look, when they left.");
        Happen("means", armoury, takes, arms, [killer], $"{killer} takes the weapon. Something is disturbed or left behind.");
        Happen("murder", scene, murder, kills, [Victim, killer],
            $"{killer} kills the victim, quickly and off the page. Something of the victim's stops, breaks or spills and fixes the time at {murder}.");
        Happen("disposal", disposal, clears, cleared, [killer],
            $"{killer} destroys or hides something that would show the motive, but not all of it.");

        var keyRoom = Any(rooms.Except([scene, post, lockedByKiller ? disposal : retreat]));
        if (lockedByKiller)
        {
            var drops = After(cleared, Walk(disposal, keyRoom));
            Stay(killer, keyRoom, drops, After(drops, 1));
            Happen("key", keyRoom, drops, After(drops, 1), [killer], $"{killer} has locked the last room behind them, and gets rid of its key here.");
            Stay(killer, post, After(drops, 1 + Walk(keyRoom, post)), ends);
        }
        else
        {
            Stay(killer, post, After(cleared, Walk(disposal, post)), ends);
            var drops = After(emerges, Walk(retreat, keyRoom));
            Stay(c, keyRoom, drops, After(drops, 2));
            Happen("key", keyRoom, drops, After(drops, 2), [c], $"{c} has locked the room they were in, and hides its key here.");
        }
        foreach (var person in ids.Append(Victim)) Linger(person);

        var finder = Any([a, b, c]);
        var last = nights[finder][^1];
        var sets = After(ends, -Walk(last.RoomId, scene));
        if (sets < last.From) throw new NotWorkableException();
        nights[finder][^1] = last with { To = sets };
        nights[finder].Add(new(finder, scene, ends, ends));
        Happen("discovery", scene, ends, ends, [Victim, finder], $"{finder} finds the body.");

        CheckNobodyInTheWay(killer, [post, armoury, scene, disposal]);

        // ---- What it all adds up to ----
        string[] innocent = [a, b, c];
        random.Shuffle(innocent);
        // Each innocent is let off by two of these three clues and by an alibi, so no single clue carries the case.
        string[] Suspected(int i) => random.Next(3) == 0 ? [killer] : [.. new[] { killer, innocent[i] }.Order(StringComparer.Ordinal)];
        var (wrote, burned, armed) = (Suspected(0), Suspected(1), Suspected(2));
        var lockedRoom = lockedByKiller ? disposal : retreat;

        List<Clue> clues =
        [
            new("time", "murder", $"Found with the body. It fixes the moment of the murder at {murder}.", ProvesTime: true),
            new("key", "key", "The key to the locked room, where it was hidden or dropped. It does not say who had it."),
            new("motive", "note", "What the victim wrote, sorted or hid. It shows the killer's motive.", Aspect.Motive, wrote),
            new("remains", "disposal", "What is left of the thing the killer tried to destroy. It bears on the motive from another side.", Aspect.Motive, burned),
            new("weapon", "means", "The trace left where the weapon was taken. It must make clear what the weapon was, and who could have taken it.", Aspect.Means, armed),
            new("alibiAB", "alibiAB", $"The record of what {a} and {b} were doing, with times. Neither can have killed anyone at {murder}.",
                Aspect.Opportunity, [.. new[] { killer, c }.Order(StringComparer.Ordinal)], ProvesTime: true),
            new("alibiC", "secretC", $"The record of what {c} was secretly doing, with times. It clears them of the murder at {murder}, and shows they lied about where they were.",
                Aspect.Opportunity, [.. new[] { killer, a, b }.Order(StringComparer.Ordinal)], ProvesTime: true),
            new("herringA", "secretA", $"Something that ties {a} to what they were hiding, and makes them look guilty.", Herring: a),
            new("herringB", "secretB", $"Something that ties {b} to what they were hiding, and makes them look guilty.", Herring: b),
            new("absence", "post", $"Something in this room that seems at first to show somebody busy here all evening, but on a closer look shows that everything broke off at {slips}. They did come back later, so it must not claim that nobody ever returned.", ProvesTime: true),
        ];

        // A few cases hide the motive inside something of the victim's, or have an innocent hand over the shared alibi.
        var inside = random.Next(3) == 0;
        var handedOver = random.Next(3) == 0;
        return Write(killer, a, b, c, clues, lockedRoom, lockedByKiller, inside, handedOver, gather, post);
    }

    private Blueprint Write(string killer, string a, string b, string c, List<Clue> clues, string lockedRoom, bool lockedByKiller,
        bool inside, bool handedOver, string gather, string post)
    {
        var order = happenings.OrderBy(h => h.From).ThenBy(h => h.To).ToList();
        var eventIds = order.Select((h, i) => (h.Name, Id: $"t{i + 1}")).ToDictionary(x => x.Name, x => x.Id);
        var byName = happenings.ToDictionary(h => h.Name);
        foreach (var item in order) briefs[eventIds[item.Name]] = item.Brief;

        var numbers = Enumerable.Range(1, clues.Count).ToArray();
        random.Shuffle(numbers);
        var evidenceIds = clues.Select((clue, i) => (clue.Name, Id: $"e{numbers[i]}")).ToDictionary(x => x.Name, x => x.Id);
        var events = order.Select(h => new TruthEvent(eventIds[h.Name], h.From, h.To, h.Room, h.People, "")).ToList();
        var truth = new Truth(killer, "", "", eventIds["murder"], eventIds["means"], starts, ends, "",
            [.. nights.Values.SelectMany(n => n).OrderBy(m => m.PersonId, StringComparer.Ordinal).ThenBy(m => m.From)], events);

        // ---- What each person could notice ----
        var claimNumber = 0;
        var lieNumber = 0;
        var knowledgeNumber = 0;
        var lieIds = new[] { "killerPlace", "killerMotive", "a", "b", "c" }.ToDictionary(n => n, _ => $"l{++lieNumber}");

        List<Knowledge> Knows(string who)
        {
            var known = new List<Knowledge>();
            void Add(KnowledgeSource source, string brief, string? eventId = null)
            {
                known.Add(new($"k{++knowledgeNumber}", source, "", eventId));
                briefs[known[^1].Id] = brief;
            }
            foreach (var item in events.Where(e => e.People.Contains(who))) Add(KnowledgeSource.Did, $"What {who} did or saw at {item.Id}, from their own side.", item.Id);
            if (who == killer)
            {
                Add(KnowledgeSource.Background, $"The real motive, as {who} knows it.");
                return known;
            }
            var heard = events.Where(e => !e.People.Contains(who) && Hears(truth, who, e))
                .OrderByDescending(e => e.People.Contains(killer) && e.People.Count == 1).ThenBy(_ => random.Next()).Take(2);
            foreach (var item in heard)
                Add(KnowledgeSource.Heard, $"A sound {who} heard from the next room at the time of {item.Id}. They cannot tell who made it or what it was, and say so.", item.Id);
            Add(KnowledgeSource.Background, $"What {who} thought of the victim, truthfully. It must not touch on what they are hiding.");
            Add(KnowledgeSource.Background, $"Something ordinary {who} knows about this place or these people that helps the detective understand one of the clues. It must not name a culprit.");
            return known;
        }

        // ---- What they lie about ----
        var pretences = new List<Movement>();
        List<Claim> Claims(string who, List<(string Lie, Claim Claim)> lies)
        {
            var claims = new List<Claim>();
            Claim Place(string room, ClockTime from, ClockTime to, string brief)
            {
                var claim = new Claim($"c{++claimNumber}", "", room, from, to);
                briefs[claim.Id] = brief;
                claims.Add(claim);
                return claim;
            }

            var first = nights[who][0];
            Place(first.RoomId, first.From, first.To, "True.");
            if (who == killer)
            {
                var back = nights[who].First(m => m.RoomId == post);
                lies.Add(("killerPlace", Place(post, back.From, ends, "FALSE. They left for a time.")));
                var friendly = new Claim($"c{++claimNumber}", "");
                briefs[friendly.Id] = "FALSE, and not about a time or a place. It denies the bad blood or the threat behind the motive.";
                claims.Add(friendly);
                lies.Add(("killerMotive", friendly));
                return claims;
            }

            var secret = byName[who == a ? "secretA" : who == b ? "secretB" : "secretC"];
            var pretended = Any(plan.Rooms.Select(r => r.Id).Where(r => r != secret.Room && pretences.All(m => m.RoomId != r || m.To < secret.From || m.From > secret.To)
                && nights.Values.SelectMany(n => n).All(m => m.RoomId != r || m.To < secret.From || m.From > secret.To)));
            // Two people who both say they were alone in the same place at the same time would give themselves away.
            pretences.Add(new(who, pretended, secret.From, secret.To));
            lies.Add((who == a ? "a" : who == b ? "b" : "c", Place(pretended, secret.From, secret.To, $"FALSE. They were really in {secret.Room}.")));
            if (who != c)
            {
                var shared = byName["alibiAB"];
                Place(shared.Room, shared.From, shared.To, $"True. They were with {(who == a ? b : a)}.");
            }
            return claims;
        }

        TimelineFact Fact(string name, bool endOnly = false) =>
            new(endOnly ? byName[name].To : byName[name].From, byName[name].To, "", eventIds[name]);

        Lie Lie(string name, Claim claim, bool important, string[] hides, string[] exposedBy, TimelineFact[] proves, string brief)
        {
            briefs[lieIds[name]] = brief;
            return new(lieIds[name], claim.Id, important, "", [.. hides.Select(h => eventIds[h])], [.. exposedBy.Select(e => evidenceIds[e])], new("", "", ""), proves);
        }

        var suspects = new List<Suspect>();
        var secondLieMatters = random.Next(2) == 0;
        foreach (var who in new[] { killer, a, b, c }.Order(StringComparer.Ordinal))
        {
            var told = new List<(string Lie, Claim Claim)>();
            var claims = Claims(who, told);
            var absent = byName["post"].To;
            Lie[] lies = [.. told.Select(t => t.Lie switch
            {
                "killerPlace" => Lie(t.Lie, t.Claim, true, lockedByKiller ? ["post", "means", "murder", "key"] : ["post", "means", "murder"], ["absence", "weapon"], [Fact("post", endOnly: true)],
                    $"It is their alibi. At the last step they admit only that they left at {absent} and for how long, and refuse to say where they went. They never admit the murder."),
                "killerMotive" => Lie(t.Lie, t.Claim, secondLieMatters, ["disposal"], ["motive", "remains"], [],
                    "The truth would show why they wanted the victim silenced. At the last step they admit the bad blood and what it was about, but not the murder and not that they destroyed anything."),
                "c" => Lie(t.Lie, t.Claim, !lockedByKiller, ["secretC"], lockedByKiller ? ["alibiC"] : ["alibiC", "key"], [Fact("secretC")],
                    "At the last step they say where they were, what they were doing and why they hid it."),
                _ => Lie(t.Lie, t.Claim, false, [t.Lie == "a" ? "secretA" : "secretB"], [t.Lie == "a" ? "herringA" : "herringB"], [Fact(t.Lie == "a" ? "secretA" : "secretB")],
                    "At the last step they say where they were, what they were doing and why they hid it."),
            })];
            suspects.Add(new(who, "", 0, "", "", new(FaceShape.Oval, 1, HairStyle.Cropped, HairColour.Black, Outfit.WorkShirt), "", "", claims, Knows(who), lies, new(VoiceKind.Deep, 1, 1)));
        }

        // ---- The evidence it left ----
        var searched = clues.Where(x => x.Name != "time" && !(inside && x.Name == "motive") && !(handedOver && x.Name == "alibiAB")).ToList();
        var spotNumber = 0;
        var spotFor = new Dictionary<string, string>();
        var rooms = plan.Rooms.Select(room =>
        {
            var here = searched.Where(x => byName[x.Source].Room == room.Id).ToArray();
            // One place more than there are things to find, so an empty drawer is always possible.
            var spots = Enumerable.Range(0, Math.Clamp(here.Length + 1, 2, 3)).Select(_ => new Spot($"p{++spotNumber}", "", "")).ToArray();
            if (here.Length > spots.Length) throw new NotWorkableException();
            var shuffled = spots.ToArray();
            random.Shuffle(shuffled);
            for (var i = 0; i < here.Length; i++) spotFor[here[i].Name] = shuffled[i].Id;
            return room with { Spots = spots, Lock = room.Id == lockedRoom ? new RoomLock("", new([evidenceIds["key"]], [])) : null };
        }).ToList();
        if (spotFor.Any(s => s.Key == "key" && rooms.Single(r => r.Lock is not null).Spots.Any(p => p.Id == s.Value))) throw new NotWorkableException();

        var evidence = clues.Select(clue =>
        {
            var id = evidenceIds[clue.Name];
            briefs[id] = clue.Brief;
            var obtain = clue.Name == "time" ? new Obtain(ObtainBy.OnFile)
                : inside && clue.Name == "motive" ? new Obtain(ObtainBy.Inspect, evidenceIds["time"])
                : handedOver && clue.Name == "alibiAB" ? new Obtain(ObtainBy.BrokenLie, lieIds["a"])
                : new Obtain(ObtainBy.Search, spotFor[clue.Name]);
            var herring = clue.Herring is null ? null : new RedHerring(clue.Herring, "", "-",
                new([evidenceIds["alibiAB"], evidenceIds["time"]], [lieIds[clue.Herring == a ? "a" : "b"]]));
            return new Evidence(id, "", EvidenceKind.Letter, "",
                clue.ProvesTime ? [new("", "", Fact(clue.Source, endOnly: clue.Name == "absence"))] : [], obtain, [eventIds[clue.Source]],
                clue.Aspect is { } aspect ? [new(aspect, clue.Among!, "")] : [], herring);
        }).OrderBy(e => int.Parse(e.Id[1..])).ToList();

        string[] Options(string prefix, out string right)
        {
            var options = Enumerable.Range(1, CaseValidator.MinAccusationOptions).Select(i => $"{prefix}{i}").ToArray();
            right = Any(options);
            return options;
        }
        var motives = Options("m", out var motive);
        var methods = Options("w", out var method);
        var gathering = byName["gathering"];
        var file = new CaseFile("generated", "", new("", ""), plan with { Rooms = rooms }, new(Victim, "", 0, "", ""), [],
            [new(gathering.To, gathering.To, "", eventIds["gathering"]), new(ends, ends, "", eventIds["discovery"])],
            truth with { MotiveId = motive, MethodId = method }, suspects, evidence,
            new([.. motives.Select(m => new AccusationOption(m, ""))], [.. methods.Select(m => new AccusationOption(m, ""))]));
        return new(file, briefs, [starts, gathering.To, ends]);
    }

    // ---- Moving about ----------------------------------------------------------------------------

    private T Any<T>(IEnumerable<T> from)
    {
        var choices = from.ToArray();
        return choices.Length > 0 ? choices[random.Next(choices.Length)] : throw new NotWorkableException();
    }

    private static ClockTime After(ClockTime time, int minutes) => new(time.Minutes + minutes);
    private static ClockTime Latest(ClockTime a, ClockTime b) => a > b ? a : b;
    private int Walk(string from, string to) => plan.TravelMinutes(from, to) ?? throw new NotWorkableException();

    private void Happen(string name, string room, ClockTime from, ClockTime to, string[] people, string brief) =>
        happenings.Add(new(name, room, from, to, [.. people.Order(StringComparer.Ordinal)], brief));

    /// <summary>Leaves at once. Returns when they get there.</summary>
    private ClockTime Go(string who, string to, ClockTime leaves) => After(leaves, Walk(nights[who][^1].RoomId, to));

    /// <summary>Waits in the first room for as long as it takes to arrive at the given time, or as soon after as they can.</summary>
    private ClockTime Later(ClockTime earliest, string who, string to, ClockTime arrives)
    {
        var here = nights[who][^1];
        var walk = Walk(here.RoomId, to);
        var actual = Latest(arrives, After(earliest, walk));
        nights[who][^1] = here with { To = After(actual, -walk) };
        return actual;
    }

    private void Stay(string who, string room, ClockTime from, ClockTime to)
    {
        var before = nights[who][^1];
        if (from > to || from < before.To) throw new NotWorkableException();
        if (before.RoomId == room) nights[who][^1] = before with { To = to };
        else nights[who].Add(new(who, room, from, to));
    }

    /// <summary>Whoever has nothing more to do stays where they are until the body is found.</summary>
    private void Linger(string who)
    {
        if (who == Victim && nights[who].Count == 1) Stay(who, happenings.Single(h => h.Name == "note").Room, happenings.Single(h => h.Name == "note").From, ends);
        nights[who][^1] = nights[who][^1] with { To = ends };
    }

    /// <summary>
    /// Rules out nights in which someone would simply have seen the killer: in a room they used, or in one they
    /// had to walk through. The rules of the game don't ask for this, but a detective would.
    /// </summary>
    private void CheckNobodyInTheWay(string killer, string[] used)
    {
        var round = nights[killer].Skip(1).ToList();
        foreach (var stay in round)
            if (Occupied(stay.RoomId, stay.From, stay.RoomId == round[^1].RoomId && stay == round[^1] ? After(ends, -1) : stay.To)) throw new NotWorkableException();
        foreach (var (from, to) in round.Zip(round.Skip(1)))
            if (Between(from.RoomId, to.RoomId).Any(room => Occupied(room, from.To, to.From))) throw new NotWorkableException();

        // Secrets need privacy as well.
        foreach (var name in new[] { "secretA", "secretB", "secretC", "key", "means", "disposal" })
        {
            var item = happenings.Single(h => h.Name == name);
            if (nights.Any(n => !item.People.Contains(n.Key) && n.Value.Any(m => m.RoomId == item.Room && m.From <= item.To && m.To >= item.From)))
                throw new NotWorkableException();
        }
        if (used.Distinct().Count() < 3) throw new NotWorkableException();

        bool Occupied(string room, ClockTime from, ClockTime to) =>
            nights.Any(n => n.Key != killer && n.Key != Victim && n.Value.Any(m => m.RoomId == room && m.From <= to && m.To >= from));
    }

    /// <summary>The rooms on the quickest way from one to another, without either end.</summary>
    private IEnumerable<string> Between(string from, string to) =>
        plan.Rooms.Select(r => r.Id).Where(r => r != from && r != to && Walk(from, r) + Walk(r, to) == Walk(from, to));

    private bool Hears(Truth truth, string who, TruthEvent item) =>
        nights[who].Any(m => m.RoomId != item.RoomId && plan.AreAdjacent(m.RoomId, item.RoomId) && m.From <= item.From && m.To >= item.To)
        && item.Id != truth.MurderEventId;
}
