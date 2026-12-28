using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Game.AI;
using Game.AI.Writing;
using Game.Core;

namespace Game.Tests;

/// <summary>
/// Writes cases without a model: dull ones, made of nonsense words, but complete. It sees only what the real writer
/// sees, so it also shows that the instructions contain everything that is needed.
/// </summary>
internal sealed partial class StubWriter(Func<WritingStep, int, object, object>? spoil = null, Func<int, ReviewText>? review = null) : IChatModel
{
    private static readonly string[] Names = ["Ada Birch", "Cyril Dunmore", "Edith Farrow", "Gideon Hale", "Iris Joss", "Kit Lomax"];
    private readonly Dictionary<WritingStep, int> asked = [];

    public List<ChatRequest> Requests { get; } = [];
    public int Asked(WritingStep step) => asked.GetValueOrDefault(step);

    public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancel)
    {
        await Task.Yield();
        Requests.Add(request);
        if (request.Schema is null) { yield return request.Role == ModelRole.Clerk ? "FINE" : "I couldn't say, Inspector."; yield break; }
        var step = request.Role == ModelRole.Reviewer ? WritingStep.Review : Latest(request);
        var times = asked[step] = Asked(step) + 1;
        object answer = step switch
        {
            WritingStep.Review => review?.Invoke(times) ?? new([], 4, 4),
            // The rooms are only listed once, at the very start.
            WritingStep.Truth => Truth(request.Messages[0].Text),
            WritingStep.Knowledge => new KnowledgeText([.. Listed(Prompt(request, step), "k").Select(id => new PartText(id, Words(id)))]),
            WritingStep.Lies => Lies(Prompt(request, step)),
            _ => Evidence(Prompt(request, step)),
        };
        answer = spoil?.Invoke(step, times, answer) ?? answer;
        yield return JsonSerializer.Serialize(answer, answer.GetType(), Shape.Options);
    }

    private static WritingStep Latest(ChatRequest request) =>
        (WritingStep)(int.Parse(StepNumber().Match(request.Messages.Last(m => m.From == Speaker.Detective && StepNumber().IsMatch(m.Text)).Text).Groups[1].Value) - 1);

    private static string Prompt(ChatRequest request, WritingStep step) =>
        request.Messages.Last(m => m.From == Speaker.Detective && m.Text.Contains($"STEP {(int)step + 1} OF 4")).Text;

    /// <summary>Text that is different for every ID and shares no words with any other.</summary>
    private static string Words(string id)
    {
        var random = new Random(id.Aggregate(17, (hash, letter) => hash * 31 + letter));
        return string.Join(' ', Enumerable.Range(0, 7).Select(_ => string.Concat(Enumerable.Range(0, 8).Select(_ => (char)('a' + random.Next(26)))))) + ".";
    }

    private static IEnumerable<string> Listed(string prompt, string letter) =>
        Regex.Matches(prompt, $@"\b{letter}\d+\b").Select(m => m.Value).Distinct();

    private static TruthText Truth(string prompt) => new(
        "A Stub of a Case", "Stub House", Words("place"),
        [.. Listed(prompt, "r").Order().Select((r, i) => new RoomText(r, $"Room {(char)('A' + i)}", Words(r)))],
        new("Lionel Marsh", 60, "Collector", Words("victim")),
        [.. new[] { "s1", "s2", "s3", "s4" }.Select((s, i) => new PersonText(s, Names[i], 30 + i * 9, $"Trade {s[1..]}a", Words($"facts-{s}"), Words($"manner-{s}"),
            FaceShape.Oval, i, HairStyle.Bob, HairColour.Brown, Outfit.Shawl, false, FacialHair.None, false, i % 2 == 0 ? VoiceKind.Light : VoiceKind.Deep, Pitch.Middle, Pace.Even))],
        "To keep a secret", ["To get even", "To get rich", "To get away"], "A stub of iron", ["A stub of wood", "A stub of brass", "A stub of glass"],
        [.. Listed(prompt, "t").Select(t => new PartText(t, Words(t)))], Words("summary"), [Words("fact1"), Words("fact2"), Words("fact3")], Words("last seen"), Words("found"));

    private static LiesText Lies(string prompt) => new(
        [.. new[] { "s1", "s2", "s3", "s4" }.Select(s => new PartText(s, Words($"statement-{s}")))],
        [.. Regex.Matches(prompt, @"claim (c\d+)").Select(m => new PartText(m.Groups[1].Value, Words(m.Groups[1].Value)))],
        [.. Regex.Matches(prompt, @"lie (l\d+), exposed.*").Select(m => (Id: m.Groups[1].Value, None: m.Value.Contains("leave proves empty")))
            .Select(l => new LieText(l.Id, Words($"reason-{l.Id}"), Words($"denial-{l.Id}"), Words($"partial-{l.Id}"), Words($"truth-{l.Id}"), l.None ? "" : Words($"proves-{l.Id}")))]);

    private static EvidenceText Evidence(string prompt) => new(
        [.. Listed(prompt, "p").Select(p => new SpotText(p, $"Corner {p[1..]}a", Words(p)))],
        [.. Regex.Matches(prompt, @"^- (e\d+): (.*)$", RegexOptions.Multiline).Select((m, i) => (Id: m.Groups[1].Value, Brief: m.Groups[2].Value, i))
            .Select(e => new ItemText(e.Id, $"Object {e.Id[1..]}a", (EvidenceKind)e.i, Words(e.Id),
                [new("First", $"{Words($"{e.Id}-1")} {Regex.Match(e.Brief, @"proves (?:a time|times): (\d\d:\d\d)").Groups[1].Value}"), new("Second", Words($"{e.Id}-2"))],
                Words($"{e.Id}-proves"), Words($"{e.Id}-reasoning"), Words($"{e.Id}-suspicion"), Words($"{e.Id}-innocent")))],
        Words("lock"));

    [GeneratedRegex(@"STEP (\d) OF 4")] private static partial Regex StepNumber();
}
