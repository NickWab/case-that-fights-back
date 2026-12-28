using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Game.Core.Play;

public sealed record Script(IReadOnlyList<SuspectScript> Suspects)
{
    public const string FileName = "script.SPOILER.json";
    public static Script Read(string json) =>
        JsonSerializer.Deserialize<Script>(json, CaseJson.Options) ?? throw new JsonException("The script is empty.");
}

public sealed record SuspectScript(
    string Id,
    IReadOnlyList<ScriptTopic> Topics,
    IReadOnlyList<ScriptBeat> Beats,
    IReadOnlyList<ScriptReaction> Reactions,
    IReadOnlyList<string> Shrugs,
    IReadOnlyList<string> Fallbacks);

/// <summary>An answer chosen by keywords. With <paramref name="AfterLie"/> it is only used once that lie is broken.</summary>
public sealed record ScriptTopic(IReadOnlyList<string> Keywords, string Text, string? AfterLie = null);
public sealed record ScriptBeat(string LieId, LieStage Stage, string Text);
public sealed record ScriptReaction(string EvidenceId, string Text);

/// <summary>Hand-written suspects for the hand-written cases. No AI.</summary>
/// <param name="scripts">By case ID.</param>
public sealed partial class ScriptedActor(IReadOnlyDictionary<string, Script> scripts, TimeSpan wordDelay) : ISuspectActor
{
    public bool CanPlay(string caseId) => scripts.ContainsKey(caseId);

    public async IAsyncEnumerable<string> ReplyAsync(SuspectScene scene, [EnumeratorCancellation] CancellationToken cancel)
    {
        var line = Choose(scene);
        if (wordDelay > TimeSpan.Zero) await Task.Delay(wordDelay * 12, cancel);
        await foreach (var word in Speech.WordsAsync(line, wordDelay, cancel)) yield return word;
    }

    public string Choose(SuspectScene scene)
    {
        var lines = scripts[scene.CaseId].Suspects.Single(s => s.Id == scene.Suspect.Id);

        if (scene.Current.Beat is { } beat)
            return lines.Beats.Single(b => b.LieId == beat.LieId && b.Stage == beat.Stage).Text;

        if (scene.Current.Kind == TurnKind.Present)
            return lines.Reactions.FirstOrDefault(r => r.EvidenceId == scene.Current.EvidenceId)?.Text
                   ?? Next(lines.Shrugs, scene.Earlier.Count(t => t.Kind == TurnKind.Present));

        var question = $" {string.Join(' ', Letters().Matches((scene.Current.Text ?? "").ToLowerInvariant()).Select(m => m.Value))} ";
        var best = lines.Topics
            .Where(t => t.AfterLie is null || scene.LieStages[t.AfterLie] == LieStage.Truth)
            .Select(t => (topic: t, score: t.Keywords.Where(k => question.Contains($" {k}")).Sum(k => k.Length)))
            .Where(x => x.score > 0)
            .OrderByDescending(x => x.score).ThenByDescending(x => x.topic.AfterLie is not null)
            .Select(x => x.topic).FirstOrDefault();
        return best?.Text ?? Next(lines.Fallbacks, scene.Earlier.Count(t => t.Kind == TurnKind.Ask));
    }

    private static string Next(IReadOnlyList<string> lines, int turn) => lines[turn % lines.Count];

    [GeneratedRegex(@"[a-z0-9]+")] private static partial Regex Letters();
}
