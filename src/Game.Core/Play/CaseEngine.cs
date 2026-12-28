namespace Game.Core.Play;

/// <summary>A move the rules do not allow. The message is shown to the player, so it must never hint at hidden facts.</summary>
public sealed class RuleException(string message, bool conflict = false) : Exception(message)
{
    /// <summary>True when the move was fine but the game has moved on.</summary>
    public bool Conflict { get; } = conflict;
}

public sealed record TurnRequest(string Id, TurnKind Kind, string? Text = null, string? EvidenceId = null, string? ClaimId = null);

/// <summary>The rules of play. Decides every discovery and every step of a lie; no AI is involved.</summary>
public sealed class CaseEngine(CaseFile file)
{
    public const int MaxQuestionLength = 500;
    public const int MaxNoteLength = 300;
    public const int MaxBoardCards = 60;
    public const int MaxBoardStrings = 120;
    public const int MaxSupportingEvidence = 3;

    public CaseFile File { get; } = file;

    public Progress Start(string gameId, string startedBy, DateTimeOffset now)
    {
        var progress = new Progress { GameId = gameId, StartedBy = startedBy, StartedAt = now, UpdatedAt = now };
        Collect(progress);
        return progress;
    }

    public bool IsOpen(Room room, Progress progress) => room.Lock is null || Meets(room.Lock.OpensWith, progress);

    public ActionResult Search(Progress progress, string actionId, string spotId) => Once(progress, actionId, () =>
    {
        var room = File.FloorPlan.Rooms.FirstOrDefault(r => r.Spots.Any(s => s.Id == spotId));
        if (room is null || !IsOpen(room, progress)) throw new RuleException("You can't search there.");

        var spot = room.Spots.Single(s => s.Id == spotId);
        if (!progress.SearchedSpots.Contains(spotId)) progress.SearchedSpots.Add(spotId);
        var hidden = File.Evidence.Any(e => e.Obtain.By == ObtainBy.Search && e.Obtain.TargetId == spotId);
        return hidden ? null : spot.NothingFound;
    });

    public ActionResult Inspect(Progress progress, string actionId, string evidenceId, int detail) => Once(progress, actionId, () =>
    {
        var found = progress.Evidence.FirstOrDefault(e => e.Id == evidenceId) ?? throw NotHeld();
        if (detail < 0 || detail >= Evidence(evidenceId).Details.Count) throw new RuleException("There is nothing more to see there.");
        if (!found.Inspected.Contains(detail)) found.Inspected.Add(detail);
        return null;
    });

    /// <summary>
    /// A hint, worked out from where the player stands. It only ever names what they already have, and never says what
    /// anything means.
    /// </summary>
    public ActionResult Nudge(Progress progress, string actionId) => Once(progress, actionId, () =>
    {
        progress.Nudges++;
        var held = progress.Evidence.Select(e => (Found: e, Item: Evidence(e.Id))).ToList();
        var stories = File.Suspects.SelectMany(s => s.Lies, (s, l) => (Suspect: s, Lie: l)).ToList();

        var unsearched = File.FloorPlan.Rooms.FirstOrDefault(r => IsOpen(r, progress) && r.Spots.Any(s => !progress.SearchedSpots.Contains(s.Id)));
        if (unsearched is not null) return $"You haven't searched everywhere yet. Go back to this room: {unsearched.Name}.";

        if (held.FirstOrDefault(h => h.Found.Inspected.Count < h.Item.Details.Count) is { Item: { } item }) return $"There is more to notice about one piece of evidence: {item.Name}.";

        if (stories.FirstOrDefault(x => progress.Lies.TryGetValue(x.Lie.Id, out var state) && CanPress(x.Lie, state)) is { Suspect: { } shaken })
            return $"{shaken.Name} is on the back foot. Press them on it before you do anything else.";

        // Which evidence, but not whose story it spoils.
        var useful = held.FirstOrDefault(h => stories.Any(x => x.Lie.ExposedBy.Contains(h.Item.Id) && progress.StageOf(x.Lie.Id) != LieStage.Truth
                                                               && progress.Lies.GetValueOrDefault(x.Lie.Id)?.Presented.Contains(h.Item.Id) != true));
        if (useful.Item is not null) return $"Somebody's story doesn't fit with one piece of evidence: {useful.Item.Name}. Show it to people.";

        return "You have found everything there is to find. Go through the evidence one piece at a time and ask who it rules out. Only one person is left at the end.";
    });

