namespace Game.Core.Play;

/// <summary>
/// Everything one suspect may draw on for one reply: their own file, the conversation so far and
/// what the player has just put in front of them. Nothing about anyone else's secrets.
/// </summary>
public sealed record SuspectScene(
    Suspect Suspect,
    IReadOnlyDictionary<string, LieStage> LieStages,
    IReadOnlyList<Turn> Earlier,
    Turn Current,
    ShownEvidence? Shown)
{
    public static SuspectScene For(CaseFile file, Progress progress, string suspectId, string turnId)
    {
        var suspect = file.Suspects.Single(s => s.Id == suspectId);
        var turns = progress.TurnsWith(suspectId);
        var current = turns.Single(t => t.Id == turnId);
        ShownEvidence? shown = null;
        if (current.EvidenceId is { } id)
        {
            var item = file.Evidence.Single(e => e.Id == id);
            var seen = progress.Evidence.Single(e => e.Id == id).Inspected;
            shown = new(id, item.Name, item.Description, [.. seen.Order().Select(i => item.Details[i].Text)]);
        }
        return new(suspect, suspect.Lies.ToDictionary(l => l.Id, l => progress.StageOf(l.Id)),
            [.. turns.TakeWhile(t => t.Id != turnId)], current, shown);
    }
}

public sealed record ShownEvidence(string Id, string Name, string Description, IReadOnlyList<string> Noticed);

/// <summary>Speaks for the suspects. It words the replies; the rules decide what is admitted.</summary>
public interface ISuspectActor
{
    IAsyncEnumerable<string> ReplyAsync(SuspectScene scene, CancellationToken cancel);
}
