using System.Text.Json;

namespace Game.Core.Play;

/// <summary>Everything the player has done and discovered. This is the save file.</summary>
public sealed class Progress
{
    public required string GameId { get; init; }
    /// <summary>The action that started the game, so a retried start does not open a second one.</summary>
    public required string StartedBy { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; set; }
    /// <summary>Goes up with every save, so the browser can ignore a response that arrives late.</summary>
    public int Version { get; set; }

    public List<FoundEvidence> Evidence { get; init; } = [];
    public List<string> SearchedSpots { get; init; } = [];
    public Dictionary<string, LieProgress> Lies { get; init; } = [];
    public Dictionary<string, List<Turn>> Turns { get; init; } = [];
    public Board Board { get; set; } = new(0, [], []);
    /// <summary>How often the player asked for a hint.</summary>
    public int Nudges { get; set; }
    public Accusation? Accusation { get; set; }
    /// <summary>Actions already carried out, with their results, so a retry never repeats one.</summary>
    public Dictionary<string, ActionResult> Handled { get; init; } = [];

    public bool Has(string evidenceId) => Evidence.Any(e => e.Id == evidenceId);
    public LieStage StageOf(string lieId) => Lies.TryGetValue(lieId, out var lie) ? lie.Stage : LieStage.Held;
    public IReadOnlyList<Turn> TurnsWith(string suspectId) => Turns.TryGetValue(suspectId, out var turns) ? turns : [];

    public Progress Copy() =>
        JsonSerializer.Deserialize<Progress>(JsonSerializer.Serialize(this, CaseJson.Options), CaseJson.Options)!;
}

/// <summary><paramref name="Inspected"/> holds the positions of the details looked at so far.</summary>
public sealed record FoundEvidence(string Id, string Where, List<int> Inspected);

public enum LieStage { Held, Denial, PartialAdmission, Truth }

public sealed class LieProgress
{
    public LieStage Stage { get; set; }
    public List<string> Presented { get; init; } = [];
}

public enum TurnKind { Ask, Present, Press }

public sealed class Turn
{
    public required string Id { get; init; }
    public required TurnKind Kind { get; init; }
    public string? Text { get; init; }
    public string? EvidenceId { get; init; }
    public string? ClaimId { get; init; }
    /// <summary>For shown evidence: the details the player had noticed by then.</summary>
    public List<int> Noticed { get; init; } = [];
    /// <summary>Set by the rules when this turn moved a lie on.</summary>
    public LieBeat? Beat { get; init; }
    public List<string> Found { get; init; } = [];
    /// <summary>Null until the suspect has finished answering.</summary>
    public string? Reply { get; set; }
}

public sealed record LieBeat(string LieId, LieStage Stage);

/// <summary>What a search or inspection turned up.</summary>
public sealed record ActionResult(IReadOnlyList<string> Found, IReadOnlyList<string> OpenedRooms, string? Text = null);

public sealed record Board(long Revision, IReadOnlyList<BoardCard> Cards, IReadOnlyList<BoardString> Strings);
/// <summary><paramref name="Text"/> is only used by notes, whose IDs start with "note-".</summary>
public sealed record BoardCard(string Id, double X, double Y, string? Text = null);
public sealed record BoardString(string A, string B);

public sealed record Accusation(string SuspectId, string MotiveId, string MethodId, IReadOnlyList<string> EvidenceIds);
