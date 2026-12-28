using Game.Api;
using Game.Core;
using Game.Core.Play;

namespace Game.Tests;

/// <summary>
/// The hand-written sample case. Tests find people and clues by their role, never by name,
/// so reading the tests does not give the solution away.
/// </summary>
internal static class Sample
{
    public static readonly string CasesFolder = Path.Combine(AppContext.BaseDirectory, "cases");
    public static readonly string Json = File.ReadAllText(Path.Combine(CasesFolder, "sample", CaseJson.TruthFileName));
    public static readonly string ScriptJson = File.ReadAllText(Path.Combine(CasesFolder, "sample", Script.FileName));

    public static CaseFile Load() => CaseJson.Read(Json);

    /// <summary>Every hand-written case, by folder.</summary>
    public static readonly Library Library = new(CasesFolder);

    public static Suspect Killer(this CaseFile file) => file.Suspects.Single(s => s.Id == file.Truth.KillerId);
    public static Suspect Innocent(this CaseFile file) => file.Suspects.First(s => s.Id != file.Truth.KillerId);
    public static TruthEvent Murder(this CaseFile file) => file.Truth.Events.Single(e => e.Id == file.Truth.MurderEventId);

    public static CaseFile WithTruth(this CaseFile file, Func<Truth, Truth> change) => file with { Truth = change(file.Truth) };

    public static CaseFile WithMovements(this CaseFile file, Func<IReadOnlyList<Movement>, IEnumerable<Movement>> change) =>
        file.WithTruth(t => t with { Movements = [.. change(t.Movements)] });

    public static CaseFile WithEvent(this CaseFile file, string id, Func<TruthEvent, TruthEvent> change) =>
        file.WithTruth(t => t with { Events = [.. t.Events.Select(e => e.Id == id ? change(e) : e)] });

    public static CaseFile WithSuspect(this CaseFile file, string id, Func<Suspect, Suspect> change) =>
        file with { Suspects = [.. file.Suspects.Select(s => s.Id == id ? change(s) : s)] };

    public static CaseFile WithEvidence(this CaseFile file, Func<Evidence, bool> which, Func<Evidence, Evidence> change) =>
        file with { Evidence = [.. file.Evidence.Select(e => which(e) ? change(e) : e)] };

    public static CaseFile WithRooms(this CaseFile file, Func<Room, Room> change) =>
        file with { FloorPlan = file.FloorPlan with { Rooms = [.. file.FloorPlan.Rooms.Select(change)] } };
}
