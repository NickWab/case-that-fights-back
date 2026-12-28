using Game.Core;
using Game.Core.Validation;

namespace Game.Tests;

public class ValidatorTests
{
    private static readonly CaseFile Good = Sample.Load();

    /// <summary>Compares codes only, so a failing test never prints the solution.</summary>
    private static void Rejects(CaseFile broken, params IssueCode[] expected) =>
        Assert.Equal(expected.Order(), CaseValidator.Validate(broken).Issues.Select(i => i.Code).Distinct().Order());

    [Fact]
    public void Every_library_case_is_valid()
    {
        foreach (var cover in Sample.Library.Covers) Assert.Equal("Valid", CaseValidator.Validate(Sample.Library.Find(cover.Id)!).SafeSummary());
    }

    [Fact]
    public void Sample_case_is_valid() => Assert.Equal("Valid", CaseValidator.Validate(Good).SafeSummary());

    // ---- References ----------------------------------------------------------------------------

    [Fact]
    public void Rejects_a_duplicate_id() =>
        Rejects(Good.WithSuspect(Good.Innocent().Id, s => s with { Claims = [.. s.Claims, s.Claims[0]] }), IssueCode.DuplicateId);

    [Fact]
    public void Rejects_the_wrong_number_of_suspects_or_evidence()
    {
        Rejects(Good with { Evidence = [.. Good.Evidence, Good.Evidence[0] with { Id = "extra" }] }, IssueCode.WrongCount);
        Rejects(Good with { Suspects = [.. Good.Suspects, Good.Innocent() with { Id = "extra", Claims = [], Knowledge = [], Lies = [] }] },
            IssueCode.WrongCount);
    }

    public static TheoryData<string, Func<CaseFile, CaseFile>> BrokenReferences => new()
    {
        { "killer", f => f.WithTruth(t => t with { KillerId = "nobody" }) },
        { "victim as killer", f => f.WithTruth(t => t with { KillerId = f.Victim.Id }) },
        { "murder event", f => f.WithTruth(t => t with { MurderEventId = "x" }) },
        { "means event", f => f.WithTruth(t => t with { MeansEventId = "x" }) },
        { "motive", f => f.WithTruth(t => t with { MotiveId = "x" }) },
        { "method", f => f.WithTruth(t => t with { MethodId = "x" }) },
        { "movement room", f => f.WithMovements(m => m.Select((x, i) => i == 0 ? x with { RoomId = "x" } : x)) },
        { "movement person", f => f.WithMovements(m => m.Append(m[0] with { PersonId = "x" })) },
        { "event person", f => f.WithEvent(f.Truth.MurderEventId, e => e with { People = [.. e.People, "x"] }) },
        { "passage", f => f with { FloorPlan = f.FloorPlan with { Passages = [.. f.FloorPlan.Passages, new Passage("x", f.FloorPlan.Rooms[0].Id, 1)] } } },
        { "room lock", f => f.WithRooms(r => r.Lock is null ? r : r with { Lock = r.Lock with { OpensWith = new(["x"], []) } }) },
        { "empty lock", f => f.WithRooms(r => r.Lock is null ? r : r with { Lock = r.Lock with { OpensWith = new([], []) } }) },
        { "knowledge event", f => f.WithSuspect(f.Innocent().Id, s => s with { Knowledge = [new("k", KnowledgeSource.Saw, "Text", "x")] }) },
        { "knowledge without event", f => f.WithSuspect(f.Innocent().Id, s => s with { Knowledge = [new("k", KnowledgeSource.Saw, "Text")] }) },
        { "lie claim", f => f.WithSuspect(f.Killer().Id, s => s with { Lies = [.. s.Lies.Select(l => l with { ClaimId = "x" })] }) },
        { "lie about someone else's claim", f => f.WithSuspect(f.Killer().Id, s => s with { Lies = [.. s.Lies.Select(l => l with { ClaimId = f.Innocent().Claims[0].Id })] }) },
        { "lie evidence", f => f.WithSuspect(f.Killer().Id, s => s with { Lies = [.. s.Lies.Select(l => l with { ExposedBy = ["x"] })] }) },
        { "lie truth", f => f.WithSuspect(f.Killer().Id, s => s with { Lies = [.. s.Lies.Select(l => l with { TruthEventIds = [] })] }) },
        { "evidence source", f => f.WithEvidence(_ => true, e => e with { SourceEventIds = ["x"] }) },
        { "evidence spot", f => f.WithEvidence(e => e.Obtain.By == ObtainBy.Search, e => e with { Obtain = new(ObtainBy.Search, "x") }) },
        { "missing spot", f => f.WithEvidence(e => e.Obtain.By == ObtainBy.Search, e => e with { Obtain = new(ObtainBy.Search) }) },
        { "finding suspect", f => f.WithEvidence(e => e.Findings.Count > 0, e => e with { Findings = [new(Aspect.Means, ["x"], "Text")] }) },
        { "empty finding", f => f.WithEvidence(e => e.Findings.Count > 0, e => e with { Findings = [new(Aspect.Means, [], "Text")] }) },
        { "red herring suspect", f => f.WithEvidence(e => e.RedHerring is not null, e => e with { RedHerring = e.RedHerring! with { SuspectId = "x" } }) },
        { "red herring explanation", f => f.WithEvidence(e => e.RedHerring is not null, e => e with { RedHerring = e.RedHerring! with { ExplainedBy = new([], ["x"]) } }) },
    };

