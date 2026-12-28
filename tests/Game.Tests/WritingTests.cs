using System.Text.Json.Nodes;
using Game.AI;
using Game.AI.Writing;
using Game.Core;
using Game.Core.Play;
using Game.Core.Validation;

namespace Game.Tests;

public class WritingTests
{
    private static readonly ModelSettings Settings = new();
    private readonly List<string> notes = [];
    private readonly List<WritingStep> steps = [];

    private Task<CaseFile> WriteAsync(IChatModel model, int seed = 1, CostMeter? costs = null, Scenery? scenery = null) =>
        new CaseWriter(model, costs ?? new(Settings)).WriteAsync(scenery, ["An Earlier Case"], new Random(seed),
            new(4, steps.Add, notes.Add, TimeSpan.Zero), CancellationToken.None);

    [Fact]
    public async Task A_story_written_on_a_blueprint_is_a_valid_case()
    {
        for (var seed = 0; seed < 25; seed++)
        {
            var model = new StubWriter();
            var file = await WriteAsync(model, seed);
            Assert.Equal("Valid", CaseValidator.Validate(file).SafeSummary());
            // Every text is in place, and it survives a save.
            Assert.DoesNotContain("\"\"", CaseJson.Write(file));
            Assert.Equal(CaseJson.Write(file), CaseJson.Write(CaseJson.Read(CaseJson.Write(file))));
            Assert.Equal(5, model.Requests.Count);
        }
        Assert.Equal([WritingStep.Truth, WritingStep.Knowledge, WritingStep.Lies, WritingStep.Evidence, WritingStep.Review], steps.Take(5));
    }

    [Fact]
    public async Task The_place_can_be_chosen()
    {
        foreach (var place in Premise.Choices) Assert.Equal(place, (await WriteAsync(new StubWriter(), scenery: place)).Setting.Scenery);
        Assert.Equal(Enum.GetValues<Scenery>().Order(), Premise.Choices.Order());
    }

    [Fact]
    public async Task Mistakes_go_back_to_the_step_that_made_them()
    {
        var model = new StubWriter((step, attempt, answer) => (step, attempt, answer) switch
        {
            (WritingStep.Truth, 1, TruthText t) => t with { OpeningFacts = [.. t.OpeningFacts, "It happened at 03:33 near s2."] },
            (WritingStep.Knowledge, 1, KnowledgeText k) => k with { Knowledge = [.. k.Knowledge.Skip(1)] },
            (WritingStep.Lies, 1, LiesText l) => l with { Lies = [.. l.Lies.Select(x => x with { Truth = "\"I killed him.\"" })] },
            (WritingStep.Evidence, 1, EvidenceText e) => e with { Items = [.. e.Items.Select(i => i with { Description = "It proves who the murderer is." })] },
            _ => answer,
        });
        Assert.True(CaseValidator.Validate(await WriteAsync(model)).IsValid);
        Assert.All(Enumerable.Range(0, 4), step => Assert.Equal(2, model.Asked((WritingStep)step)));

        var repairs = model.Requests.Select(r => r.Messages[^1].Text).Where(t => t.StartsWith("That can't be used yet.")).ToList();
        Assert.Equal(4, repairs.Count);
        Assert.Contains("03:33", repairs[0]);
        Assert.Contains("ID s2", repairs[0]);
        Assert.Contains("Missing", repairs[1]);
        Assert.Contains("confesses", repairs[2]);
        Assert.Contains("murderer", repairs[3]);
    }

    [Fact]
    public async Task A_secret_worded_like_the_public_facts_is_reworded_where_it_was_written()
    {
        string[] open = [];
        var model = new StubWriter((step, attempt, answer) =>
        {
            if (answer is TruthText t) open = [.. t.OpeningFacts, .. t.Suspects.Select(p => p.PublicFacts)];
            return answer is KnowledgeText k && attempt == 1 ? k with { Knowledge = [.. k.Knowledge.Select(x => x with { Text = open[0] })] } : answer;
        });
        await WriteAsync(model);
        Assert.Equal((1, 2, 1), (model.Asked(WritingStep.Truth), model.Asked(WritingStep.Knowledge), model.Asked(WritingStep.Lies)));
    }

