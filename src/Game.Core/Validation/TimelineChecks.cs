namespace Game.Core.Validation;

internal static class TimelineChecks
{
    public static IEnumerable<ValidationIssue> Run(CaseFile file)
    {
        var truth = file.Truth;
        var murder = truth.Events.Single(e => e.Id == truth.MurderEventId);

        foreach (var personId in file.Suspects.Select(s => s.Id).Append(file.Victim.Id))
            foreach (var issue in CheckMovements(file, personId))
                yield return issue;

        foreach (var item in truth.Events)
            foreach (var personId in item.People)
                if (!WasPresent(truth, personId, item.RoomId, item.From, item.To))
                    yield return new(IssueCode.EventAttendanceMismatch, $"{personId} is not in {item.RoomId} for all of {item.Id}.");

        // The murder: both present, nobody else there, and the body stays where it fell.
        if (!murder.People.Contains(file.Victim.Id)
            || !WasPresent(truth, file.Victim.Id, murder.RoomId, murder.From, truth.NightEnds))
            yield return new(IssueCode.VictimNotAtMurder, "The victim is not in the murder room from the murder until the end of the night.");

        if (!murder.People.Contains(truth.KillerId)
            || !WasPresent(truth, truth.KillerId, murder.RoomId, murder.From, murder.To))
            yield return new(IssueCode.KillerHadNoOpportunity, "The killer is not in the murder room at the time of the murder.");

        var others = file.Suspects.Where(s => s.Id != truth.KillerId);
        foreach (var other in others)
            if (murder.People.Contains(other.Id) || Overlaps(truth, other.Id, murder.RoomId, murder.From, murder.To))
                yield return new(IssueCode.WitnessedMurder, $"{other.Id} is in the murder room during the murder.");

        var means = truth.Events.Single(e => e.Id == truth.MeansEventId);
        if (!means.People.Contains(truth.KillerId) || means.From > murder.From)
            yield return new(IssueCode.KillerHadNoMeans, "The killer does not obtain the means before the murder.");
    }

    private static IEnumerable<ValidationIssue> CheckMovements(CaseFile file, string personId)
    {
        var truth = file.Truth;
        var moves = truth.Movements.Where(m => m.PersonId == personId).OrderBy(m => m.From).ThenBy(m => m.To).ToList();
        if (moves.Count == 0 || moves[0].From > truth.NightStarts || moves.Max(m => m.To) < truth.NightEnds)
            yield return new(IssueCode.UnaccountedTime, $"{personId} is not accounted for across the whole night.");

        foreach (var (before, after) in moves.Zip(moves.Skip(1)))
        {
            var gap = after.From - before.To;
            var walk = file.FloorPlan.TravelMinutes(before.RoomId, after.RoomId);
            if (gap < 0)
                yield return new(IssueCode.TwoPlacesAtOnce, $"{personId} is in {before.RoomId} and {after.RoomId} at {after.From}.");
            else if (walk is null || gap < walk)
                yield return new(IssueCode.ImpossibleTravel, $"{personId} cannot walk {before.RoomId} to {after.RoomId} in {gap} min at {before.To}.");
            else if (gap > walk + CaseValidator.MaxDawdleMinutes)
                yield return new(IssueCode.UnaccountedTime, $"{personId} takes {gap} min between {before.RoomId} and {after.RoomId} at {before.To}.");
        }
    }

    public static bool WasPresent(Truth truth, string personId, string roomId, ClockTime from, ClockTime to) =>
        truth.Movements.Any(m => m.PersonId == personId && m.RoomId == roomId && m.From <= from && m.To >= to);

    public static bool Overlaps(Truth truth, string personId, string roomId, ClockTime from, ClockTime to) =>
        truth.Movements.Any(m => m.PersonId == personId && m.RoomId == roomId && m.From <= to && m.To >= from);
}