    [Theory]
    [MemberData(nameof(BrokenReferences), DisableDiscoveryEnumeration = true)]
    public void Rejects_a_broken_reference(string what, Func<CaseFile, CaseFile> breakIt)
    {
        Assert.NotEmpty(what);
        Rejects(breakIt(Good), IssueCode.BrokenReference);
    }

    [Fact]
    public void Rejects_a_time_range_that_runs_backwards() =>
        Rejects(Good.WithEvent(Good.Truth.MurderEventId, e => e with { To = new(e.From.Minutes - 1) }), IssueCode.InvalidTimeRange);

    [Fact]
    public void Rejects_a_claim_with_a_room_but_no_time() =>
        Rejects(Good.WithSuspect(Good.Killer().Id, s => s with { Claims = [.. s.Claims.Select(c => c with { From = null })] }),
            IssueCode.InvalidTimeRange);

    [Fact]
    public void Rejects_a_passage_that_takes_no_time() =>
        Rejects(Good with { FloorPlan = Good.FloorPlan with { Passages = [.. Good.FloorPlan.Passages.Select(p => p with { Minutes = 0 })] } },
            IssueCode.InvalidPassage);

    [Fact]
    public void Rejects_rooms_that_overlap_on_the_map() =>
        Rejects(Good.WithRooms(r => r with { Plan = new(0, 0, 1, 1) }), IssueCode.InvalidRoomPlan);

    [Fact]
    public void Rejects_a_timeline_fact_outside_its_event() =>
        Rejects(Good with { OpeningTimeline = [.. Good.OpeningTimeline.Select(f => f with { From = new(0) })] }, IssueCode.FactOutsideEvent);

    // ---- Timeline ------------------------------------------------------------------------------

    [Fact]
    public void Rejects_someone_in_two_places_at_once()
    {
        // An innocent's last stay gains a one-minute overlap somewhere else.
        var last = Good.Truth.Movements.Last(m => m.PersonId == Good.Innocent().Id);
        var elsewhere = Good.FloorPlan.Rooms.First(r => r.Id != last.RoomId && r.Id != Good.Murder().RoomId).Id;
        Rejects(Good.WithMovements(m => m.Append(new(last.PersonId, elsewhere, new(last.To.Minutes - 1), last.To))),
            IssueCode.TwoPlacesAtOnce);
    }

    [Fact]
    public void Rejects_a_walk_that_is_too_fast()
    {
        var plan = Good.FloorPlan with { Passages = [.. Good.FloorPlan.Passages.Select(p => p with { Minutes = p.Minutes + 5 })] };
        Rejects(Good with { FloorPlan = plan }, IssueCode.ImpossibleTravel);
    }

    [Fact]
    public void Rejects_a_walk_between_rooms_with_no_route()
    {
        var plan = Good.FloorPlan with { Passages = [] };
        Assert.Contains(IssueCode.ImpossibleTravel, CaseValidator.Validate(Good with { FloorPlan = plan }).Issues.Select(i => i.Code));
    }

