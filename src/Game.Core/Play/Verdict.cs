namespace Game.Core.Play;

public sealed record ScoreLine(string Label, int Points, int OutOf);

public sealed record Verdict(bool Solved, int Total, IReadOnlyList<ScoreLine> Lines)
{
    public const int PointsPerNudge = 3;
    private const int FreeQuestions = 40;
    private const int MaxQuestionPenalty = 5;

    public static Verdict For(CaseFile file, Progress progress)
    {
        var accusation = progress.Accusation ?? throw new InvalidOperationException("Nobody has been accused.");
        var truth = file.Truth;
        var good = accusation.EvidenceIds.Count(id => Supports(file, file.Evidence.Single(e => e.Id == id)));
        var questions = progress.Turns.Values.Sum(turns => turns.Count(t => t.Kind == TurnKind.Ask));
        var penalty = Math.Min(MaxQuestionPenalty, Math.Max(0, questions - FreeQuestions + 9) / 10);

        List<ScoreLine> lines =
        [
            new("Killer", accusation.SuspectId == truth.KillerId ? 40 : 0, 40),
            new("Motive", accusation.MotiveId == truth.MotiveId ? 20 : 0, 20),
            new("Method", accusation.MethodId == truth.MethodId ? 20 : 0, 20),
            new("Supporting evidence", (int)Math.Round(20.0 * good / CaseEngine.MaxSupportingEvidence), 20),
        ];
        if (penalty > 0) lines.Add(new($"{questions} questions asked", -penalty, 0));
        if (progress.Nudges > 0) lines.Add(new(progress.Nudges == 1 ? "1 hint" : $"{progress.Nudges} hints", -PointsPerNudge * progress.Nudges, 0));
        return new(accusation.SuspectId == truth.KillerId, Math.Max(0, lines.Sum(l => l.Points)), lines);
    }

    /// <summary>Evidence worth showing a court: it singles out the killer, or catches them in a lie.</summary>
    public static bool Supports(CaseFile file, Evidence item) => IsClue(file, item) || KillersLie(file, item) is not null;

    /// <summary>The lie of the killer's that this evidence exposes, if there is one.</summary>
    public static Lie? KillersLie(CaseFile file, Evidence item) =>
        file.Suspects.Single(s => s.Id == file.Truth.KillerId).Lies.FirstOrDefault(l => l.ExposedBy.Contains(item.Id));

    /// <summary>Evidence that helps to single out the killer.</summary>
    public static bool IsClue(CaseFile file, Evidence item) =>
        item.Findings.Any(f => f.KillerIsAmong.Contains(file.Truth.KillerId) && f.KillerIsAmong.Count < file.Suspects.Count);
}
