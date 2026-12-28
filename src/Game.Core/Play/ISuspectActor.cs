namespace Game.Core.Play;

/// <summary>
/// Everything one suspect may draw on for one reply: their own file, what everyone in the house knows,
/// the conversation so far and what the player has put in front of them. Nothing from anyone else's file.
/// </summary>
/// <param name="CaseId">Which case this is, for suspects that follow a script.</param>
/// <param name="Guilty">Whether this suspect is the killer. They know it; nobody else is told.</param>
/// <param name="Ties">
/// Which of the suspect's knowledge would give away which of their lies, by ID. It stays locked until that lie is broken.
/// </param>
/// <param name="Shown">What was put on the table, by turn ID.</param>
public sealed record SuspectScene(
    string CaseId,
    Suspect Suspect,
    CommonKnowledge Common,
    bool Guilty,
    IReadOnlyDictionary<string, string> Ties,
    IReadOnlyDictionary<string, LieStage> LieStages,
    IReadOnlyList<Turn> Earlier,
    Turn Current,
    IReadOnlyDictionary<string, ShownEvidence> Shown)
{
    public static SuspectScene For(CaseFile file, Progress progress, string suspectId, string turnId)
    {
        var suspect = file.Suspects.Single(s => s.Id == suspectId);
        var turns = progress.TurnsWith(suspectId);
        return new(
            file.Id,
            suspect,
            CommonKnowledge.For(file, suspectId),
            file.Truth.KillerId == suspectId,
            TiesFor(file, suspect),
            suspect.Lies.ToDictionary(l => l.Id, l => progress.StageOf(l.Id)),
            [.. turns.TakeWhile(t => t.Id != turnId)],
            turns.Single(t => t.Id == turnId),
            turns.Where(t => t.EvidenceId is not null).ToDictionary(t => t.Id, t =>
            {
                var item = file.Evidence.Single(e => e.Id == t.EvidenceId);
                return new ShownEvidence(item.Name, item.Description, [.. t.Noticed.Select(i => item.Details[i].Text)]);
            }));
    }

    /// <summary>
    /// Knowledge is tied to a lie when it is about what the lie hides, or about something noticed at the same time,
    /// because saying how they came to notice it would give the lie away.
    /// </summary>
    private static Dictionary<string, string> TiesFor(CaseFile file, Suspect suspect)
    {
        var events = file.Truth.Events.ToDictionary(e => e.Id);
        var ties = new Dictionary<string, string>();
        foreach (var known in suspect.Knowledge.Where(k => k.EventId is not null))
        {
            var about = events[known.EventId!];
            var lie = suspect.Lies.FirstOrDefault(l => l.TruthEventIds.Contains(about.Id))
                      ?? suspect.Lies.FirstOrDefault(l => l.TruthEventIds.Select(id => events[id])
                          .Any(hidden => about.From < hidden.To && hidden.From < about.To));
            if (lie is not null) ties[known.Id] = lie.Id;
        }
        return ties;
    }
}

/// <summary>What everyone in the house knows. All of it is on the player's screen from the start.</summary>
public sealed record CommonKnowledge(
    string Place, string PlaceDescription, string Victim, string VictimDescription,
    IReadOnlyList<string> Rooms, IReadOnlyList<string> Others, IReadOnlyList<string> Facts)
{
    public static CommonKnowledge For(CaseFile file, string suspectId) => new(
        file.Setting.Name, file.Setting.Description,
        $"{file.Victim.Name}, {file.Victim.Age}, {file.Victim.Occupation}", file.Victim.Description,
        [.. file.FloorPlan.Rooms.Select(r => r.Name)],
        [.. file.Suspects.Where(s => s.Id != suspectId).Select(s => $"{s.Name}, {s.Age}, {s.Occupation}")],
        file.OpeningFacts);
}

public sealed record ShownEvidence(string Name, string Description, IReadOnlyList<string> Noticed);

/// <summary>Speaks for the suspects. It words the replies; the rules decide what is admitted.</summary>
public interface ISuspectActor
{
    /// <summary>Whether it knows the people in this case.</summary>
    bool CanPlay(string caseId) => true;
    IAsyncEnumerable<string> ReplyAsync(SuspectScene scene, CancellationToken cancel);
}

/// <summary>The suspects cannot answer at the moment. The message is shown to the player, so it says nothing about the case.</summary>
public sealed class SuspectUnavailableException(string message) : Exception(message);
