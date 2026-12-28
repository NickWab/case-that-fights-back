using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Game.Core;
using Game.Core.Generation;
using Game.Core.Play;
using Game.Core.Validation;

namespace Game.AI.Writing;

/// <summary>No case came out of it. The message is for the player and says nothing about the story.</summary>
public sealed class CaseNotWrittenException(string message) : Exception(message);

/// <param name="Notes">Receives details that give the story away. They may only go to a .SPOILER file.</param>
public sealed record WritingOptions(decimal MaxDollars, Action<WritingStep>? Started = null, Action<string>? Notes = null, TimeSpan? RetryAfter = null);

/// <summary>
/// Turns a blueprint into a playable case: truth, then knowledge, then lies, then evidence, each checked by code before
/// the next begins, and the whole read by a second model. A case that can't be put right is thrown away.
/// </summary>
public sealed class CaseWriter(IChatModel model, CostMeter costs)
{
    private const int MaxRepairs = 3;
    private const int MaxRevisions = 2;
    private const int MaxStories = 2;
    private const int MaxLostConnections = 2;

    private static readonly WritingStep[] Steps = [WritingStep.Truth, WritingStep.Knowledge, WritingStep.Lies, WritingStep.Evidence];

    /// <summary>This story is beyond repair. A new one may do better.</summary>
    private sealed class StoryFailedException : Exception;

    public async Task<CaseFile> WriteAsync(Scenery? scenery, IReadOnlyList<string> used, Random random, WritingOptions options, CancellationToken cancel)
    {
        var budget = costs.Dollars + options.MaxDollars;
        for (var story = 1; story <= MaxStories; story++)
        {
            options.Notes?.Invoke($"\n######## Story {story} ########");
            try
            {
                return await WriteStoryAsync(Blueprint.Create(random), Premise.Draw(random, scenery, used), options, budget, cancel);
            }
            catch (StoryFailedException) { }
            catch (ModelRefusedException) { options.Notes?.Invoke("The model declined."); }
        }
        throw new CaseNotWrittenException("The new case didn't pass its checks, so it was thrown away. Try again for a different one.");
    }