    [Fact]
    public void Rejects_unexplained_time()
    {
        Rejects(Good.WithTruth(t => t with { NightStarts = new(t.NightStarts.Minutes - 10) }), IssueCode.UnaccountedTime);

        // A hole in the middle of the night: a long stay is cut short.
        var stay = Good.Truth.Movements.Where(m => m.PersonId == Good.Innocent().Id).MaxBy(m => m.To - m.From)!;
        var codes = CaseValidator.Validate(Good.WithMovements(m => m.Select(x => x == stay ? x with { To = new(x.To.Minutes - 10) } : x)))
            .Issues.Select(i => i.Code);
        Assert.Contains(IssueCode.UnaccountedTime, codes);
    }

    [Fact]
    public void Rejects_an_event_attended_by_someone_who_was_elsewhere()
    {
        var item = Good.Truth.Events.First(e => e.Id != Good.Truth.MurderEventId && !e.People.Contains(Good.Innocent().Id));
        Rejects(Good.WithEvent(item.Id, e => e with { People = [.. e.People, Good.Innocent().Id] }), IssueCode.EventAttendanceMismatch);
    }

    [Fact]
    public void Rejects_a_victim_who_was_not_at_the_murder() =>
        Rejects(Good.WithEvent(Good.Truth.MurderEventId, e => e with { People = [Good.Truth.KillerId] }), IssueCode.VictimNotAtMurder);

    [Fact]
    public void Rejects_a_killer_without_opportunity() =>
        Assert.Contains(IssueCode.KillerHadNoOpportunity,
            CaseValidator.Validate(Good.WithTruth(t => t with { KillerId = Good.Innocent().Id })).Issues.Select(i => i.Code));

    [Fact]
    public void Rejects_a_killer_who_only_got_the_weapon_afterwards()
    {
        var after = Good.Truth.Events.First(e => e.From > Good.Murder().To && e.People.Contains(Good.Truth.KillerId));
        Rejects(Good.WithTruth(t => t with { MeansEventId = after.Id }), IssueCode.KillerHadNoMeans);
    }

    [Fact]
    public void Rejects_a_murder_with_a_witness()
    {
        var murder = Good.Murder();
        var witness = Good.Innocent().Id;
        var broken = Good.WithMovements(m => m.Append(new(witness, murder.RoomId, murder.From, murder.To)));
        Assert.Contains(IssueCode.WitnessedMurder, CaseValidator.Validate(broken).Issues.Select(i => i.Code));
    }

    // ---- Suspects ------------------------------------------------------------------------------

    [Fact]
    public void Rejects_an_innocent_who_knows_about_the_murder()
    {
        foreach (var source in new[] { KnowledgeSource.Did, KnowledgeSource.Saw })
            Rejects(Good.WithSuspect(Good.Innocent().Id, s => s with { Knowledge = [.. s.Knowledge, new("k", source, "Text", Good.Truth.MurderEventId)] }),
                IssueCode.KnowledgeNotPossible);
    }

    [Fact]
    public void Rejects_a_sound_heard_from_too_far_away()
    {
        var far = Good.Truth.Events
            .SelectMany(e => Good.Suspects, (e, s) => (e, s))
            .First(x => Good.Truth.Movements.Where(m => m.PersonId == x.s.Id && m.From <= x.e.To && m.To >= x.e.From)
                .All(m => m.RoomId != x.e.RoomId && !Good.FloorPlan.AreAdjacent(m.RoomId, x.e.RoomId)));
        Rejects(Good.WithSuspect(far.s.Id, s => s with { Knowledge = [.. s.Knowledge, new("k", KnowledgeSource.Heard, "Text", far.e.Id)] }),
            IssueCode.KnowledgeNotPossible);
    }

    [Fact]
    public void Rejects_a_false_claim_that_is_not_marked_as_a_lie()
    {
        var murder = Good.Murder();
        Rejects(Good.WithSuspect(Good.Innocent().Id, s => s with { Claims = [.. s.Claims, new("c", "Text", murder.RoomId, murder.From, murder.To)] }),
            IssueCode.ClaimContradictsTruth);
    }

