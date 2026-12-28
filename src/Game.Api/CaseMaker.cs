using System.Text.Json;
using Game.AI;
using Game.AI.Writing;
using Game.Core;
using Game.Core.Play;

namespace Game.Api;

public enum MakingState { Idle, Working, Ready, Failed }

/// <summary>How far a new case has come. Says which kind of work is going on, and nothing about the story.</summary>
/// <param name="Available">Whether new cases can be written at all. That takes an API key.</param>
/// <param name="Low">What a case is likely to cost, in dollars.</param>
/// <param name="Limit">Writing stops here.</param>
public sealed record MakingView(
    bool Available, decimal Low, decimal High, decimal Limit, MakingState State,
    WritingStep? Step = null, DateTimeOffset? StartedAt = null, decimal Spent = 0, string? CaseId = null, string? Problem = null);

/// <summary>Connects the writer to a model. Only there when there is an API key.</summary>
public sealed record WritingModel(ModelSettings Settings, decimal MaxDollars, Func<CostMeter, IChatModel> Connect, TimeSpan? RetryAfter = null);

/// <summary>
/// Writes one new case at a time, whether or not the phone that asked for it is still there. The last outcome is
/// kept on disk, so it is still on the screen after a restart.
/// </summary>
public sealed class CaseMaker
{
    private const string FileName = "making.json";
    private const string NotesName = "new-case.SPOILER.log";

    private sealed record Saved(string ActionId, MakingState State, DateTimeOffset StartedAt, WritingStep? Step = null, decimal Spent = 0, string? CaseId = null, string? Problem = null);

    private readonly Lock gate = new();
    private readonly string folder;
    private readonly GameStore store;
    private readonly WritingModel? model;
    private readonly CancellationToken stopping;
    private readonly ILogger<CaseMaker> log;
    private Saved? current;
    private CostMeter? meter;
    private CancellationTokenSource? cancel;

    public CaseMaker(string folder, GameStore store, WritingModel? model, CancellationToken stopping, ILogger<CaseMaker> log)
    {
        (this.folder, this.store, this.model, this.stopping, this.log) = (folder, store, model, stopping, log);
        try
        {
            if (File.Exists(Path.Combine(folder, FileName)))
                current = JsonSerializer.Deserialize<Saved>(File.ReadAllText(Path.Combine(folder, FileName)), CaseJson.Options);
        }
        catch (Exception error) when (error is IOException or JsonException) { log.LogWarning("The state of the last new case could not be read."); }
        if (current?.State == MakingState.Working) Save(current with { State = MakingState.Failed, Problem = "The game was closed while the case was being written. Start again when you like." });
    }

    public MakingView View
    {
        get
        {
            lock (gate)
            {
                var (low, high) = model is null ? (0, 0) : CaseWriter.Estimate(model.Settings);
                var start = new MakingView(model is not null, low, high, model?.MaxDollars ?? 0, MakingState.Idle);
                return current is null ? start : start with
                {
                    State = current.State, Step = current.Step, StartedAt = current.StartedAt, CaseId = current.CaseId, Problem = current.Problem,
                    Spent = decimal.Round(current.State == MakingState.Working ? meter?.Dollars ?? 0 : current.Spent, 2),
                };
            }
        }
    }

    /// <summary>Begins a new case. Repeating the action, or asking while one is being written, changes nothing.</summary>
    public MakingView Start(string actionId, Scenery? scenery)
    {
        if (model is null) throw new RuleException("New cases are written by AI, and that needs an API key. The README shows how to set one.");
        lock (gate)
        {
            if (current?.State == MakingState.Working || current?.ActionId == actionId) return View;
            (meter, cancel) = (new CostMeter(model.Settings), CancellationTokenSource.CreateLinkedTokenSource(stopping));
            Save(new(actionId, MakingState.Working, DateTimeOffset.UtcNow, WritingStep.Truth));
            _ = Task.Run(() => WriteAsync(model, actionId, scenery, meter, cancel.Token), CancellationToken.None);
            return View;
        }
    }

    /// <summary>Stops the work, or clears away the last outcome.</summary>
    public MakingView Dismiss()
    {
        lock (gate)
        {
            cancel?.Cancel();
            if (current is not null) Save(null);
            return View;
        }
    }

    private async Task WriteAsync(WritingModel with, string actionId, Scenery? scenery, CostMeter costs, CancellationToken token)
    {
        var notesPath = Path.Combine(folder, NotesName);
        try
        {
            await File.WriteAllTextAsync(notesPath, $"Notes from writing a case. They give the solution away.\n", token);
            var used = store.All.Select(g => $"{g.File.Title}").Distinct().Take(20).ToList();
            var file = await new CaseWriter(with.Connect(costs), costs).WriteAsync(scenery, used, Random.Shared,
                new(with.MaxDollars, step => Change(actionId, s => s with { Step = step }), Note, with.RetryAfter), token);
            var game = await store.StartAsync(actionId, file);
            Change(actionId, s => s with { State = MakingState.Ready, CaseId = game.Progress.GameId, Spent = costs.Dollars });
            log.LogInformation("A new case is ready. Writing it cost ${Dollars:0.00}.", costs.Dollars);
        }
        catch (OperationCanceledException)
        {
            log.LogInformation("Writing a new case was stopped after ${Dollars:0.00}.", costs.Dollars);
        }
        catch (Exception error)
        {
            // Only messages meant for the player get out. Others could quote the story.
            Change(actionId, s => s with
            {
                State = MakingState.Failed, Spent = costs.Dollars,
                Problem = error is CaseNotWrittenException ? error.Message : "Something went wrong while the case was being written. Try again.",
            });
            log.LogWarning("A new case could not be written ({Problem}). It cost ${Dollars:0.00}.", error.GetType().Name, costs.Dollars);
        }

        void Note(string text)
        {
            try { File.AppendAllText(notesPath, text + "\n"); }
            catch (IOException) { /* The notes are only a help. */ }
        }
    }

    /// <summary>Only the case being written now may change what is on show, not one that was dismissed.</summary>
    private void Change(string actionId, Func<Saved, Saved> change)
    {
        lock (gate)
            if (current is { State: MakingState.Working } now && now.ActionId == actionId) Save(change(now));
    }

    private void Save(Saved? next)
    {
        current = next;
        var path = Path.Combine(folder, FileName);
        try
        {
            if (next is null) File.Delete(path);
            else
            {
                File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(next, CaseJson.Options));
                File.Move(path + ".tmp", path, overwrite: true);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { log.LogWarning("The state of the new case could not be saved."); }
    }
}
