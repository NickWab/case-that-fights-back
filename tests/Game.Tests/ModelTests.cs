using System.Text.Json;
using System.Text.Json.Nodes;
using Game.Core;
using Game.Core.Validation;

namespace Game.Tests;

public class ModelTests
{
    [Theory]
    [InlineData("00:00", 0)]
    [InlineData("21:05", 1265)]
    [InlineData("24:15", 1455)]
    public void Reads_and_writes_times(string text, int minutes)
    {
        Assert.Equal(minutes, ClockTime.Parse(text).Minutes);
        Assert.Equal(text, new ClockTime(minutes).ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("9:05")]
    [InlineData("21:60")]
    [InlineData("36:00")]
    [InlineData("-1:00")]
    [InlineData("21:05:00")]
    public void Refuses_malformed_times(string text) => Assert.False(ClockTime.TryParse(text, out _));

    [Fact]
    public void A_case_survives_saving_and_loading()
    {
        var saved = CaseJson.Write(Sample.Load());
        Assert.True(saved == CaseJson.Write(CaseJson.Read(saved)), "The case changed after a round trip.");
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("null")]
    [InlineData("unknown")]
    public void Refuses_a_case_with_a_bad_field(string problem)
    {
        var json = JsonNode.Parse(Sample.Json)!.AsObject();
        switch (problem)
        {
            case "missing": json.Remove("title"); break;
            case "null": json["title"] = null; break;
            case "unknown": json["surprise"] = 1; break;
        }
        Assert.Throws<JsonException>(() => CaseJson.Read(json.ToJsonString()));
    }

    [Fact]
    public void Finds_the_shortest_walk()
    {
        static Room Room(string id) => new(id, id, "", new(0, 0, 1, 1), []);
        var plan = new FloorPlan([Room("a"), Room("b"), Room("c"), Room("cellar")],
            [new("a", "b", 1), new("b", "c", 1), new("a", "c", 5)]);

        Assert.Equal(0, plan.TravelMinutes("a", "a"));
        Assert.Equal(2, plan.TravelMinutes("c", "a"));
        Assert.Null(plan.TravelMinutes("a", "cellar"));
    }

    [Fact]
    public void A_player_can_reach_everything_in_the_sample()
    {
        var file = Sample.Load();
        var reached = Reachability.Explore(file);
        Assert.Equal(file.Evidence.Count, reached.EvidenceIds.Count);
        Assert.Equal(file.FloorPlan.Rooms.Count, reached.OpenRoomIds.Count);
        Assert.Equal(file.Suspects.Sum(s => s.Lies.Count), reached.BrokenLieIds.Count);
    }

    [Fact]
    public void Evidence_can_wait_behind_an_inspection_and_a_broken_lie()
    {
        // Chain two finds: one item inside another, and one given up when a lie breaks.
        var file = Sample.Load();
        var lie = file.Suspects.SelectMany(s => s.Lies).First();
        var open = file.Evidence.Where(e => !lie.ExposedBy.Contains(e.Id) && e.Obtain.By == ObtainBy.Search).Take(2).ToList();
        file = file.WithEvidence(e => e == open[0], e => e with { Obtain = new(ObtainBy.BrokenLie, lie.Id) });
        file = file.WithEvidence(e => e == open[1], e => e with { Obtain = new(ObtainBy.Inspect, open[0].Id) });

        Assert.True(Reachability.Explore(file).EvidenceIds.IsSupersetOf(open.Select(e => e.Id)));
    }
}