    [Fact]
    public void Rejects_a_lie_that_is_true()
    {
        var truth = Good.Truth.Movements.First(m => m.PersonId == Good.Truth.KillerId);
        var lie = Good.Killer().Lies.First(l => l.Important);
        Rejects(Good.WithSuspect(Good.Truth.KillerId, s => s with
        {
            Claims = [.. s.Claims.Select(c => c.Id == lie.ClaimId ? c with { RoomId = truth.RoomId, From = truth.From, To = truth.To } : c)],
        }), IssueCode.LieIsActuallyTrue);
    }

    [Fact]
    public void Rejects_a_killer_with_nothing_important_to_expose() =>
        Rejects(Good.WithSuspect(Good.Truth.KillerId, s => s with { Lies = [.. s.Lies.Select(l => l with { Important = false })] }),
            IssueCode.KillerHasNoImportantLie);

    [Fact]
    public void Rejects_innocents_with_nothing_to_hide()
    {
        var honest = Good with { Suspects = [.. Good.Suspects.Select(s => s.Id == Good.Truth.KillerId ? s : s with { Claims = [], Lies = [] })] };
        // Red herrings that rely on those lies being broken are cut loose too.
        honest = honest.WithEvidence(e => e.RedHerring is not null, e => e with { RedHerring = e.RedHerring! with { ExplainedBy = new([e.Id], []) } });
        Rejects(honest, IssueCode.TooFewInnocentLies);
    }

    // ---- Fairness ------------------------------------------------------------------------------

    [Fact]
    public void Rejects_evidence_and_rooms_locked_behind_themselves()
    {
        var hidden = Good.Evidence.First(e => e.Obtain.By == ObtainBy.Search && e.Findings.Count == 0);
        var codes = CaseValidator.Validate(Good.WithEvidence(e => e == hidden, e => e with { Obtain = new(ObtainBy.Inspect, e.Id) }))
            .Issues.Select(i => i.Code).ToList();
        Assert.Contains(IssueCode.EvidenceUnreachable, codes);

        var spotsBehindLock = Good.FloorPlan.Rooms.Single(r => r.Lock is not null).Spots.Select(s => s.Id).ToHashSet();
        var inside = Good.Evidence.First(e => e.Obtain.By == ObtainBy.Search && spotsBehindLock.Contains(e.Obtain.TargetId!));
        codes = [.. CaseValidator.Validate(Good.WithRooms(r => r.Lock is null ? r : r with { Lock = r.Lock with { OpensWith = new([inside.Id], []) } }))
            .Issues.Select(i => i.Code)];
        Assert.Contains(IssueCode.RoomNeverOpens, codes);
        Assert.Contains(IssueCode.EvidenceUnreachable, codes);
    }

    [Fact]
    public void Rejects_an_important_lie_with_only_one_exposing_item() =>
        Rejects(Good.WithSuspect(Good.Truth.KillerId, s => s with { Lies = [.. s.Lies.Select(l => l with { ExposedBy = [l.ExposedBy[0], l.ExposedBy[0]] })] }),
            IssueCode.LieCannotBeExposed);

    [Fact]
    public void Rejects_evidence_that_nothing_in_the_truth_explains()
    {
        Rejects(Good.WithEvidence(e => e.Obtain.By == ObtainBy.OnFile, e => e with { SourceEventIds = [] }), IssueCode.EvidenceNotFromTruth);

        // Found by searching a room where none of its events happened.
        var moved = Good.Evidence.First(e => e.Obtain.By == ObtainBy.Search && e.Findings.Count == 0);
        var home = Good.FloorPlan.Rooms.Single(r => r.Spots.Any(s => s.Id == moved.Obtain.TargetId)).Id;
        var foreign = Good.Truth.Events.First(e => e.RoomId != home && e.Id != Good.Truth.MurderEventId);
        Rejects(Good.WithEvidence(e => e == moved, e => e with { SourceEventIds = [foreign.Id] }), IssueCode.EvidenceNotFromTruth);
    }

    [Fact]
    public void Rejects_clues_that_all_come_from_one_event() =>
        Rejects(Good.WithEvidence(e => e.Findings.Count > 0, e => e with { SourceEventIds = [.. e.SourceEventIds, Good.Truth.MurderEventId] }),
            IssueCode.TooFewIndependentClues);