    private async Task<CaseFile> WriteStoryAsync(Blueprint blueprint, Premise premise, WritingOptions options, decimal budget, CancellationToken cancel)
    {
        var drafting = new Drafting(blueprint, premise);
        // One conversation that only grows, so each step reads the earlier ones from the cache.
        var talk = new List<ChatMessage>();
        var file = blueprint.File;
        var from = 0;
        string? opening = null;

        for (var revision = 0; ; revision++)
        {
            for (var i = from; i < Steps.Length; i++)
            {
                var ask = i == 0 && revision == 0 ? $"{WriterPrompt.Brief(blueprint, premise)}\n\n{WriterPrompt.Ask(Steps[i], blueprint)}" : WriterPrompt.Ask(Steps[i], blueprint);
                if (opening is not null) (ask, opening) = (opening, null);
                file = await WriteStepAsync(Steps[i], ask, file);
            }

            var check = CaseValidator.Validate(file);
            if (!check.IsValid)
            {
                // The blueprint was valid, so this would be a fault in the game and not in the story.
                options.Notes?.Invoke(string.Join("\n", check.Issues.Select(x => $"{x.Code}: {x.Detail}")));
                throw new StoryFailedException();
            }

            options.Started?.Invoke(WritingStep.Review);
            var review = await AskAsync<ReviewText>(ModelRole.Reviewer, WriterPrompt.Reviewer, [new(Speaker.Detective, WriterPrompt.Review(file))]);
            options.Notes?.Invoke($"Review: motive {review.Motive}, surprise {review.Surprise}\n{string.Join("\n", review.Problems.Select(p => $"[{(p.Serious ? "serious" : "minor")}, {p.Step}] {p.What} -> {p.Fix}"))}");
            var serious = review.Problems.Where(p => p.Serious).ToList();
            if (serious.Count == 0 && review is { Motive: >= 2, Surprise: >= 2 }) return file;
            if (revision == MaxRevisions) throw new StoryFailedException();

            if (serious.Count == 0)
                serious.Add(new(WritingStep.Truth, true, review.Motive < 2 ? "The motive is too weak for anyone to kill over." : "The solution is obvious from the start.", "Deepen the people and what was at stake."));
            from = Math.Clamp(serious.Min(p => (int)p.Step), 0, Steps.Length - 1);
            opening = $"{WriterPrompt.Revise(Steps[from], serious)}\n\n{WriterPrompt.Ask(Steps[from], blueprint)}";
        }

        async Task<CaseFile> WriteStepAsync(WritingStep step, string ask, CaseFile soFar)
        {
            options.Started?.Invoke(step);
            talk.Add(new(Speaker.Detective, ask));
            for (var repair = 0; ; repair++)
            {
                object text = step switch
                {
                    WritingStep.Truth => await AskAsync<TruthText>(ModelRole.Writer, WriterPrompt.Writer, talk),
                    WritingStep.Knowledge => await AskAsync<KnowledgeText>(ModelRole.Writer, WriterPrompt.Writer, talk),
                    WritingStep.Lies => await AskAsync<LiesText>(ModelRole.Writer, WriterPrompt.Writer, talk),
                    _ => await AskAsync<EvidenceText>(ModelRole.Writer, WriterPrompt.Writer, talk),
                };
                talk.Add(new(Speaker.Suspect, JsonSerializer.Serialize(text, text.GetType(), Shape.Options)));
                var (next, problems) = drafting.Apply(soFar, text);
                if (problems.Count == 0) return next;

                options.Notes?.Invoke($"{step}, attempt {repair + 1}:\n{string.Join("\n", problems)}");
                if (repair == MaxRepairs) throw new StoryFailedException();
                talk.Add(new(Speaker.Detective, WriterPrompt.Repair(step, problems.Take(25))));
            }
        }

        async Task<T> AskAsync<T>(ModelRole role, string instructions, IReadOnlyList<ChatMessage> messages)
        {
            var schema = Shape.Of<T>();
            for (int lost = 0, spoiled = 0; ;)
            {
                if (costs.Dollars >= budget) throw new CaseNotWrittenException("Writing this case was costing more than the limit in appsettings.json, so it was stopped.");
                try
                {
                    var answer = new StringBuilder();
                    await foreach (var piece in model.StreamAsync(new(role, instructions, [.. messages], schema), cancel)) answer.Append(piece);
                    return JsonSerializer.Deserialize<T>(answer.ToString(), Shape.Options) ?? throw new JsonException();
                }
                catch (Exception error) when (error is ModelOutputException or JsonException)
                {
                    options.Notes?.Invoke($"{typeof(T).Name}: unusable answer.");
                    if (++spoiled > MaxRepairs) throw new StoryFailedException();
                }
                catch (SuspectUnavailableException) when (lost < MaxLostConnections)
                {
                    lost++;
                    await Task.Delay((options.RetryAfter ?? TimeSpan.FromSeconds(15)) * lost, cancel);
                }
                catch (SuspectUnavailableException error)
                {
                    throw new CaseNotWrittenException(error.Message);
                }
            }
        }
    }

    /// <summary>What a case is likely to cost, from about 45,000 tokens written, a little of it more than once.</summary>
    public static (decimal Low, decimal High) Estimate(ModelSettings models)
    {
        var (writer, reviewer) = (models.Writer, models.Reviewer);
        var once = (22_000 * writer.OutputPrice + 30_000 * writer.CacheWritePrice + 60_000 * writer.CacheReadPrice
                    + 5_000 * reviewer.OutputPrice + 14_000 * reviewer.CacheWritePrice) / 1_000_000m;
        return (Math.Round(once, 1), Math.Round(once * 2.5m, 1));
    }
}
