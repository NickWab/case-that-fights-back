namespace Game.Core.Validation;

/// <summary>Checks that a case is consistent, fair and solvable. Ordinary code, no AI.</summary>
public static class CaseValidator
{
    public const int SuspectCount = 4;
    public const int EvidenceCount = 10;
    public const int MinIndependentClues = 3;
    public const int MinRedHerrings = 2;
    public const int MinInnocentLiars = 2;
    public const int MinAccusationOptions = 4;
    /// <summary>Extra minutes someone may take between rooms before their time counts as unaccounted for.</summary>
    public const int MaxDawdleMinutes = 2;

    public static ValidationResult Validate(CaseFile file)
    {
        // The later checks look things up by ID, so they only run once every reference is sound.
        var references = ReferenceChecks.Run(file).ToList();
        if (references.Count > 0) return new ValidationResult(references);

        return new ValidationResult(
        [
            .. TimelineChecks.Run(file),
            .. SuspectChecks.Run(file),
            .. FairnessChecks.Run(file),
        ]);
    }
}
