namespace Game.Core.Validation;

/// <summary>
/// Finds everything a player can reach using only searches, inspections and presented evidence.
/// Nothing here depends on what a suspect says in conversation.
/// </summary>
public sealed record Reachability(
    IReadOnlySet<string> EvidenceIds, IReadOnlySet<string> OpenRoomIds, IReadOnlySet<string> BrokenLieIds)
{
    /// <summary>Exposing items a player must present before the full truth about the lie comes out.</summary>
    public static int ItemsNeededToBreak(Lie lie) => lie.Important ? 2 : 1;

    public bool Meets(Requirement requirement) =>
        requirement.EvidenceIds.All(EvidenceIds.Contains) && requirement.LieIds.All(BrokenLieIds.Contains);

    public static Reachability Explore(CaseFile file)
    {
        var evidence = new HashSet<string>();
        var rooms = new HashSet<string>();
        var lies = new HashSet<string>();
        var reached = new Reachability(evidence, rooms, lies);
        var spotRooms = file.FloorPlan.Rooms
            .SelectMany(r => r.Spots, (room, spot) => (room, spot))
            .ToDictionary(x => x.spot.Id, x => x.room.Id);

        bool changed;
        do
        {
            changed = false;

            foreach (var room in file.FloorPlan.Rooms)
                if (room.Lock is null || reached.Meets(room.Lock.OpensWith))
                    changed |= rooms.Add(room.Id);

            foreach (var item in file.Evidence)
                if (CanObtain(item.Obtain))
                    changed |= evidence.Add(item.Id);

            foreach (var lie in file.Suspects.SelectMany(s => s.Lies))
                if (lie.ExposedBy.Distinct().Count(evidence.Contains) >= ItemsNeededToBreak(lie))
                    changed |= lies.Add(lie.Id);
        } while (changed);

        return reached;

        bool CanObtain(Obtain obtain) => obtain.By switch
        {
            ObtainBy.OnFile => true,
            ObtainBy.Search => rooms.Contains(spotRooms[obtain.TargetId!]),
            ObtainBy.Inspect => evidence.Contains(obtain.TargetId!),
            ObtainBy.BrokenLie => lies.Contains(obtain.TargetId!),
            _ => false,
        };
    }
}
