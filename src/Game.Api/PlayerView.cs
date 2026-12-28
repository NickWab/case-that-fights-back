using Game.Core;
using Game.Core.Play;

namespace Game.Api;

// Everything the browser may receive. These types are written out in full on purpose: no type from
// CaseFile that carries hidden facts may appear here, and nothing undiscovered may be counted, named
// or hinted at. Tests search every response for hidden text.

public sealed record CaseSummary(string Id, string Title, string Place, DateTimeOffset UpdatedAt, bool Closed, int EvidenceFound, int EvidenceTotal, int Questions);

public sealed record PlayerView(
    string Id, int Version, string Title, string Place, string PlaceDescription, Scenery? Scenery, bool Closed,
    VictimView Victim, IReadOnlyList<string> OpeningFacts,
    IReadOnlyList<RoomView> Rooms, IReadOnlyList<PassageView> Passages,
    IReadOnlyList<SuspectView> Suspects,
    IReadOnlyList<EvidenceView> Evidence, int EvidenceTotal,
    IReadOnlyList<TimelineView> Timeline,
    Board Board, int Questions);

public sealed record VictimView(string Name, int Age, string Occupation, string Description);
public sealed record PassageView(string A, string B);
public sealed record RoomView(string Id, string Name, string Description, RoomPlan Plan, string? Locked, IReadOnlyList<SpotView> Spots);
public sealed record SpotView(string Id, string Name, bool Searched, string? Result);

public enum Mood { Composed, Defensive, Shaken, Exposed }

public sealed record SuspectView(
    string Id, string Name, int Age, string Occupation, string PublicFacts, Look Look, Voice Voice, string Statement,
    Mood Mood, string Status, IReadOnlyList<CrackView> Cracks, IReadOnlyList<TurnView> Turns);

/// <summary>A lie the player has started to break. Named by the claim it concerns.</summary>
public sealed record CrackView(string ClaimId, string Claim, LieStage Stage, string Note, bool CanPress, bool NeedsMoreProof);

public sealed record TurnView(string Id, TurnKind Kind, string? Text, string? EvidenceId, string? ClaimId, LieStage? Moved, IReadOnlyList<string> Found, string? Reply);

public sealed record EvidenceView(string Id, string Name, EvidenceKind Kind, string Description, string Where, IReadOnlyList<DetailView> Details);
public sealed record DetailView(string Label, string? Text);

public enum Standing { Claimed, Proven, Disproven }
public sealed record TimelineView(ClockTime From, ClockTime To, string Text, Standing Standing, string? SuspectId, string Source);

public sealed record AccusationChoices(IReadOnlyList<AccusationOption> Motives, IReadOnlyList<AccusationOption> Methods, int MaxEvidence);

public sealed record ActionResponse(ActionResult Result, PlayerView View);

public static class PlayerViews
{
    public static CaseSummary Summary(GameSession game)
    {
        var (file, progress) = (game.File, game.Progress);
        return new(progress.GameId, file.Title, file.Setting.Name, progress.UpdatedAt, progress.Accusation is not null,
            progress.Evidence.Count, file.Evidence.Count, Questions(progress));
    }

    public static PlayerView For(CaseEngine engine, Progress progress)
    {
        var file = engine.File;
        return new(progress.GameId, progress.Version, file.Title, file.Setting.Name, file.Setting.Description, file.Setting.Scenery, progress.Accusation is not null,
            new(file.Victim.Name, file.Victim.Age, file.Victim.Occupation, file.Victim.Description), file.OpeningFacts,
            [.. file.FloorPlan.Rooms.Select(r => RoomFor(engine, progress, r))],
            [.. file.FloorPlan.Passages.Select(p => new PassageView(p.A, p.B))],
            [.. file.Suspects.Select(s => SuspectFor(progress, s))],
            [.. progress.Evidence.Select(found => EvidenceFor(file, found))], file.Evidence.Count,
            Timeline(file, progress), progress.Board, Questions(progress));
    }

    public static AccusationChoices Choices(CaseFile file) =>
        new(file.Accusation.Motives, file.Accusation.Methods, CaseEngine.MaxSupportingEvidence);

    private static int Questions(Progress progress) => progress.Turns.Values.Sum(turns => turns.Count(t => t.Kind == TurnKind.Ask));

