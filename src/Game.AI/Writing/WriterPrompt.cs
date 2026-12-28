using System.Text;
using System.Text.Json;
using Game.Core;
using Game.Core.Generation;

namespace Game.AI.Writing;

/// <summary>What the writer and the reviewer are told. Both know the solution, so nothing here may reach a log or a screen.</summary>
internal static class WriterPrompt
{
    public const string Writer = """
        You write cases for a detective game: classic, fictional, fair-play murder mysteries in the tradition of the golden age. The player reads the file, searches rooms, examines evidence, questions four suspects and names the killer, a motive and a method.

        You are given a blueprint worked out by the game. It fixes who the killer is, where everyone was at every minute, what each clue proves and how each lie comes apart. It is always right, and you never change it. Your work is to make it a story: people, a place, a reason, and objects that truly show what the blueprint says they show. You write it in four steps, each building on what you have already written.

        HOW TO WRITE
        - Short, concrete and vivid. One or two sentences for most fields, three at the most. Plain British English that reads well on a phone and aloud.
        - Entirely fictional. No real people, and nobody borrowed from a book or film. Names from a mix of backgrounds, easy to tell apart: every first name and surname starts with a different letter where you can.
        - Never graphic. The death is quick and off the page. No sexual content, no cruelty for its own sake, no slurs. Guilt, looks, origin and illness are never linked.
        - Times are written like 21:05, and only times that the blueprint gives for that part. Say nothing about minutes the blueprint doesn't mention.
        - IDs such as s2, r5, t7, e3 or l1 are for you and the game. Never write one inside a text. Use names.
        - Apart from what suspects say in their statements, write about people in the third person, by name.

        KEEP IT FAIR
        - Texts the player sees at the start must not hint at who did it: title, place, rooms, victim, public facts about the suspects, opening facts and opening statements.
        - Everybody has a believable reason to be there and something to hide. The three innocent secrets are embarrassing, forbidden or sad, and look bad for a reason that later makes sense.
        - A clue shows its fact by itself, through something a careful person could notice: a stopped watch, a dated note, a wax seal, a torn stub. It never explains its own importance, never calls anyone the killer, and never confesses.
        - A clue that points to certain people must really leave out the others, for a reason stated in the case: only they had the key, the skill, the height, the glove. That reason has to be somewhere the player can find it.
        """;

    public static string Brief(Blueprint blueprint, Premise premise)
    {
        var (file, briefs) = (blueprint.File, blueprint.Briefs);
        var truth = file.Truth;
        var text = new StringBuilder();
        text.AppendLine($"""
            THE STARTING POINT
            Place: {premise.Place}. Year: {premise.Era}. Why nobody can come or go: {premise.Weather}.
            What lies behind the murder: {premise.Quarrel}. Tone: {premise.Flavour}.
            Adapt these as the story needs, but keep the kind of place.
            """);
        if (premise.Used.Count > 0) text.AppendLine($"Earlier cases, to be unlike: {string.Join("; ", premise.Used)}.");

        text.AppendLine($"""

            THE BLUEPRINT
            The killer is {truth.KillerId}. The victim is {file.Victim.Id}. The other three are innocent. Nobody else is there.
            The night runs from {truth.NightStarts} to {truth.NightEnds}.

            Rooms, and which lead into which:
            """);
        foreach (var room in file.FloorPlan.Rooms)
        {
            var next = file.FloorPlan.Passages.Where(p => p.A == room.Id || p.B == room.Id).Select(p => p.A == room.Id ? p.B : p.A);
            text.AppendLine($"- {room.Id}: leads to {string.Join(", ", next)}{(room.Lock is null ? "" : ". Found locked after the murder; its key is a piece of evidence")}");
        }
        text.AppendLine().AppendLine("Where everyone was:");
        foreach (var night in truth.Movements.GroupBy(m => m.PersonId))
            text.AppendLine($"- {night.Key}: {string.Join(", ", night.Select(m => $"{m.RoomId} {m.From}-{m.To}"))}");
        text.AppendLine().AppendLine("What happened:");
        foreach (var item in truth.Events)
            text.AppendLine($"- {item.Id}, {item.From}-{item.To} in {item.RoomId}, {string.Join(" and ", item.People)}: {briefs[item.Id]}");
        text.AppendLine().AppendLine("What will be found, so that the events can leave it behind:");
        foreach (var item in file.Evidence) text.AppendLine($"- {item.Id}: {Describe(file, item, briefs)}");
        return Clean(text);
    }

