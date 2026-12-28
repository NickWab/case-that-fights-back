using System.Text.RegularExpressions;
using Game.Core;
using Game.Core.Generation;
using Game.Core.Play;

namespace Game.AI.Writing;

/// <summary>
/// Puts the writer's words onto the blueprint, and checks what code can check about words. Problems are described for
/// the writer, so they contain spoilers.
/// </summary>
internal sealed partial class Drafting(Blueprint blueprint, Premise premise)
{
    private readonly List<string> problems = [];

    /// <summary>Words from step one that must not surface in what the player sees at the start.</summary>
    private CaseFile Plan => blueprint.File;

    public (CaseFile File, List<string> Problems) Apply(CaseFile file, object text)
    {
        problems.Clear();
        var next = text switch
        {
            TruthText truth => Truth(file, truth),
            KnowledgeText knowledge => Knowledge(file, knowledge),
            LiesText lies => Lies(file, lies),
            EvidenceText evidence => Evidence(file, evidence),
            _ => throw new ArgumentException("Unknown step.", nameof(text)),
        };
        return (next, [.. problems.Distinct()]);
    }

    // ---- The four steps --------------------------------------------------------------------------

    private CaseFile Truth(CaseFile file, TruthText text)
    {
        var rooms = Match("rooms", text.Rooms, r => r.Id, file.FloorPlan.Rooms.Select(r => r.Id));
        var people = Match("suspects", text.Suspects, s => s.Id, file.Suspects.Select(s => s.Id));
        var events = Match("events", text.Events, e => e.Id, file.Truth.Events.Select(e => e.Id));
        if (text.OtherMotives.Count != 3 || text.OtherMethods.Count != 3) problems.Add("There must be exactly three otherMotives and three otherMethods.");
        if (text.OpeningFacts.Count is < 3 or > 5) problems.Add("There must be three or four openingFacts.");
        Different("motives", text.OtherMotives.Append(text.Motive));
        Different("methods", text.OtherMethods.Append(text.Method));
        Different("room names", text.Rooms.Select(r => r.Name));
        // The game calls people by their last name.
        Different("surnames", text.Suspects.Select(s => s.Name).Append(text.Victim.Name).Select(n => n.Split(' ')[^1]));
        if (premise.Used.Contains(text.Title, StringComparer.OrdinalIgnoreCase)) problems.Add("The title has been used before.");
        if (problems.Count > 0) return file;

        var open = blueprint.PublicTimes;
        file = file with
        {
            Title = Line("title", text.Title, 60, open),
            Setting = new(Line("placeName", text.PlaceName, 50, open), Line("placeDescription", text.PlaceDescription, 500, open), premise.Scenery),
            FloorPlan = file.FloorPlan with
            {
                Rooms = [.. file.FloorPlan.Rooms.Select(r => r with { Name = Line($"name of {r.Id}", rooms[r.Id].Name, 26, open), Description = Line($"description of {r.Id}", rooms[r.Id].Description, 260, open) })],
            },
            Victim = new(file.Victim.Id, Line("victim's name", text.Victim.Name, 40, open), Age("the victim", text.Victim.Age),
                Line("victim's occupation", text.Victim.Occupation, 70, open), Line("victim's description", text.Victim.Description, 360, open)),
            OpeningFacts = [.. text.OpeningFacts.Select(f => Line("openingFacts", f, 260, open))],
            OpeningTimeline = [file.OpeningTimeline[0] with { Text = Line("lastSeenTogether", text.LastSeenTogether, 160, open) }, file.OpeningTimeline[1] with { Text = Line("bodyFound", text.BodyFound, 160, open) }],
            Suspects = [.. file.Suspects.Select(s => Person(s, people[s.Id], open))],
            Accusation = new(Options(file.Accusation.Motives, file.Truth.MotiveId, text.Motive, text.OtherMotives, "motive"), Options(file.Accusation.Methods, file.Truth.MethodId, text.Method, text.OtherMethods, "method")),
            Truth = file.Truth with
            {
                Summary = Line("summary", text.Summary, 1400, Span(file.Truth.NightStarts, file.Truth.NightEnds)),
                Events = [.. file.Truth.Events.Select(e => e with { Description = Line(e.Id, events[e.Id].Text, 500, [.. Span(e.From, e.To), .. open]) })],
            },
        };
        foreach (var name in file.Suspects.Select(s => s.Name).Append(file.Victim.Name).Where(n => !n.Contains(' '))) problems.Add($"{name} needs a first name and a surname.");
        return file;
    }