    [Fact]
    public void Rejects_a_clue_that_rules_out_the_killer()
    {
        var clue = Good.Evidence.First(e => e.Findings.Count > 0);
        var codes = CaseValidator.Validate(Good.WithEvidence(e => e == clue,
            e => e with { Findings = [.. e.Findings, new(Aspect.Means, [Good.Innocent().Id], "Text")] })).Issues.Select(i => i.Code).ToList();
        Assert.Contains(IssueCode.ClueExcludesKiller, codes);
        Assert.Contains(IssueCode.SolutionNotUnique, codes);
    }

    [Theory]
    [InlineData(Aspect.Means)]
    [InlineData(Aspect.Motive)]
    [InlineData(Aspect.Opportunity)]
    public void Rejects_a_case_that_never_establishes_an_aspect(Aspect missing)
    {
        var other = missing == Aspect.Motive ? Aspect.Means : Aspect.Motive;
        Rejects(Good.WithEvidence(e => e.Findings.Count > 0,
            e => e with { Findings = [.. e.Findings.Select(f => f.Aspect == missing ? f with { Aspect = other } : f)] }), IssueCode.MissingAspect);
    }

    [Fact]
    public void Rejects_clues_that_never_narrow_to_one_suspect()
    {
        string[] pair = [Good.Truth.KillerId, Good.Innocent().Id];
        Rejects(Good.WithEvidence(e => e.Findings.Count > 0, e => e with { Findings = [.. e.Findings.Select(f => f with { KillerIsAmong = pair })] }),
            IssueCode.SolutionNotUnique);
    }

    [Fact]
    public void Rejects_a_solution_that_hangs_on_one_clue()
    {
        string[] pair = [Good.Truth.KillerId, Good.Innocent().Id];
        var decisive = Good.Evidence.First(e => e.Findings.Count > 0);
        Rejects(Good.WithEvidence(e => e.Findings.Count > 0,
                e => e with { Findings = [.. e.Findings.Select(f => f with { KillerIsAmong = e == decisive ? [Good.Truth.KillerId] : pair })] }),
            IssueCode.SolutionDependsOnOneClue);
    }

    [Fact]
    public void Rejects_too_few_red_herrings() =>
        Rejects(Good.WithEvidence(_ => true, e => e with { RedHerring = null }), IssueCode.TooFewRedHerrings);

    [Fact]
    public void Rejects_a_red_herring_about_the_real_killer() =>
        Rejects(Good.WithEvidence(e => e.RedHerring is not null, e => e with { RedHerring = e.RedHerring! with { SuspectId = Good.Truth.KillerId } }),
            IssueCode.RedHerringPointsAtKiller);

    [Fact]
    public void Rejects_a_red_herring_with_no_explanation() =>
        Rejects(Good.WithEvidence(e => e.RedHerring is not null, e => e with { RedHerring = e.RedHerring! with { InnocentExplanation = " " } }),
            IssueCode.RedHerringUnexplained);

    [Fact]
    public void Rejects_an_accusation_with_too_few_choices() =>
        Rejects(Good with { Accusation = Good.Accusation with { Methods = [.. Good.Accusation.Methods.Where(m => m.Id == Good.Truth.MethodId)] } },
            IssueCode.AccusationOptionsInvalid);

    // ---- Reporting -----------------------------------------------------------------------------

    [Fact]
    public void Every_issue_code_has_a_test()
    {
        // Codes are matched against this file's source, so a new rule cannot be added without a test.
        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ValidatorTests.cs"));
        Assert.All(Enum.GetNames<IssueCode>(), name => Assert.True(source.Contains($"{nameof(IssueCode)}.{name}"), name));
    }

    [Fact]
    public void Printed_results_contain_codes_but_no_case_content()
    {
        var result = CaseValidator.Validate(Good.WithTruth(t => t with { KillerId = Good.Innocent().Id }));
        Assert.False(result.IsValid);
        foreach (var text in result.Issues.Select(i => i.ToString()).Append(result.SafeSummary()))
            Assert.Matches("^[A-Za-z0-9, ]+$", text);
        Assert.DoesNotContain(result.Issues, i => result.SafeSummary().Contains(i.Detail));
    }
}
