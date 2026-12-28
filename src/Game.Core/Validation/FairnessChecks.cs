namespace Game.Core.Validation;

internal static class FairnessChecks
{
    public static IEnumerable<ValidationIssue> Run(CaseFile file)
    {
        var truth = file.Truth;
        var events = truth.Events.ToDictionary(e => e.Id);
        var reached = Reachability.Explore(file);

        foreach (var room in file.FloorPlan.Rooms.Where(r => !reached.OpenRoomIds.Contains(r.Id)))
            yield return new(IssueCode.RoomNeverOpens, $"{room.Id} can never be opened.");

        foreach (var item in file.Evidence)
        {
            if (!reached.EvidenceIds.Contains(item.Id))
                yield return new(IssueCode.EvidenceUnreachable, $"{item.Id} can never be obtained.");
            if (!ComesFromTruth(file, item, events))
                yield return new(IssueCode.EvidenceNotFromTruth, $"{item.Id} has no true event that explains it being where it is found.");
        }

        foreach (var lie in file.Suspects.SelectMany(s => s.Lies).Where(l => !reached.BrokenLieIds.Contains(l.Id)))
            yield return new(IssueCode.LieCannotBeExposed, $"{lie.Id} cannot be fully broken with obtainable evidence.");

        foreach (var issue in CheckDeduction(file, reached)) yield return issue;
        foreach (var issue in CheckRedHerrings(file, reached)) yield return issue;

        if (file.Accusation.Motives.Count < CaseValidator.MinAccusationOptions
            || file.Accusation.Methods.Count < CaseValidator.MinAccusationOptions)
            yield return new(IssueCode.AccusationOptionsInvalid, "There are too few motives or methods to choose from.");
    }

    private static bool ComesFromTruth(CaseFile file, Evidence item, Dictionary<string, TruthEvent> events)
    {
        if (item.SourceEventIds.Count == 0) return false;
        if (item.Obtain.By != ObtainBy.Search) return true;

        // Something found by searching a room must have been left there by something that happened there.
        var room = file.FloorPlan.Rooms.Single(r => r.Spots.Any(s => s.Id == item.Obtain.TargetId));
        return item.SourceEventIds.Any(id => events[id].RoomId == room.Id);
    }

    private static IEnumerable<ValidationIssue> CheckDeduction(CaseFile file, Reachability reached)
    {
        var killer = file.Truth.KillerId;
        var clues = file.Evidence.Where(e => e.Findings.Count > 0 && reached.EvidenceIds.Contains(e.Id)).ToList();

        foreach (var clue in clues.Where(c => c.Findings.Any(f => !f.KillerIsAmong.Contains(killer))))
            yield return new(IssueCode.ClueExcludesKiller, $"{clue.Id} rules out the real killer.");

        // A clue counts only if it narrows the field, and two clues from one event count once.
        var narrowing = clues
            .Where(c => c.Findings.Any(f => f.KillerIsAmong.Contains(killer) && f.KillerIsAmong.Distinct().Count() < file.Suspects.Count))
            .ToList();
        if (LargestIndependentSet(narrowing) < CaseValidator.MinIndependentClues)
            yield return new(IssueCode.TooFewIndependentClues, "Too few clues with separate origins point to the killer.");

        foreach (var aspect in Enum.GetValues<Aspect>())
            if (!clues.Any(c => c.Findings.Any(f => f.Aspect == aspect)))
                yield return new(IssueCode.MissingAspect, $"No clue establishes {aspect}.");

        if (!PointsOnlyAt(killer, file, clues))
            yield return new(IssueCode.SolutionNotUnique, "The clues do not single out the killer.");
        else
            foreach (var clue in clues.Where(c => !PointsOnlyAt(killer, file, clues.Where(o => o != c))))
                yield return new(IssueCode.SolutionDependsOnOneClue, $"Without {clue.Id} the case cannot be solved.");
    }

    private static bool PointsOnlyAt(string killer, CaseFile file, IEnumerable<Evidence> clues)
    {
        var remaining = file.Suspects.Select(s => s.Id).ToHashSet();
        foreach (var finding in clues.SelectMany(c => c.Findings)) remaining.IntersectWith(finding.KillerIsAmong);
        return remaining.SetEquals([killer]);
    }

    /// <summary>The most clues that can be chosen without any two sharing a source event.</summary>
    private static int LargestIndependentSet(IReadOnlyList<Evidence> clues, int index = 0, HashSet<string>? used = null)
    {
        if (index == clues.Count) return 0;
        used ??= [];
        var skip = LargestIndependentSet(clues, index + 1, used);
        var sources = clues[index].SourceEventIds;
        if (sources.Any(used.Contains)) return skip;
        return Math.Max(skip, 1 + LargestIndependentSet(clues, index + 1, [.. used, .. sources]));
    }

    private static IEnumerable<ValidationIssue> CheckRedHerrings(CaseFile file, Reachability reached)
    {
        var herrings = file.Evidence.Where(e => e.RedHerring is not null).ToList();
        if (herrings.Count < CaseValidator.MinRedHerrings)
            yield return new(IssueCode.TooFewRedHerrings, $"Expected at least {CaseValidator.MinRedHerrings} red herrings, found {herrings.Count}.");

        foreach (var item in herrings)
        {
            if (item.RedHerring!.SuspectId == file.Truth.KillerId)
                yield return new(IssueCode.RedHerringPointsAtKiller, $"{item.Id} is a red herring about the real killer.");
            if (!reached.Meets(item.RedHerring.ExplainedBy) || string.IsNullOrWhiteSpace(item.RedHerring.InnocentExplanation))
                yield return new(IssueCode.RedHerringUnexplained, $"The innocent explanation for {item.Id} cannot be discovered.");
        }
    }
}