    private Suspect Person(Suspect suspect, PersonText text, IReadOnlyList<ClockTime> times) => suspect with
    {
        Name = Line($"name of {suspect.Id}", text.Name, 40, times),
        Age = Age(suspect.Id, text.Age),
        Occupation = Line($"occupation of {suspect.Id}", text.Occupation, 70, times),
        PublicFacts = Line($"publicFacts of {suspect.Id}", text.PublicFacts, 320, times),
        Personality = Line($"personality of {suspect.Id}", text.Personality, 320, times),
        Look = new(text.Face, Math.Clamp(text.SkinTone, 0, 4), text.Hair, text.HairColour, text.Outfit, text.Glasses, text.FacialHair, text.Lined),
        Voice = new(text.Voice, text.Pitch switch { Pitch.Low => 0.86, Pitch.High => 1.08, _ => 0.97 }, text.Pace switch { Pace.Slow => 0.92, Pace.Quick => 1.07, _ => 1 }),
    };

    private IReadOnlyList<AccusationOption> Options(IReadOnlyList<AccusationOption> slots, string rightId, string right, IReadOnlyList<string> wrong, string what)
    {
        var others = new Queue<string>(wrong);
        return [.. slots.Select(s => s with { Text = Line(what, s.Id == rightId ? right : others.Dequeue(), 90, []) })];
    }

    private CaseFile Knowledge(CaseFile file, KnowledgeText text)
    {
        var texts = Match("knowledge", text.Knowledge, k => k.Id, file.Suspects.SelectMany(s => s.Knowledge).Select(k => k.Id));
        if (problems.Count > 0) return file;
        var events = file.Truth.Events.ToDictionary(e => e.Id);
        file = file with
        {
            Suspects = [.. file.Suspects.Select(s => s with
            {
                Knowledge = [.. s.Knowledge.Select(k => k with
                {
                    Text = Line(k.Id, texts[k.Id].Text, 360, k.EventId is null ? blueprint.PublicTimes : [.. Span(events[k.EventId].From, events[k.EventId].To), .. blueprint.PublicTimes]),
                })],
            })],
        };
        CheckThatItIsHidden(file);
        return file;
    }

    private CaseFile Lies(CaseFile file, LiesText text)
    {
        var statements = Match("statements", text.Statements, s => s.Id, file.Suspects.Select(s => s.Id));
        var claims = Match("claims", text.Claims, c => c.Id, file.Suspects.SelectMany(s => s.Claims).Select(c => c.Id));
        var lies = Match("lies", text.Lies, l => l.Id, file.Suspects.SelectMany(s => s.Lies).Select(l => l.Id));
        if (problems.Count > 0) return file;
        var events = file.Truth.Events.ToDictionary(e => e.Id);
        file = file with
        {
            Suspects = [.. file.Suspects.Select(s =>
            {
                List<ClockTime> told = [.. s.Claims.Where(c => c.From is not null).SelectMany(c => Span(c.From!.Value, c.To!.Value)), .. blueprint.PublicTimes];
                return s with
                {
                    OpeningStatement = Line($"statement of {s.Id}", statements[s.Id].Text, 700, told),
                    Claims = [.. s.Claims.Select(c => c with { Text = Line(c.Id, claims[c.Id].Text, 200, c.From is null ? [] : Span(c.From.Value, c.To!.Value)) })],
                    Lies = [.. s.Lies.Select(l =>
                    {
                        var words = lies[l.Id];
                        // The killer may say when they came back, but not what lies in between.
                        List<ClockTime> admitted = l.TruthEventIds.Contains(file.Truth.MurderEventId)
                            ? [.. told.Where(t => t <= l.Proves[0].To), .. file.Truth.Movements.Where(m => m.PersonId == s.Id).Select(m => m.From).TakeLast(1)]
                            : [.. told, .. l.TruthEventIds.SelectMany(id => Span(events[id].From, events[id].To))];
                        return l with
                        {
                            Reason = Line($"reason of {l.Id}", words.Reason, 300, admitted),
                            Stages = new(Line($"denial of {l.Id}", words.Denial, 300, told), Line($"partialAdmission of {l.Id}", words.PartialAdmission, 300, admitted), Line($"truth of {l.Id}", words.Truth, 460, admitted)),
                            Proves = [.. l.Proves.Select(f => f with { Text = Line($"proves of {l.Id}", words.Proves, 180, admitted) })],
                        };
                    })],
                };
            })],
        };
        if (problems.Count == 0) CheckThatItCanBeSaid(file);
        return file;
    }

