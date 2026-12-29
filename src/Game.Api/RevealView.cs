using Game.Core;
using Game.Core.Play;

namespace Game.Api;

// The only types that carry the solution. They can be built only once an accusation has been made.

public sealed record RevealView(
    bool Solved, int Score, IReadOnlyList<ScoreLine> Lines,
    string AccusedId, string KillerId, string Motive, string Method, string Summary,
    ClockTime Starts, ClockTime Ends, ClockTime MurderAt, string MurderRoomId,
    IReadOnlyList<PersonView> People, IReadOnlyList<MoveView> Movements, IReadOnlyList<MomentView> Moments,
    IReadOnlyList<LieView> Lies, IReadOnlyList<ExplainedView> Clues, IReadOnlyList<ExplainedView> RedHerrings);

public sealed record PersonView(string Id, string Name);
public sealed record MoveView(string PersonId, string RoomId, ClockTime From, ClockTime To);
public sealed record MomentView(ClockTime At, string RoomId, IReadOnlyList<string> People, string Text);
public sealed record LieView(string SuspectId, string Claim, string Truth, string Reason, bool Broken);
public sealed record ExplainedView(string Name, EvidenceKind Kind, string Text, bool Found, bool Used);

public static class Reveals
{
    public static RevealView? For(CaseFile file, Progress progress)
    {
        if (progress.Accusation is not { } accusation) return null;

        var truth = file.Truth;
        var verdict = Verdict.For(file, progress);
        var murder = truth.Events.Single(e => e.Id == truth.MurderEventId);
        return new(verdict.Solved, verdict.Total, verdict.Lines,
            accusation.SuspectId, truth.KillerId,
            file.Accusation.Motives.Single(o => o.Id == truth.MotiveId).Text, file.Accusation.Methods.Single(o => o.Id == truth.MethodId).Text,
            truth.Summary, truth.NightStarts, truth.NightEnds, murder.From, murder.RoomId,
            [new(file.Victim.Id, file.Victim.Name), .. file.Suspects.Select(s => new PersonView(s.Id, s.Name))],
            [.. truth.Movements.OrderBy(m => m.From).Select(m => new MoveView(m.PersonId, m.RoomId, m.From, m.To))],
            [.. truth.Events.OrderBy(e => e.From).Select(e => new MomentView(e.From, e.RoomId, e.People, e.Description))],
            [.. file.Suspects.SelectMany(s => s.Lies.Select(l => new LieView(s.Id, s.Claims.Single(c => c.Id == l.ClaimId).Text,
                l.Stages.Truth, l.Reason, progress.StageOf(l.Id) == LieStage.Truth)))],
            [.. file.Evidence.Where(e => Verdict.Supports(file, e)).Select(e => Explain(e, Reasoning(e)))],
            [.. file.Evidence.Where(e => e.RedHerring is not null).Select(e => Explain(e, e.RedHerring!.InnocentExplanation))]);

        string Reasoning(Evidence item)
        {
            if (item.Findings.Count > 0) return string.Join(' ', item.Findings.Select(f => f.Reasoning));
            var liar = file.Suspects.Single(s => s.Id == truth.KillerId);
            return $"It breaks {liar.Name}'s story: \"{liar.Claims.Single(c => c.Id == Verdict.KillersLie(file, item)!.ClaimId).Text}\"";
        }

        ExplainedView Explain(Evidence item, string text) =>
            new(item.Name, item.Kind, text, progress.Has(item.Id), accusation.EvidenceIds.Contains(item.Id));
    }
}
