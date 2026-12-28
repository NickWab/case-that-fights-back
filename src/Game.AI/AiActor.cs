using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Game.Core.Play;

namespace Game.AI;

/// <summary>Plays the suspects with a language model, and reads every sentence before the player can.</summary>
public sealed class AiActor(IChatModel model, TimeSpan wordDelay, Action<Finding>? noticed = null) : ISuspectActor
{
    // Said in place of a sentence that was held back. Bland on purpose: they must not sound like a clue.
    private static readonly string[] Deflections =
        ["I've nothing to add to that.", "I'd sooner talk about something else.", "I've told you what I can.", "That's all I have to say on it."];
    private static readonly string[] Puzzled =
        ["I don't follow you, I'm afraid.", "I haven't the faintest idea what you mean.", "You've lost me there."];
    private static readonly string[] Blank = ["I couldn't tell you.", "I really don't know."];

    private readonly Clerk clerk = new(model);

    public async IAsyncEnumerable<string> ReplyAsync(SuspectScene scene, [EnumeratorCancellation] CancellationToken cancel)
    {
        var said = "";
        await foreach (var sentence in CheckedAsync(scene, cancel))
        {
            var line = said.Length == 0 ? sentence : $" {sentence}";
            said += line;
            await foreach (var word in Speech.WordsAsync(line, wordDelay, cancel)) yield return word;
        }
    }

    private async IAsyncEnumerable<string> CheckedAsync(SuspectScene scene, [EnumeratorCancellation] CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        // Sentences are checked while the next ones are still being written, so checking costs little waiting.
        var queue = Channel.CreateUnbounded<(string Sentence, Task<Finding> Finding)>();
        var writing = WriteAsync(scene, queue.Writer, stop.Token);
        var turn = scene.Earlier.Count;
        var spoken = false;
        try
        {
            await foreach (var (sentence, checking) in queue.Reader.ReadAllAsync(cancel))
            {
                var finding = await checking;
                if (finding != Finding.Fine) noticed?.Invoke(finding);
                if (finding is Finding.Fine or Finding.Unchecked)
                {
                    spoken = true;
                    yield return sentence;
                    continue;
                }
                // An invented detail is left out. Anything worse ends the reply, because the rest would build on it.
                if (finding == Finding.Invented) continue;
                yield return Pick(finding == Finding.Secret ? Deflections : Puzzled, turn);
                yield break;
            }
            if (!spoken) yield return Pick(Blank, turn);
        }
        finally
        {
            await stop.CancelAsync();
            await writing.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
    }

    private async Task WriteAsync(SuspectScene scene, ChannelWriter<(string, Task<Finding>)> queue, CancellationToken cancel)
    {
        var rules = new ReplyCheck(scene);
        var said = "";
        try
        {
            await foreach (var sentence in Sentences.From(model.StreamAsync(SuspectPrompt.For(scene), cancel), cancel))
            {
                var finding = rules.Read(sentence);
                queue.TryWrite((sentence, finding == Finding.Fine ? clerk.ReadAsync(scene, said, sentence, cancel) : Task.FromResult(finding)));
                said = $"{said} {sentence}".Trim();
            }
            queue.Complete();
        }
        catch (ModelRefusedException)
        {
            // Asking again would be declined again, so the suspect simply won't answer.
            queue.TryWrite((said, Task.FromResult(Finding.Secret)));
            queue.Complete();
        }
        catch (Exception error)
        {
            queue.Complete(error);
        }
    }

    private static string Pick(string[] lines, int turn) => lines[turn % lines.Length];
}