    private CaseFile Evidence(CaseFile file, EvidenceText text)
    {
        var items = Match("items", text.Items, i => i.Id, file.Evidence.Select(e => e.Id));
        var spots = Match("spots", text.Spots, s => s.Id, file.FloorPlan.Rooms.SelectMany(r => r.Spots).Select(s => s.Id));
        Different("item names", text.Items.Select(i => i.Name));
        foreach (var drawing in text.Items.GroupBy(i => i.Picture).Where(g => g.Count() > 2)) problems.Add($"The picture {drawing.Key} is used more than twice.");
        foreach (var item in text.Items.Where(i => i.Details.Count is < 2 or > 3)) problems.Add($"{item.Id} needs two or three details.");
        if (problems.Count > 0) return file;

        var events = file.Truth.Events.ToDictionary(e => e.Id);
        return file with
        {
            FloorPlan = file.FloorPlan with
            {
                Rooms = [.. file.FloorPlan.Rooms.Select(r => r with
                {
                    Spots = [.. r.Spots.Select(s => s with { Name = Line($"name of {s.Id}", spots[s.Id].Name, 30, []), NothingFound = Line($"nothingFound of {s.Id}", spots[s.Id].NothingFound, 200, []) })],
                    Lock = r.Lock is null ? null : r.Lock with { Reason = Line("lockReason", text.LockReason, 160, []) },
                })],
            },
            Evidence = [.. file.Evidence.Select(item =>
            {
                var words = items[item.Id];
                List<ClockTime> times = [.. item.SourceEventIds.SelectMany(id => Span(events[id].From, events[id].To)), .. blueprint.PublicTimes];
                var fact = Plan.Evidence.Single(e => e.Id == item.Id).Details.Select(d => d.Proves).OfType<TimelineFact>().FirstOrDefault();
                if (fact is not null && !Clock().Matches(words.Details[0].Text).Any(m => m.Value == fact.From.ToString() || m.Value == fact.To.ToString()))
                    problems.Add($"The first detail of {item.Id} must show the time {(fact.From == fact.To ? fact.To : $"{fact.From} or {fact.To}")}.");
                var all = $"{words.Name} {words.Description} {string.Join(' ', words.Details.Select(d => d.Text))}";
                if (Verdict().IsMatch(all)) problems.Add($"{item.Id} must not talk about a killer or a murderer. Show it, and let the player conclude.");
                return item with
                {
                    Name = Line($"name of {item.Id}", words.Name, 36, []),
                    Kind = words.Picture,
                    Description = Line($"description of {item.Id}", words.Description, 300, times),
                    Details = [.. words.Details.Select((d, i) => new EvidenceDetail(Line($"label of {item.Id}", d.Label, 28, []), Line($"detail of {item.Id}", d.Text, 360, times),
                        i == 0 && fact is not null ? fact with { Text = Line($"proves of {item.Id}", words.Proves, 180, times) } : null))],
                    Findings = [.. item.Findings.Select(f => f with { Reasoning = Line($"reasoning of {item.Id}", words.Reasoning, 360, Span(file.Truth.NightStarts, file.Truth.NightEnds)) })],
                    RedHerring = item.RedHerring is null ? null : item.RedHerring with
                    {
                        Suspicion = Line($"suspicion of {item.Id}", words.Suspicion, 300, Span(file.Truth.NightStarts, file.Truth.NightEnds)),
                        InnocentExplanation = Line($"innocentExplanation of {item.Id}", words.InnocentExplanation, 360, Span(file.Truth.NightStarts, file.Truth.NightEnds)),
                    },
                };
            })],
        };
    }

    // ---- What code can check about words ---------------------------------------------------------

    /// <summary>Runs every line a suspect will have to say past the guard that listens in during play.</summary>
    private void CheckThatItCanBeSaid(CaseFile file)
    {
        var engine = new CaseEngine(file);
        foreach (var suspect in file.Suspects)
            foreach (var lie in suspect.Lies)
                foreach (var stage in new[] { LieStage.Denial, LieStage.PartialAdmission, LieStage.Truth })
                {
                    var progress = engine.Start("draft", "draft-draft", DateTimeOffset.UnixEpoch);
                    progress.Lies[lie.Id] = new LieProgress { Stage = stage };
                    progress.Turns[suspect.Id] = [new Turn { Id = "draft-turn", Kind = TurnKind.Press, ClaimId = lie.ClaimId, Beat = new(lie.Id, stage) }];
                    var check = new ReplyCheck(SuspectScene.For(file, progress, suspect.Id, "draft-turn"));
                    var line = stage switch { LieStage.Denial => lie.Stages.Denial, LieStage.PartialAdmission => lie.Stages.PartialAdmission, _ => lie.Stages.Truth };
                    if (Parts().Split(line).Any(part => check.Read(part) != Finding.Fine))
                        problems.Add($"The {stage} of {lie.Id} confesses to the crime, or talks about the game. Put it another way.");
                }

        foreach (var suspect in file.Suspects)
            if (Runs(suspect.OpeningStatement).Any(HiddenRuns(file).Contains)) problems.Add($"The statement of {suspect.Id} repeats something from what only the killer knows.");
    }

