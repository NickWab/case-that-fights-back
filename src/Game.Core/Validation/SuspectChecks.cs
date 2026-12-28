namespace Game.Core.Validation;

internal static class SuspectChecks
{
    public static IEnumerable<ValidationIssue> Run(CaseFile file)
    {
        var truth = file.Truth;
        var events = truth.Events.ToDictionary(e => e.Id);

        foreach (var suspect in file.Suspects)
        {
            foreach (var known in suspect.Knowledge.Where(k => k.Source != KnowledgeSource.Background))
                if (!CouldKnow(file, suspect.Id, known.Source, events[known.EventId!]))
                    yield return new(IssueCode.KnowledgeNotPossible, $"{suspect.Id} could not have learned {known.Id} that way.");

            var falseClaims = suspect.Lies.Select(l => l.ClaimId).ToHashSet();
            foreach (var claim in suspect.Claims.Where(c => c.RoomId is not null))
            {
                var isTrue = TimelineChecks.WasPresent(truth, suspect.Id, claim.RoomId!, claim.From!.Value, claim.To!.Value);
                if (isTrue && falseClaims.Contains(claim.Id))
                    yield return new(IssueCode.LieIsActuallyTrue, $"{claim.Id} is marked as a lie but matches the truth.");
                if (!isTrue && !falseClaims.Contains(claim.Id))
                    yield return new(IssueCode.ClaimContradictsTruth, $"{claim.Id} is false but is not marked as a lie.");
            }
        }

        if (!file.Suspects.Single(s => s.Id == truth.KillerId).Lies.Any(l => l.Important))
            yield return new(IssueCode.KillerHasNoImportantLie, "The killer tells no important lie.");
        if (file.Suspects.Count(s => s.Id != truth.KillerId && s.Lies.Count > 0) < CaseValidator.MinInnocentLiars)
            yield return new(IssueCode.TooFewInnocentLies, "Too few innocent suspects are hiding something.");
    }

    private static bool CouldKnow(CaseFile file, string suspectId, KnowledgeSource source, TruthEvent item) => source switch
    {
        KnowledgeSource.Did => item.People.Contains(suspectId),
        KnowledgeSource.Saw => TimelineChecks.Overlaps(file.Truth, suspectId, item.RoomId, item.From, item.To),
        KnowledgeSource.Heard => file.FloorPlan.Rooms.Any(room =>
            (room.Id == item.RoomId || file.FloorPlan.AreAdjacent(room.Id, item.RoomId))
            && TimelineChecks.Overlaps(file.Truth, suspectId, room.Id, item.From, item.To)),
        _ => true,
    };
}
