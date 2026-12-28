namespace Game.Core.Validation;

public enum IssueCode
{
    DuplicateId,
    BrokenReference,
    WrongCount,
    InvalidTimeRange,
    InvalidPassage,
    InvalidRoomPlan,
    FactOutsideEvent,
    TwoPlacesAtOnce,
    ImpossibleTravel,
    UnaccountedTime,
    EventAttendanceMismatch,
    VictimNotAtMurder,
    KillerHadNoOpportunity,
    WitnessedMurder,
    KillerHadNoMeans,
    KnowledgeNotPossible,
    ClaimContradictsTruth,
    LieIsActuallyTrue,
    LieCannotBeExposed,
    KillerHasNoImportantLie,
    TooFewInnocentLies,
    EvidenceNotFromTruth,
    EvidenceUnreachable,
    RoomNeverOpens,
    TooFewIndependentClues,
    ClueExcludesKiller,
    MissingAspect,
    SolutionNotUnique,
    SolutionDependsOnOneClue,
    TooFewRedHerrings,
    RedHerringPointsAtKiller,
    RedHerringUnexplained,
    AccusationOptionsInvalid,
}

/// <summary>
/// One problem with a case. <see cref="Detail"/> can give the solution away, so it may only be
/// written to a .SPOILER file. <see cref="ToString"/> is safe for logs and test output.
/// </summary>
public sealed record ValidationIssue(IssueCode Code, string Detail)
{
    public override string ToString() => Code.ToString();
}

public sealed record ValidationResult(IReadOnlyList<ValidationIssue> Issues)
{
    public bool IsValid => Issues.Count == 0;

    /// <summary>Codes and counts only. Contains no case content.</summary>
    public string SafeSummary() => IsValid
        ? "Valid"
        : string.Join(", ", Issues.GroupBy(i => i.Code).OrderBy(g => g.Key).Select(g => $"{g.Key} x{g.Count()}"));
}
