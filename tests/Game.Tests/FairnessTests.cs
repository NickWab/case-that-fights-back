using System.Runtime.CompilerServices;
using System.Text.Json;
using Game.AI;
using Game.AI.Writing;
using Game.Api;
using Game.Core;
using Game.Core.Play;

namespace Game.Tests;

public class FairnessTests
{
    private static readonly CaseFile File = Sample.Load();

    /// <summary>A detective that follows a fixed list of rounds, then names whoever it is told to.</summary>
    private sealed class FakeDetective(IReadOnlyList<SleuthMove[]> rounds, SleuthVerdict verdict) : IChatModel
    {
        private int round;
        public Action<ChatRequest>? Reading { get; set; }

        public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancel)
        {
            await Task.Yield();
            if (request.Role != ModelRole.Sleuth) { yield return request.Role == ModelRole.Clerk ? "FINE" : "I couldn't say."; yield break; }
            Reading?.Invoke(request);
            var accusing = request.Messages[^1].Text.Contains("your accusation");
            yield return accusing ? JsonSerializer.Serialize(verdict, Shape.Options)
                : JsonSerializer.Serialize(new SleuthTurn("Hm.", round < rounds.Count ? rounds[round++] : [new(MoveKind.Accuse, "", "", "")]), Shape.Options);
        }
    }

    private static SleuthMove Move(MoveKind kind, string target, string item = "") => new(kind, target, item, kind == MoveKind.Ask ? "Where were you?" : "");

    /// <summary>Everything a player can do, twice over, so that what the first round opens is used in the second.</summary>
    private static List<SleuthMove[]> Thorough()
    {
        List<SleuthMove> all =
        [
            .. File.FloorPlan.Rooms.SelectMany(r => r.Spots).Select(s => Move(MoveKind.Search, s.Id)),
            .. File.Evidence.Select(e => Move(MoveKind.Inspect, e.Id)),
            .. File.Suspects.SelectMany(s => s.Lies.SelectMany(l => l.ExposedBy.SelectMany(e => new[] { Move(MoveKind.Present, s.Id, e), Move(MoveKind.Press, s.Id, l.ClaimId), Move(MoveKind.Press, s.Id, l.ClaimId) }))),
        ];
        return [.. all.Concat(all).Chunk(8)];
    }

    private static SleuthVerdict Right => new("", File.Truth.KillerId, File.Truth.MotiveId, File.Truth.MethodId, [File.Evidence.First(e => e.Obtain.By == ObtainBy.OnFile).Id]);

    [Fact]
    public async Task A_detective_reads_only_what_a_player_has_found()
    {
        var model = new FakeDetective(Thorough(), Right);
        var sleuth = new Sleuth(File, model, 100, () => { });
        var read = 0;
        model.Reading = request =>
        {
            read++;
            var accusing = request.Messages[^1].Text.Contains("your accusation");
            LeakCheck.Search(JsonSerializer.Serialize(new { text = $"{request.Instructions}\n{string.Join('\n', request.Messages.Select(m => m.Text))}" }), File, sleuth.Progress, accusing, $"round {read}");
        };
        var attempt = await sleuth.PlayAsync(CancellationToken.None);
        Assert.True(read > 5);
        Assert.True(attempt is { Verdict.Solved: true, Motive: true, Method: true });
        Assert.Equal((attempt.Clues, attempt.Lies), (attempt.CluesFound, attempt.LiesBroken));
    }

    [Fact]
    public async Task Questions_are_limited_and_impossible_moves_do_no_harm()
    {
        var chatter = Enumerable.Repeat(Enumerable.Repeat(Move(MoveKind.Ask, File.Suspects[0].Id), 8).ToArray(), 10);
        SleuthMove[] nonsense = [Move(MoveKind.Search, "nowhere"), Move(MoveKind.Inspect, "nothing"), Move(MoveKind.Press, File.Suspects[0].Id, "c99"), Move(MoveKind.Ask, "nobody"), Move(MoveKind.Present, File.Suspects[0].Id, "e99")];
        var wrong = Right with { Suspect = File.Innocent().Id };
        var attempt = await new Sleuth(File, new FakeDetective([nonsense, .. chatter], wrong), 12, () => { }).PlayAsync(CancellationToken.None);
        Assert.Equal(12, attempt.Questions);
        Assert.False(attempt.Verdict.Solved);
    }

    [Fact]
    public void The_report_judges_fairness_with_numbers_only()
    {
        Attempt Run(bool solved, int questions) => new(new(solved, solved ? 80 : 20, []), solved, true, questions, 5, 7, 3, 5);
        string Report(int solved, int questions) => FairnessTest.Report([.. Enumerable.Range(0, 5).Select(i => Run(i < solved, questions))], 30);
        Assert.Contains("UNFAIR", Report(0, 30));
        Assert.Contains("TOO EASY", Report(5, 8));
        Assert.Contains("LOOKS FAIR", Report(5, 25));
        Assert.Contains("LOOKS FAIR", Report(3, 8));
        Assert.Contains("Too few", FairnessTest.Report([Run(true, 9)], 30));
        Assert.InRange(FairnessTest.Estimate(new(), 30), 0.5m, 4m);
    }
}
