namespace Game.Core.Validation;

internal static class ReferenceChecks
{
    public static IEnumerable<ValidationIssue> Run(CaseFile file)
    {
        var truth = file.Truth;
        var rooms = file.FloorPlan.Rooms.Select(r => r.Id).ToHashSet();
        var spots = file.FloorPlan.Rooms.SelectMany(r => r.Spots).Select(s => s.Id).ToHashSet();
        var suspects = file.Suspects.Select(s => s.Id).ToHashSet();
        var people = suspects.Append(file.Victim.Id).ToHashSet();
        var events = truth.Events.Select(e => e.Id).ToHashSet();
        var evidence = file.Evidence.Select(e => e.Id).ToHashSet();
        var lies = file.Suspects.SelectMany(s => s.Lies).Select(l => l.Id).ToHashSet();
        var issues = new List<ValidationIssue>();

        // IDs are unique across the whole case, so one can never be mistaken for another.
        var allIds = file.FloorPlan.Rooms.Select(r => r.Id)
            .Concat(file.FloorPlan.Rooms.SelectMany(r => r.Spots).Select(s => s.Id))
            .Concat(file.Suspects.Select(s => s.Id)).Append(file.Victim.Id)
            .Concat(truth.Events.Select(e => e.Id))
            .Concat(file.Evidence.Select(e => e.Id))
            .Concat(file.Suspects.SelectMany(s => s.Lies).Select(l => l.Id))
            .Concat(file.Suspects.SelectMany(s => s.Claims).Select(c => c.Id))
            .Concat(file.Suspects.SelectMany(s => s.Knowledge).Select(k => k.Id))
            .Concat(file.Accusation.Motives.Select(o => o.Id))
            .Concat(file.Accusation.Methods.Select(o => o.Id));
        foreach (var group in allIds.GroupBy(id => id).Where(g => g.Count() > 1))
            issues.Add(new(IssueCode.DuplicateId, $"ID '{group.Key}' is used {group.Count()} times."));

        if (file.Suspects.Count != CaseValidator.SuspectCount)
            issues.Add(new(IssueCode.WrongCount, $"Expected {CaseValidator.SuspectCount} suspects, found {file.Suspects.Count}."));
        if (file.Evidence.Count != CaseValidator.EvidenceCount)
            issues.Add(new(IssueCode.WrongCount, $"Expected {CaseValidator.EvidenceCount} pieces of evidence, found {file.Evidence.Count}."));

        foreach (var passage in file.FloorPlan.Passages)
        {
            Check(rooms, passage.A, "passage");
            Check(rooms, passage.B, "passage");
            if (passage.Minutes < 1 || passage.A == passage.B)
                issues.Add(new(IssueCode.InvalidPassage, $"Passage {passage.A}-{passage.B} must join two rooms and take at least a minute."));
        }
        foreach (var (room, index) in file.FloorPlan.Rooms.Select((r, i) => (r, i)))
            if (room.Plan is not { X: >= 0, Y: >= 0, Width: > 0, Height: > 0 }
                || file.FloorPlan.Rooms.Take(index).Any(other => Overlap(room.Plan, other.Plan)))
                issues.Add(new(IssueCode.InvalidRoomPlan, $"{room.Id} does not fit on the map."));
        foreach (var room in file.FloorPlan.Rooms.Where(r => r.Lock is not null))
            CheckRequirement(room.Lock!.OpensWith, $"lock on {room.Id}");

        Check(suspects, truth.KillerId, "killer");
        Check(events, truth.MurderEventId, "murder event");
        Check(events, truth.MeansEventId, "means event");
        Range(truth.NightStarts, truth.NightEnds, "night");
        foreach (var move in truth.Movements)
        {
            Check(people, move.PersonId, "movement");
            Check(rooms, move.RoomId, "movement");
            Range(move.From, move.To, $"movement of {move.PersonId}");
        }
        foreach (var item in truth.Events)
        {
            Check(rooms, item.RoomId, item.Id);
            CheckAll(people, item.People, item.Id);
            Range(item.From, item.To, item.Id);
        }

        foreach (var suspect in file.Suspects)
        {
            var claims = suspect.Claims.Select(c => c.Id).ToHashSet();
            foreach (var claim in suspect.Claims)
            {
                if (claim.RoomId is not null) Check(rooms, claim.RoomId, claim.Id);
                var given = new[] { claim.RoomId is not null, claim.From is not null, claim.To is not null };
                if (given.Distinct().Count() > 1)
                    issues.Add(new(IssueCode.InvalidTimeRange, $"{claim.Id} needs a room, a start and an end together."));
                else if (claim.From is { } from && claim.To is { } to)
                    Range(from, to, claim.Id);
            }
            foreach (var known in suspect.Knowledge)
            {
                if (known.EventId is not null) Check(events, known.EventId, known.Id);
                else if (known.Source != KnowledgeSource.Background)
                    issues.Add(new(IssueCode.BrokenReference, $"{known.Id} must name the event it comes from."));
            }
            foreach (var lie in suspect.Lies)
            {
                Check(claims, lie.ClaimId, lie.Id);
                CheckSome(events, lie.TruthEventIds, lie.Id);
                CheckAll(evidence, lie.ExposedBy, lie.Id);
            }
        }

        foreach (var item in file.Evidence)
        {
            CheckAll(events, item.SourceEventIds, item.Id);
            var targets = item.Obtain.By switch
            {
                ObtainBy.Search => spots,
                ObtainBy.Inspect => evidence,
                ObtainBy.BrokenLie => lies,
                _ => null,
            };
            if (targets is not null) Check(targets, item.Obtain.TargetId, item.Id);
            foreach (var finding in item.Findings) CheckSome(suspects, finding.KillerIsAmong, item.Id);
            if (item.RedHerring is { } herring)
            {
                Check(suspects, herring.SuspectId, item.Id);
                CheckRequirement(herring.ExplainedBy, item.Id);
            }
        }

        foreach (var fact in file.OpeningTimeline
                     .Concat(file.Evidence.SelectMany(e => e.Details).Select(d => d.Proves).OfType<TimelineFact>())
                     .Concat(file.Suspects.SelectMany(s => s.Lies).SelectMany(l => l.Proves)))
        {
            Check(events, fact.EventId, "timeline fact");
            Range(fact.From, fact.To, "timeline fact");
            var source = truth.Events.FirstOrDefault(e => e.Id == fact.EventId);
            if (source is not null && source.From <= source.To && (fact.From < source.From || fact.To > source.To))
                issues.Add(new(IssueCode.FactOutsideEvent, $"A timeline fact about {source.Id} falls outside it."));
        }

        Check(file.Accusation.Motives.Select(o => o.Id).ToHashSet(), truth.MotiveId, "motive");
        Check(file.Accusation.Methods.Select(o => o.Id).ToHashSet(), truth.MethodId, "method");
        return issues;

        static bool Overlap(RoomPlan a, RoomPlan b) =>
            a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

        void Check(HashSet<string> known, string? id, string where)
        {
            if (id is null || !known.Contains(id))
                issues.Add(new(IssueCode.BrokenReference, $"{where} refers to '{id}', which does not exist."));
        }

        void CheckAll(HashSet<string> known, IEnumerable<string> ids, string where)
        {
            foreach (var id in ids) Check(known, id, where);
        }

        void CheckSome(HashSet<string> known, IReadOnlyList<string> ids, string where)
        {
            if (ids.Count == 0) issues.Add(new(IssueCode.BrokenReference, $"{where} has an empty list where at least one ID is needed."));
            CheckAll(known, ids, where);
        }

        void CheckRequirement(Requirement requirement, string where)
        {
            CheckAll(evidence, requirement.EvidenceIds, where);
            CheckAll(lies, requirement.LieIds, where);
            if (requirement.EvidenceIds.Count + requirement.LieIds.Count == 0)
                issues.Add(new(IssueCode.BrokenReference, $"{where} has an empty requirement."));
        }

        void Range(ClockTime from, ClockTime to, string where)
        {
            if (to < from) issues.Add(new(IssueCode.InvalidTimeRange, $"{where} ends before it starts."));
        }
    }
}
