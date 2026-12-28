using Game.Core;
using Game.Core.Generation;
using Game.Core.Validation;

namespace Game.Tests;

public class BlueprintTests
{
    private static readonly Lazy<List<Blueprint>> Many = new(() => [.. Enumerable.Range(0, 400).AsParallel().Select(seed => Blueprint.Create(new Random(seed)))]);

    [Fact]
    public void Every_night_drawn_up_passes_every_rule()
    {
        // Which rule broke is safe to print; these cases have no story and are thrown away.
        var problems = Many.Value.Select(b => CaseValidator.Validate(b.File).SafeSummary()).Where(s => s != "Valid").Distinct();
        Assert.Empty(problems);
    }

    [Fact]
    public void Nothing_about_a_number_or_a_place_gives_the_killer_away()
    {
        foreach (var share in Shares(b => b.File.Truth.KillerId)) Assert.InRange(share, 0.15, 0.35);
        foreach (var share in Shares(b => b.File.Truth.MotiveId)) Assert.InRange(share, 0.15, 0.35);
        foreach (var share in Shares(b => b.File.Truth.MethodId)) Assert.InRange(share, 0.15, 0.35);

        static IEnumerable<double> Shares(Func<Blueprint, string> pick) =>
            Many.Value.GroupBy(pick).Select(g => (double)g.Count() / Many.Value.Count);
    }

    [Fact]
    public void The_nights_differ()
    {
        string Shape(Blueprint b) => string.Join(' ', b.File.Truth.Movements.Select(m => $"{m.PersonId}{m.RoomId}{m.From}"));
        Assert.Equal(Many.Value.Count, Many.Value.Select(Shape).Distinct().Count());
        Assert.True(Many.Value.Select(b => string.Join(' ', b.File.Evidence.Select(e => e.Obtain.By))).Distinct().Count() > 20);
    }

    [Fact]
    public void Everything_the_writer_must_write_has_a_brief()
    {
        foreach (var (file, briefs, _) in Many.Value)
        {
            var ids = file.Truth.Events.Select(e => e.Id).Concat(file.Evidence.Select(e => e.Id))
                .Concat(file.Suspects.SelectMany(s => s.Claims.Select(c => c.Id).Concat(s.Lies.Select(l => l.Id)).Concat(s.Knowledge.Select(k => k.Id))));
            Assert.All(ids, id => Assert.False(string.IsNullOrWhiteSpace(briefs.GetValueOrDefault(id))));
        }
    }

    [Fact]
    public void Nobody_could_simply_have_seen_the_killer_at_work()
    {
        foreach (var (file, _, _) in Many.Value)
        {
            var truth = file.Truth;
            var alone = truth.Events.Where(e => e.People.Count == 1 && e.People[0] == truth.KillerId);
            Assert.DoesNotContain(alone, e => truth.Movements.Any(m => m.PersonId != truth.KillerId && m.RoomId == e.RoomId && m.From <= e.To && m.To >= e.From));
        }
    }

    [Fact]
    public void No_two_false_alibis_are_for_the_same_place_at_the_same_time()
    {
        foreach (var (file, _, _) in Many.Value)
        {
            var told = file.Suspects.SelectMany(s => s.Claims.Where(c => c.RoomId is not null && s.Lies.Any(l => l.ClaimId == c.Id))).ToList();
            Assert.All(told, a => Assert.DoesNotContain(told, b => a.Id != b.Id && a.RoomId == b.RoomId && a.From < b.To && b.From < a.To));
        }
    }

    [Fact]
    public void Doors_are_only_where_walls_touch()
    {
        foreach (var plan in Many.Value.Select(b => b.File.FloorPlan))
        {
            var rooms = plan.Rooms.ToDictionary(r => r.Id, r => r.Plan);
            Assert.All(plan.Passages, p =>
            {
                var (a, b) = (rooms[p.A], rooms[p.B]);
                var across = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
                var down = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
                Assert.True((across == 0 && down > 0) || (down == 0 && across > 0));
            });
        }
    }
}