    /// <summary>Records the player's side of an exchange and applies its effect. Repeating a turn ID returns the same turn.</summary>
    public Turn BeginTurn(Progress progress, string suspectId, TurnRequest request)
    {
        var suspect = File.Suspects.FirstOrDefault(s => s.Id == suspectId) ?? throw new RuleException("There is nobody by that name here.");
        var repeated = progress.TurnsWith(suspectId).FirstOrDefault(t => t.Id == request.Id);
        if (repeated is not null) return repeated;

        CheckOpen(progress);
        CheckNewId(progress, request.Id);
        if (progress.TurnsWith(suspectId).Any(t => t.Reply is null))
            throw new RuleException("They are still answering your last question.", conflict: true);

        var text = request.Text?.Trim();
        var beat = request.Kind switch
        {
            TurnKind.Ask => Ask(text),
            TurnKind.Present => Present(progress, suspect, request.EvidenceId),
            TurnKind.Press => Press(progress, suspect, request.ClaimId),
            _ => throw new RuleException("That isn't something you can do."),
        };

        var turn = new Turn
        {
            Id = request.Id,
            Kind = request.Kind,
            Text = request.Kind == TurnKind.Ask ? text : null,
            EvidenceId = request.Kind == TurnKind.Present ? request.EvidenceId : null,
            ClaimId = request.Kind == TurnKind.Press ? request.ClaimId : null,
            Noticed = request.Kind == TurnKind.Present ? [.. progress.Evidence.Single(e => e.Id == request.EvidenceId).Inspected.Order()] : [],
            Beat = beat,
            Found = Collect(progress),
        };
        if (!progress.Turns.TryGetValue(suspectId, out var turns)) progress.Turns[suspectId] = turns = [];
        turns.Add(turn);
        return turn;
    }

    public void FinishTurn(Progress progress, string suspectId, string turnId, string reply)
    {
        var turn = progress.TurnsWith(suspectId).Single(t => t.Id == turnId);
        turn.Reply ??= reply;
    }

    /// <summary>True when pressing would get further: right after a denial, or once enough proof is on the table.</summary>
    public static bool CanPress(Lie lie, LieProgress progress) => progress.Stage switch
    {
        LieStage.Denial => true,
        LieStage.PartialAdmission => progress.Presented.Count >= Validation.Reachability.ItemsNeededToBreak(lie),
        _ => false,
    };

    public void SaveBoard(Progress progress, Board board)
    {
        // Saves can arrive out of order or twice. Only the newest one counts.
        if (board.Revision <= progress.Board.Revision) return;
        CheckOpen(progress);

        var ids = board.Cards.Select(c => c.Id).ToHashSet();
        if (board.Cards.Count > MaxBoardCards || board.Strings.Count > MaxBoardStrings || ids.Count != board.Cards.Count)
            throw new RuleException("The board is too full.");
        foreach (var card in board.Cards)
        {
            var isNote = card.Id.StartsWith("note-", StringComparison.Ordinal) && card.Id.Length <= 60;
            if (!isNote && !progress.Has(card.Id) && File.Suspects.All(s => s.Id != card.Id))
                throw new RuleException("You can only pin people, evidence you hold and notes.");
            if (!double.IsFinite(card.X) || !double.IsFinite(card.Y) || (card.Text?.Length ?? 0) > MaxNoteLength || (!isNote && card.Text is not null))
                throw new RuleException("That note doesn't fit on the board.");
        }
        if (board.Strings.Any(s => s.A == s.B || !ids.Contains(s.A) || !ids.Contains(s.B)))
            throw new RuleException("A string needs a card at each end.");

        progress.Board = board;
    }

    /// <summary>There is one accusation per case. Repeating the same one is harmless.</summary>
    public void Accuse(Progress progress, Accusation accusation)
    {
        if (progress.Accusation is { } made)
        {
            if (made.SuspectId == accusation.SuspectId && made.MotiveId == accusation.MotiveId && made.MethodId == accusation.MethodId
                && made.EvidenceIds.SequenceEqual(accusation.EvidenceIds)) return;
            throw new RuleException("You have already made your accusation.", conflict: true);
        }

        if (File.Suspects.All(s => s.Id != accusation.SuspectId)
            || File.Accusation.Motives.All(o => o.Id != accusation.MotiveId)
            || File.Accusation.Methods.All(o => o.Id != accusation.MethodId))
            throw new RuleException("Name a suspect, a motive and a method.");
        if (accusation.EvidenceIds.Count is < 1 or > MaxSupportingEvidence || accusation.EvidenceIds.Distinct().Count() != accusation.EvidenceIds.Count)
            throw new RuleException($"Choose one to {MaxSupportingEvidence} pieces of evidence.");
        if (!accusation.EvidenceIds.All(progress.Has)) throw NotHeld();

        progress.Accusation = accusation;
    }

    // ---- Lies ----------------------------------------------------------------------------------

    private static LieBeat? Ask(string? text)
    {
        if (string.IsNullOrEmpty(text)) throw new RuleException("Ask them something.");
        if (text.Length > MaxQuestionLength) throw new RuleException($"Keep it under {MaxQuestionLength} characters.");
        return null;
    }

