namespace Game.Core;

/// <summary>
/// A complete case, including its hidden solution. Server only: this type and everything it
/// contains must never be returned by the API. Immutable once it has been validated.
/// </summary>
public sealed record CaseFile(
    string Id,
    string Title,
    Setting Setting,
    FloorPlan FloorPlan,
    Victim Victim,
    IReadOnlyList<string> OpeningFacts,
    Truth Truth,
    IReadOnlyList<Suspect> Suspects,
    IReadOnlyList<Evidence> Evidence,
    AccusationOptions Accusation);

public sealed record Setting(string Name, string Description);

public sealed record Victim(string Id, string Name, int Age, string Occupation, string Description);

// ---- Place -----------------------------------------------------------------------------------

public sealed record Room(string Id, string Name, string Description, IReadOnlyList<Spot> Spots, RoomLock? Lock = null);

/// <summary>Something in a room the player can search. <paramref name="NothingFound"/> is shown when it holds no evidence.</summary>
public sealed record Spot(string Id, string Name, string NothingFound);

public sealed record RoomLock(string Reason, Requirement OpensWith);

public sealed record Passage(string A, string B, int Minutes);

// ---- Hidden truth ----------------------------------------------------------------------------

public sealed record Truth(
    string KillerId,
    string MotiveId,
    string MethodId,
    string MurderEventId,
    // The earlier event in which the killer obtained the means.
    string MeansEventId,
    ClockTime NightStarts,
    ClockTime NightEnds,
    string Summary,
    IReadOnlyList<Movement> Movements,
    IReadOnlyList<TruthEvent> Events);

/// <summary>One person's stay in one room. Gaps between stays are walking time.</summary>
public sealed record Movement(string PersonId, string RoomId, ClockTime From, ClockTime To);

public sealed record TruthEvent(
    string Id, ClockTime From, ClockTime To, string RoomId, IReadOnlyList<string> People, string Description);

// ---- Suspects --------------------------------------------------------------------------------

public sealed record Suspect(
    string Id,
    string Name,
    int Age,
    string Occupation,
    string PublicFacts,
    string Personality,
    string OpeningStatement,
    IReadOnlyList<Claim> Claims,
    IReadOnlyList<Knowledge> Knowledge,
    IReadOnlyList<Lie> Lies);

/// <summary>Something said in the opening statement. Place and time are given together or not at all.</summary>
public sealed record Claim(string Id, string Text, string? RoomId = null, ClockTime? From = null, ClockTime? To = null);

public enum KnowledgeSource { Did, Saw, Heard, Background }

/// <summary>One thing a suspect knows. Everything except background is tied to a true event.</summary>
public sealed record Knowledge(string Id, KnowledgeSource Source, string Text, string? EventId = null);

public sealed record Lie(
    string Id,
    string ClaimId,
    bool Important,
    string Reason,
    IReadOnlyList<string> TruthEventIds,
    IReadOnlyList<string> ExposedBy,
    LieStages Stages);

public sealed record LieStages(string Denial, string PartialAdmission, string Truth);

// ---- Evidence --------------------------------------------------------------------------------

public sealed record Evidence(
    string Id,
    string Name,
    string Description,
    IReadOnlyList<EvidenceDetail> Details,
    Obtain Obtain,
    IReadOnlyList<string> SourceEventIds,
    IReadOnlyList<Finding> Findings,
    RedHerring? RedHerring = null);

public sealed record EvidenceDetail(string Label, string Text);

public enum ObtainBy { OnFile, Search, Inspect, BrokenLie }

/// <summary><paramref name="TargetId"/> is a spot, a piece of evidence or a lie. It is null for evidence on file.</summary>
public sealed record Obtain(ObtainBy By, string? TargetId = null);

public enum Aspect { Means, Motive, Opportunity }

/// <summary>What a clue establishes: the killer must be one of these suspects.</summary>
public sealed record Finding(Aspect Aspect, IReadOnlyList<string> KillerIsAmong, string Reasoning);

public sealed record RedHerring(string SuspectId, string Suspicion, string InnocentExplanation, Requirement ExplainedBy);

/// <summary>Holds when all the evidence is discovered and all the lies are fully broken.</summary>
public sealed record Requirement(IReadOnlyList<string> EvidenceIds, IReadOnlyList<string> LieIds);

// ---- Accusation ------------------------------------------------------------------------------

public sealed record AccusationOptions(IReadOnlyList<AccusationOption> Motives, IReadOnlyList<AccusationOption> Methods);

public sealed record AccusationOption(string Id, string Text);
