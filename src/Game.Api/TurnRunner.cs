using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;
using Game.AI;
using Game.Core.Play;

namespace Game.Api;

/// <summary>
/// Runs suspects' replies independently of the phone that asked. If the phone drops off, the reply
/// still finishes and is saved, and asking again with the same turn ID listens to the same reply.
/// </summary>
public sealed class TurnRunner(ISuspectActor actor, CostMeter costs, IHostApplicationLifetime app, ILogger<TurnRunner> log)
{
    private readonly ConcurrentDictionary<(string Game, string Turn), Reply> running = [];

    public IAsyncEnumerable<string> ListenAsync(GameSession game, string suspectId, string turnId, CancellationToken cancel)
    {
        var key = (game.Progress.GameId, turnId);
        lock (running)
        {
            if (!running.TryGetValue(key, out var reply))
            {
                // Finished replies come from the save. The check is inside the lock, because a reply
                // is saved before it is taken off the running list.
                if (game.Progress.TurnsWith(suspectId).Single(t => t.Id == turnId).Reply is { } saved) return Saved(saved);
                running[key] = reply = new Reply();
                _ = RunAsync(game, suspectId, turnId, key, reply);
            }
            return reply.ReadAsync(cancel);
        }
    }

    private async Task RunAsync(GameSession game, string suspectId, string turnId, (string, string) key, Reply reply)
    {
        await Task.Yield();
        try
        {
            var scene = SuspectScene.For(game.File, game.Progress, suspectId, turnId);
            await foreach (var piece in actor.ReplyAsync(scene, app.ApplicationStopping)) reply.Add(piece);
            await game.UpdateAsync(progress =>
            {
                game.Engine.FinishTurn(progress, suspectId, turnId, reply.Text.Trim());
                return true;
            });
            running.TryRemove(key, out _);
            reply.Finish(null);
            if (costs.Dollars > 0) log.LogInformation("AI cost since the game was started: ${Dollars:0.0000}", costs.Dollars);
        }
        catch (Exception error)
        {
            // Never the message: it could contain what a suspect was about to say.
            log.LogWarning("A reply failed ({Problem}). It can be retried.", error.GetType().Name);
            running.TryRemove(key, out _);
            reply.Finish(error is SuspectUnavailableException ? new ReplyFailedException(error.Message) : new ReplyFailedException());
        }
    }

    private static async IAsyncEnumerable<string> Saved(string text)
    {
        await Task.CompletedTask;
        yield return text;
    }

    private sealed class Reply
    {
        private readonly Lock gate = new();
        private readonly StringBuilder text = new();
        private TaskCompletionSource changed = New();
        private bool finished;
        private Exception? failure;

        public string Text { get { lock (gate) return text.ToString(); } }

        public void Add(string piece) => Change(() => text.Append(piece));
        public void Finish(Exception? error) => Change(() => { finished = true; failure = error; });

        private void Change(Action change)
        {
            TaskCompletionSource signal;
            lock (gate)
            {
                change();
                signal = changed;
                changed = New();
            }
            signal.SetResult();
        }

        public async IAsyncEnumerable<string> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
        {
            for (var position = 0; ;)
            {
                string piece;
                bool done;
                Task next;
                lock (gate)
                {
                    piece = text.ToString(position, text.Length - position);
                    (done, next) = (finished, changed.Task);
                    if (done && failure is not null) throw failure;
                }
                position += piece.Length;
                if (piece.Length > 0) yield return piece;
                if (done) yield break;
                await next.WaitAsync(cancel);
            }
        }

        private static TaskCompletionSource New() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}

/// <summary>The message is shown to the player.</summary>
public sealed class ReplyFailedException(string message = "They fell silent. Try that again.") : Exception(message);