    private static LieBeat? Present(Progress progress, Suspect suspect, string? evidenceId)
    {
        if (evidenceId is null || !progress.Has(evidenceId)) throw NotHeld();

        // One item moves one lie at a time. The most important one that it still affects goes first.
        foreach (var lie in suspect.Lies.OrderByDescending(l => l.Important))
        {
            var state = progress.Lies.GetValueOrDefault(lie.Id);
            if (!lie.ExposedBy.Contains(evidenceId) || state?.Stage == LieStage.Truth || state?.Presented.Contains(evidenceId) == true) continue;

            if (state is null) progress.Lies[lie.Id] = state = new LieProgress();
            state.Presented.Add(evidenceId);
            state.Stage = state.Stage switch
            {
                LieStage.Held => LieStage.Denial,
                LieStage.PartialAdmission => LieStage.Truth,
                var stage => stage,
            };
            return new LieBeat(lie.Id, state.Stage);
        }
        return null;
    }

    private static LieBeat Press(Progress progress, Suspect suspect, string? claimId)
    {
        var lie = suspect.Lies.FirstOrDefault(l => l.ClaimId == claimId);
        if (lie is null || !progress.Lies.TryGetValue(lie.Id, out var state) || !CanPress(lie, state))
            throw new RuleException("You have nothing to press them on there.");
        state.Stage++;
        return new LieBeat(lie.Id, state.Stage);
    }

    // ---- Discovery -----------------------------------------------------------------------------

    private bool Meets(Requirement requirement, Progress progress) =>
        requirement.EvidenceIds.All(progress.Has) && requirement.LieIds.All(id => progress.StageOf(id) == LieStage.Truth);

    /// <summary>Picks up everything the player has now earned and returns what is new.</summary>
    private List<string> Collect(Progress progress)
    {
        var found = new List<string>();
        for (var before = -1; before != found.Count;)
        {
            before = found.Count;
            foreach (var item in File.Evidence.Where(e => !progress.Has(e.Id) && IsEarned(e.Obtain, progress)))
            {
                progress.Evidence.Add(new FoundEvidence(item.Id, WhereFrom(item.Obtain), []));
                found.Add(item.Id);
            }
        }
        return found;
    }

    private bool IsEarned(Obtain obtain, Progress progress) => obtain.By switch
    {
        ObtainBy.OnFile => true,
        ObtainBy.Search => progress.SearchedSpots.Contains(obtain.TargetId!),
        ObtainBy.Inspect => progress.Evidence.FirstOrDefault(e => e.Id == obtain.TargetId) is { } held
                            && held.Inspected.Count == Evidence(held.Id).Details.Count,
        ObtainBy.BrokenLie => progress.StageOf(obtain.TargetId!) == LieStage.Truth,
        _ => false,
    };

    private string WhereFrom(Obtain obtain) => obtain.By switch
    {
        ObtainBy.Search => File.FloorPlan.Rooms.SelectMany(r => r.Spots, (r, s) => (r, s)).Where(x => x.s.Id == obtain.TargetId)
            .Select(x => $"{x.r.Name}, {x.s.Name.ToLowerInvariant()}").Single(),
        ObtainBy.Inspect => $"With the {Evidence(obtain.TargetId!).Name.ToLowerInvariant()}",
        ObtainBy.BrokenLie => $"Given up by {File.Suspects.Single(s => s.Lies.Any(l => l.Id == obtain.TargetId)).Name}",
        _ => "On file from the start",
    };

    private ActionResult Once(Progress progress, string actionId, Func<string?> act)
    {
        if (progress.Handled.TryGetValue(actionId, out var earlier)) return earlier;
        CheckOpen(progress);
        CheckNewId(progress, actionId);

        var closed = File.FloorPlan.Rooms.Where(r => !IsOpen(r, progress)).ToList();
        var text = act();
        var found = Collect(progress);
        return progress.Handled[actionId] = new ActionResult(found, [.. closed.Where(r => IsOpen(r, progress)).Select(r => r.Id)], text);
    }

    private static void CheckOpen(Progress progress)
    {
        if (progress.Accusation is not null) throw new RuleException("This case is closed.", conflict: true);
    }

    private static void CheckNewId(Progress progress, string id)
    {
        if (id.Length is < 8 or > 64) throw new RuleException("That action has no valid ID.");
        if (progress.Handled.ContainsKey(id) || progress.Turns.Values.Any(turns => turns.Any(t => t.Id == id)))
            throw new RuleException("That action has already been used for something else.", conflict: true);
    }

    // Deliberately the same whether the evidence does not exist or has just not been found.
    private static RuleException NotHeld() => new("You don't have that piece of evidence.");

    private Evidence Evidence(string id) => File.Evidence.Single(e => e.Id == id);
}