    [Fact]
    public async Task A_serious_plot_hole_sends_the_story_back_and_a_small_one_does_not()
    {
        var model = new StubWriter(review: round => round == 1
            ? new([new(WritingStep.Lies, true, "The denial gives in.", "Hold on."), new(WritingStep.Evidence, false, "A dull button.", "Polish it.")], 4, 4)
            : new([new(WritingStep.Truth, false, "A long title.", "Shorten it.")], 4, 4));
        await WriteAsync(model);
        Assert.Equal((1, 1, 2, 2, 2), (model.Asked(WritingStep.Truth), model.Asked(WritingStep.Knowledge), model.Asked(WritingStep.Lies), model.Asked(WritingStep.Evidence), model.Asked(WritingStep.Review)));
        Assert.Contains(model.Requests, r => r.Messages[^1].Text.Contains("The denial gives in."));
    }

    [Fact]
    public async Task A_case_that_stays_broken_is_thrown_away_with_a_plain_message()
    {
        var model = new StubWriter((step, _, answer) => answer is TruthText t ? t with { OtherMotives = [] } : answer);
        var error = await Assert.ThrowsAsync<CaseNotWrittenException>(() => WriteAsync(model));
        Assert.Contains("thrown away", error.Message);
        // Two stories, with one attempt and three repairs each.
        Assert.Equal(8, model.Requests.Count);

        var weak = new StubWriter(review: _ => new([], 1, 4));
        await Assert.ThrowsAsync<CaseNotWrittenException>(() => WriteAsync(weak));
        Assert.Equal(6, weak.Asked(WritingStep.Review));
    }

    private sealed class Unreliable(IChatModel inner, int failures, CostMeter? costs = null) : IChatModel
    {
        private int left = failures;
        public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancel)
        {
            costs?.Add(ModelRole.Writer, new(0, 0, 0, 90_000));
            if (left-- > 0) throw new SuspectUnavailableException("Out of reach.");
            await foreach (var piece in inner.StreamAsync(request, cancel)) yield return piece;
        }
    }

    [Fact]
    public async Task A_dropped_connection_is_tried_again_but_not_for_ever()
    {
        await WriteAsync(new Unreliable(new StubWriter(), 2));
        Assert.Equal("Out of reach.", (await Assert.ThrowsAsync<CaseNotWrittenException>(() => WriteAsync(new Unreliable(new StubWriter(), 99)))).Message);
    }

    [Fact]
    public async Task Writing_stops_at_the_spending_limit()
    {
        var costs = new CostMeter(Settings);
        var model = new StubWriter();
        var error = await Assert.ThrowsAsync<CaseNotWrittenException>(() => WriteAsync(new Unreliable(model, 0, costs), costs: costs));
        Assert.Contains("limit", error.Message);
        Assert.Equal(3, model.Requests.Count);
    }

    [Fact]
    public void Answers_are_held_to_the_plain_subset_of_schemas()
    {
        foreach (var schema in new[] { Shape.Of<TruthText>(), Shape.Of<KnowledgeText>(), Shape.Of<LiesText>(), Shape.Of<EvidenceText>(), Shape.Of<ReviewText>() })
            Check(schema);

        static void Check(JsonNode node)
        {
            var schema = node.AsObject();
            Assert.All(schema, p => Assert.Contains(p.Key, new[] { "type", "properties", "required", "additionalProperties", "items", "enum" }));
            Assert.Equal(System.Text.Json.JsonValueKind.String, schema["type"]!.GetValueKind());
            if (schema["properties"] is JsonObject fields)
            {
                Assert.False(schema["additionalProperties"]!.GetValue<bool>());
                Assert.Equal(fields.Select(f => f.Key).Order(), schema["required"]!.AsArray().Select(r => r!.GetValue<string>()).Order());
                foreach (var (_, field) in fields) Check(field!);
            }
            if (schema["items"] is { } items) Check(items);
        }
    }

    [Fact]
    public void The_estimate_is_sensible()
    {
        var (low, high) = CaseWriter.Estimate(Settings);
        Assert.InRange(low, 0.3m, 1.5m);
        Assert.InRange(high, low, 4m);
    }
}