    /// <summary>
    /// What is hidden must not already be told, word for word, in what everyone can read. It is checked as soon as the
    /// hidden text is written, while its wording can still be changed.
    /// </summary>
    private void CheckThatItIsHidden(CaseFile file)
    {
        var known = file.OpeningFacts.Concat(file.Suspects.Select(s => s.PublicFacts)).Append(file.Victim.Description).Append(file.Setting.Description).SelectMany(Runs).ToHashSet();
        foreach (var secret in Hidden(file).Where(k => Runs(k.Text).Any(known.Contains)))
            problems.Add($"{secret.Id} uses the same words as something everyone can read at the start. Put it another way.");
    }

    private static IEnumerable<Knowledge> Hidden(CaseFile file) =>
        file.Suspects.Single(s => s.Id == file.Truth.KillerId).Knowledge.Where(k => k.Source is KnowledgeSource.Did or KnowledgeSource.Background).Skip(1);
    private static HashSet<string> HiddenRuns(CaseFile file) => [.. Hidden(file).SelectMany(k => Runs(k.Text))];

    private static IEnumerable<string> Runs(string text)
    {
        var words = AnyWord().Matches(text.ToLowerInvariant()).Select(m => m.Value).ToArray();
        for (var i = 0; i + 6 <= words.Length; i++) yield return string.Join(' ', words, i, 6);
    }

    /// <param name="times">Every minute this text may mention.</param>
    private string Line(string where, string text, int most, IReadOnlyCollection<ClockTime> times)
    {
        text = text.Trim();
        if (text.Length == 0) problems.Add($"The {where} is empty.");
        if (text.Length > most) problems.Add($"The {where} is {text.Length} characters long. The most is {most}.");
        if (Id().Match(text) is { Success: true } id) problems.Add($"The {where} contains the ID {id.Value}. Use a name.");
        foreach (var time in Clock().Matches(text).Select(m => m.Value).Where(t => !ClockTime.TryParse(t, out var read) || !times.Contains(read)))
            problems.Add($"The {where} mentions {time}, which the blueprint does not give for it.");
        return text;
    }

    private int Age(string who, int age)
    {
        if (age is < 18 or > 95) problems.Add($"The age of {who} must be from 18 to 95.");
        return age;
    }

    private void Different(string what, IEnumerable<string> texts)
    {
        if (texts.GroupBy(t => t.Trim(), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) problems.Add($"The {what} must all be different.");
    }

    private Dictionary<string, T> Match<T>(string what, IReadOnlyList<T> given, Func<T, string> id, IEnumerable<string> wanted)
    {
        var expected = wanted.ToHashSet();
        var found = given.GroupBy(id).ToDictionary(g => g.Key, g => g.First());
        if (given.Count != found.Count) problems.Add($"Some {what} have the same ID.");
        if (expected.Except(found.Keys).ToList() is { Count: > 0 } missing) problems.Add($"Missing from {what}: {string.Join(", ", missing)}.");
        if (found.Keys.Except(expected).ToList() is { Count: > 0 } extra) problems.Add($"Not asked for in {what}: {string.Join(", ", extra)}.");
        return found;
    }

    private static List<ClockTime> Span(ClockTime from, ClockTime to) => [.. Enumerable.Range(from.Minutes, to - from + 1).Select(m => new ClockTime(m))];

    [GeneratedRegex(@"\b\d{1,2}:\d{2}\b")] private static partial Regex Clock();
    [GeneratedRegex(@"\b[srvteklcpmw]\d{1,2}\b")] private static partial Regex Id();
    [GeneratedRegex(@"\b(killer|murderer|murderess)\b", RegexOptions.IgnoreCase)] private static partial Regex Verdict();
    [GeneratedRegex(@"(?<=[.!?])\s+")] private static partial Regex Parts();
    [GeneratedRegex(@"[\p{L}\d']+")] private static partial Regex AnyWord();
}