    private static RoomView RoomFor(CaseEngine engine, Progress progress, Room room)
    {
        if (!engine.IsOpen(room, progress)) return new(room.Id, room.Name, room.Description, room.Plan, room.Lock!.Reason, []);

        return new(room.Id, room.Name, room.Description, room.Plan, null, [.. room.Spots.Select(spot =>
        {
            if (!progress.SearchedSpots.Contains(spot.Id)) return new SpotView(spot.Id, spot.Name, false, null);
            var item = engine.File.Evidence.FirstOrDefault(e => e.Obtain.By == ObtainBy.Search && e.Obtain.TargetId == spot.Id);
            return new SpotView(spot.Id, spot.Name, true, item is null ? spot.NothingFound : $"You found: {item.Name}.");
        })]);
    }

    private static SuspectView SuspectFor(Progress progress, Suspect suspect)
    {
        var turns = progress.TurnsWith(suspect.Id);
        var cracks = suspect.Lies.Where(l => progress.StageOf(l.Id) > LieStage.Held).Select(lie =>
        {
            var state = progress.Lies[lie.Id];
            var canPress = CaseEngine.CanPress(lie, state);
            var note = state.Stage switch
            {
                LieStage.Denial => lie.Stages.Denial,
                LieStage.PartialAdmission => lie.Stages.PartialAdmission,
                _ => lie.Stages.Truth,
            };
            return new CrackView(lie.ClaimId, suspect.Claims.Single(c => c.Id == lie.ClaimId).Text, state.Stage, note, canPress,
                state.Stage == LieStage.PartialAdmission && !canPress);
        }).ToList();

        // The face follows the last lie that moved, and settles again once the talk moves on.
        var lastMove = turns.LastOrDefault(t => t.Beat is not null);
        var mood = lastMove?.Beat!.Stage switch
        {
            LieStage.Denial => Mood.Defensive,
            LieStage.PartialAdmission => Mood.Shaken,
            LieStage.Truth => lastMove == turns[^1] ? Mood.Exposed : Mood.Shaken,
            _ => Mood.Composed,
        };
        var status = cracks.Any(c => c.Stage == LieStage.Truth) ? "Story changed"
            : cracks.Count > 0 ? "Story cracking"
            : turns.Count > 0 ? "Interviewed"
            : "Statement on file";

        return new(suspect.Id, suspect.Name, suspect.Age, suspect.Occupation, suspect.PublicFacts, suspect.Look, suspect.Voice ?? Voice.For(suspect.Look), suspect.OpeningStatement,
            mood, status, cracks,
            [.. turns.Select(t => new TurnView(t.Id, t.Kind, t.Text, t.EvidenceId, t.ClaimId, t.Beat?.Stage, t.Found, t.Reply))]);
    }

    private static EvidenceView EvidenceFor(CaseFile file, FoundEvidence found)
    {
        var item = file.Evidence.Single(e => e.Id == found.Id);
        return new(item.Id, item.Name, item.Kind, item.Description, found.Where,
            [.. item.Details.Select((d, i) => new DetailView(d.Label, found.Inspected.Contains(i) ? d.Text : null))]);
    }

    private static IReadOnlyList<TimelineView> Timeline(CaseFile file, Progress progress)
    {
        var entries = file.OpeningTimeline.Select(f => Proven(f, "Case file")).ToList();

        foreach (var suspect in file.Suspects)
        {
            foreach (var claim in suspect.Claims.Where(c => c.RoomId is not null))
            {
                var lie = suspect.Lies.FirstOrDefault(l => l.ClaimId == claim.Id);
                var broken = lie is not null && progress.StageOf(lie.Id) == LieStage.Truth;
                entries.Add(new(claim.From!.Value, claim.To!.Value, claim.Text, broken ? Standing.Disproven : Standing.Claimed, suspect.Id,
                    $"{suspect.Name}'s statement"));
            }
            foreach (var lie in suspect.Lies.Where(l => progress.StageOf(l.Id) == LieStage.Truth))
                entries.AddRange(lie.Proves.Select(f => Proven(f, $"{suspect.Name}, under questioning", suspect.Id)));
        }

        foreach (var found in progress.Evidence)
        {
            var item = file.Evidence.Single(e => e.Id == found.Id);
            entries.AddRange(found.Inspected.Select(i => item.Details[i].Proves).OfType<TimelineFact>().Select(f => Proven(f, item.Name)));
        }

        return [.. entries.OrderBy(e => e.From).ThenBy(e => e.To)];

        static TimelineView Proven(TimelineFact fact, string source, string? suspectId = null) =>
            new(fact.From, fact.To, fact.Text, Standing.Proven, suspectId, source);
    }
}