    public static string Ask(WritingStep step, Blueprint blueprint)
    {
        var (file, briefs) = (blueprint.File, blueprint.Briefs);
        var text = new StringBuilder();
        switch (step)
        {
            case WritingStep.Truth:
                text.AppendLine($"""
                    STEP 1 OF 4: THE TRUTH
                    Decide what really happened and who these people are.
                    - title: evocative, up to 50 characters. placeName: up to 40 characters. placeDescription: the place, the year, and why the five of them are cut off tonight. Say that nobody came or went.
                    - rooms: all seven, r1 to r7. Names up to 20 characters, all different, and right for what happens there. The description is what anyone would see and gives nothing away.
                    - victim: {file.Victim.Id}. The description says who they were and what they had planned or promised, without explaining why it mattered.
                    - suspects: s1 to s4. publicFacts is what everybody knows, including why they are here. personality is how they talk and carry themselves; make the four voices very different. skinTone is 0 (fair) to 4 (dark). lined is for older faces. voice is deep or light. Looks must never hint at guilt.
                    - motive: the killer's real motive, as a line to choose from a list, starting with "To", up to 70 characters. otherMotives: three wrong ones in the same style that fit the other suspects' troubles.
                    - method: the real weapon, as a short noun phrase up to 60 characters, starting "A" or "The". otherMethods: three other objects that could be found in this place. Nothing graphic.
                    - events: one text for every event {string.Join(", ", file.Truth.Events.Select(e => e.Id))}: what truly happened there, including the trace it leaves for the evidence that comes from it.
                    - summary: how and why it was done, in four or five sentences, for the final reveal.
                    - openingFacts: three or four plain facts the player starts with: where and when the body was found and by whom ({file.Truth.NightEnds}), when everyone was last together ({file.OpeningTimeline[0].To}), that nobody else was there, and that the weapon was not beside the body.
                    - lastSeenTogether and bodyFound: one line each for the timeline.
                    """);
                break;
            case WritingStep.Knowledge:
                text.AppendLine("""
                    STEP 2 OF 4: WHAT EACH PERSON KNOWS
                    One text for each ID below, in the third person: "She heard…", "He was…". A person knows only what they did, saw or heard themselves. They don't know what it means, and nobody innocent knows who did it.
                    """);
                foreach (var suspect in file.Suspects)
                    foreach (var known in suspect.Knowledge) text.AppendLine($"- {known.Id} ({suspect.Id}): {briefs[known.Id]}");
                break;
            case WritingStep.Lies:
                text.AppendLine("""
                    STEP 3 OF 4: WHAT THEY SAY, AND WHERE THEY LIE
                    - statements: for each suspect, the opening statement in their own voice, first person, three to five short sentences. It contains every one of their claims, true and false alike, all told with the same confidence. Give times the way people say them, such as "just after nine".
                    - claims: the same claims, one by one, in the third person, with the times as given here.
                    - lies: for each lie, all in the third person:
                      reason: why they lie about it.
                      denial: what they say when first caught. They still hold to the lie.
                      partialAdmission: they give a little ground, without what matters.
                      truth: what they finally admit.
                      proves: the fact this settles, one line for the timeline, or "" where I say there is none.
                    """);
                foreach (var suspect in file.Suspects)
                {
                    text.AppendLine($"{suspect.Id}:");
                    foreach (var claim in suspect.Claims)
                    {
                        text.AppendLine($"- claim {claim.Id}: {(claim.RoomId is null ? "" : $"in {claim.RoomId} from {claim.From} to {claim.To}. ")}{briefs[claim.Id]}");
                        if (suspect.Lies.FirstOrDefault(l => l.ClaimId == claim.Id) is { } lie)
                            text.AppendLine($"  lie {lie.Id}, exposed by {string.Join(" and ", lie.ExposedBy)}. {briefs[lie.Id]}{(lie.Proves.Count == 0 ? " It proves nothing for the timeline: leave proves empty." : "")}");
                    }
                }
                break;
            case WritingStep.Evidence:
                text.AppendLine($"""
                    STEP 4 OF 4: THE EVIDENCE
                    Each item is what its event left behind. Invent nothing that did not happen.
                    - items: name up to 28 characters, and never someone's name or a conclusion. picture is the closest drawing; use no drawing more than twice. description is what you see at a glance. details are two or three things noticed only on a closer look, each with a label of one to three words and one or two sentences. Together they must be enough to work out what the item shows.
                    - proves: where I ask for a time, the FIRST detail must show it, and proves is that fact as one line for the timeline. Otherwise "".
                    - reasoning: for a clue, one sentence for the reveal on why it leaves only the people named. Otherwise "".
                    - suspicion and innocentExplanation: for a red herring, why it looks bad, and the innocent truth. Otherwise "".
                    - spots: every place that can be searched, such as "Coal scuttle", up to 22 characters, without "the". nothingFound is what the player reads if it is empty; write it for all of them, and never hint there that something is missing.
                    - lockReason: what the player sees on trying the locked room, up to 100 characters, without saying who locked it.
                    """);
                text.AppendLine($"The pictures: {Pictures}.");
                foreach (var room in file.FloorPlan.Rooms)
                    text.AppendLine($"{room.Id}: spots {string.Join(", ", room.Spots.Select(s => file.Evidence.FirstOrDefault(e => e.Obtain.TargetId == s.Id) is { } item ? $"{s.Id} (holds {item.Id})" : $"{s.Id} (empty)"))}");
                foreach (var item in file.Evidence) text.AppendLine($"- {item.Id}: {Describe(file, item, briefs)}");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(step));
        }
        return Clean(text);
    }

    /// <summary>What the drawings show, so that no text contradicts its picture.</summary>
    private const string Pictures =
        "watch (a wristwatch with cracked glass), key (an old iron key), photoPlate (a glass photographic plate), receipt (a printed slip), starPlate (a dark glass plate or sheet with marks), "
        + "burnedPage (a scorched, torn page), prints (three small photographs or slips pegged on a line), weight (a brass weight beside an empty outline), scoreSheet (a sheet in two columns with a pencil), "
        + "letter (a letter and its envelope), glass (a chipped wine glass), button (a button with a loose thread), glove (one leather glove), candle (a burnt-down candle in a holder), ledger (an open account book or list), "
        + "ticket (a stamped ticket), photograph (a snapshot of three people), bottle (a labelled bottle), handkerchief (a creased cloth), boots (muddy boots), tool (a tool case with one empty place), jewel (a necklace with a pendant)";

    private static string Describe(CaseFile file, Evidence item, IReadOnlyDictionary<string, string> briefs)
    {
        var text = new StringBuilder(briefs[item.Id]);
        text.Append($" Comes from {string.Join(" and ", item.SourceEventIds)}.");
        text.Append(item.Obtain.By switch
        {
            ObtainBy.OnFile => " The player has it from the start.",
            ObtainBy.Search => $" Found in {file.FloorPlan.Rooms.Single(r => r.Spots.Any(s => s.Id == item.Obtain.TargetId)).Id}.",
            ObtainBy.Inspect => $" Found inside or attached to {item.Obtain.TargetId}, once that has been examined closely, so the two must fit together.",
            _ => $" Handed over by {file.Suspects.Single(s => s.Lies.Any(l => l.Id == item.Obtain.TargetId)).Id} once their lie is broken.",
        });
        if (item.Details.Select(d => d.Proves).OfType<TimelineFact>().FirstOrDefault() is { } fact)
            text.Append(fact.From == fact.To ? $" It proves a time: {fact.From}." : $" It proves times: {fact.From} to {fact.To}.");
        foreach (var finding in item.Findings)
            text.Append(finding.KillerIsAmong.Count == 1
                ? $" It is a clue to {finding.Aspect.ToString().ToLowerInvariant()} that fits only {finding.KillerIsAmong[0]}, though the item must not say so outright."
                : $" It is a clue to {finding.Aspect.ToString().ToLowerInvariant()} that leaves only {string.Join(" and ", finding.KillerIsAmong)}.");
        if (item.RedHerring is { } herring) text.Append($" It is a red herring about {herring.SuspectId}.");
        return text.ToString();
    }

    public static string Repair(WritingStep step, IEnumerable<string> problems) => Clean(new StringBuilder($"""
        That can't be used yet. Hand in all of step {(int)step + 1} again, complete, with these put right and the rest kept:
        {string.Join("\n", problems.Select(p => $"- {p}"))}
        """));

    public static string Revise(WritingStep step, IEnumerable<Problem> problems) => Clean(new StringBuilder($"""
        A reader who knows the solution went through the whole case and found these problems:
        {string.Join("\n", problems.Select(p => $"- {p.What} Suggestion: {p.Fix}"))}

        Put them right, starting from step {(int)step + 1}. Hand in all of step {(int)step + 1} again now, complete. The steps after it follow one at a time.
        """));

    public const string Reviewer = """
        You are the last reader of a detective game's case before it is played. Game code has already checked the times, the movements, the references and that every clue can be reached. You check what code can't: whether the story holds together and plays fair. You are told the solution. Be strict about real faults and leave matters of taste alone.

        Look for:
        - A clue that doesn't show what its findings claim, or that fits someone it is meant to rule out. Check killerIsAmong against the text of the item and of the case: is there a stated reason that leaves the others out?
        - A set of clues from which a careful player could not work out the killer, the motive and the method, or that fits another suspect just as well.
        - Texts seen at the start that give the solution away, or an item that names the killer or explains itself.
        - A contradiction between two texts, or between a text and the true events: a wrong room, person, object or time, or a suspect who knows what they could not.
        - A lie that its exposedBy evidence doesn't contradict, or an admission that says too much too soon. The killer never admits the murder.
        - A red herring whose innocent explanation doesn't explain it.
        - A weak motive: nobody would kill for it, or it can't be learned from the clues.
        - Anything graphic or sexual, any real person, or guilt linked to looks, origin or illness.

        A problem is serious when a fair player would be misled, stuck or handed the answer. Everything else is not serious. List at most eight, the worst first, each with the earliest step that has to change: truth (people, place, events, motives, methods, opening facts), knowledge, lies (statements, claims, lies) or evidence (items, places to search). Say briefly what is wrong and how to fix it. The times, rooms, IDs and who did what are fixed, so never suggest changing those. If nothing is wrong, return an empty list.
        Then score motive (1 weak to 5 strong) and surprise (1 obvious from the start to 5 a real surprise).
        """;

    public static string Review(CaseFile file) => $"THE CASE\n{JsonSerializer.Serialize(file, Compact)}";

    private static readonly JsonSerializerOptions Compact = new(CaseJson.Options) { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static string Clean(StringBuilder text) => text.ToString().ReplaceLineEndings("\n").Trim();
}
