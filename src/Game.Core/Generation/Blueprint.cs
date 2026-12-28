namespace Game.Core.Generation;

/// <summary>
/// A case with its bones in place and no words yet: who was where at every minute, what each clue proves, and how
/// each lie comes apart. It passes every rule of the validator before a story is written on it.
/// </summary>
/// <param name="File">The case, with every text still empty.</param>
/// <param name="Briefs">What each part has to be about, by ID. These tell the writer the solution.</param>
/// <param name="PublicTimes">Clock times the opening texts may mention.</param>
public sealed record Blueprint(CaseFile File, IReadOnlyDictionary<string, string> Briefs, IReadOnlyList<ClockTime> PublicTimes)
{
    public static Blueprint Create(Random random)
    {
        // Most nights drawn at random have someone in the way. It takes a handful of tries, and far under a second.
        for (var attempt = 0; attempt < 5000; attempt++)
            if (new Planner(random).TryPlan() is { } plan && Validation.CaseValidator.Validate(plan.File).IsValid) return plan;
        throw new InvalidOperationException("No workable night was found.");
    }
}
