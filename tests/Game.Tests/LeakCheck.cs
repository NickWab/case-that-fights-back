using System.Text.Json;
using System.Text.Json.Nodes;
using Game.Core;
using Game.Core.Play;

namespace Game.Tests;

/// <summary>
/// Searches a response for anything the player has not discovered. Everything in the case files counts as
/// hidden unless it is listed here as known, so a new hidden field is covered without changing this check.
/// </summary>
internal static class LeakCheck
{
    /// <summary>Shorter strings are IDs and labels, which are compared whole instead.</summary>
    private const int MinTextLength = 12;

    private static readonly string[] ForbiddenFields =
        ["killer", "truth", "important", "reason", "finding", "herring", "hidden", "knowledge", "personality", "solution", "exposed", "secret", "murder", "summary"];

    public static void Search(string response, CaseFile file, Progress progress, bool choicesAllowed, string where)
    {
        if (response.Length == 0) return;
        var (texts, fields) = (new List<string>(), new List<string>());
        foreach (var line in response.Trim().Split('\n')) Walk(JsonNode.Parse(line), texts, fields);

        // Streamed text arrives in pieces, so it is also checked joined together.
        texts.Add(string.Concat(response.Trim().Split('\n').Select(l => (JsonNode.Parse(l) as JsonObject)?["text"] is JsonValue v ? v.ToString() : "")));

        var known = Known(file, progress, choicesAllowed);
        var hidden = AllStrings(CaseJson.Write(file)).ToHashSet();
        if (Sample.Library.Scripts.TryGetValue(file.Id, out var script)) hidden.UnionWith(AllStrings(JsonSerializer.Serialize(script, CaseJson.Options)));
        // Words inside something already discovered are not hidden either.
        hidden.RemoveWhere(h => known.Any(k => k.Contains(h, StringComparison.OrdinalIgnoreCase)));
        hidden.RemoveWhere(h => Enum.TryParse<LieStage>(h, ignoreCase: true, out _));
        // The words that trigger scripted answers are everyday phrases such as "after dinner".
        if (script is not null) hidden.ExceptWith(script.Suspects.SelectMany(s => s.Topics).SelectMany(t => t.Keywords));

        // Messages never quote what leaked: that would put it in the test output.
        // A suspect may mention, say, a key in passing, so names of undiscovered items are allowed in speech only.
        var names = file.Evidence.Select(e => e.Name).ToHashSet();
        var speech = progress.Turns.Values.SelectMany(t => t).Select(t => t.Reply).OfType<string>().ToList();
        var written = texts.Where(t => !speech.Any(reply => reply.Contains(t.Trim()))).ToList();
        Assert.False(hidden.Where(h => h.Length >= MinTextLength)
                .Any(h => (names.Contains(h) ? written : texts).Any(t => t.Contains(h, StringComparison.OrdinalIgnoreCase))),
            $"{where}: hidden text in a response.");

        var hiddenIds = file.Truth.Events.Select(e => e.Id)
            .Concat(file.Suspects.SelectMany(s => s.Lies).Select(l => l.Id))
            .Concat(file.Suspects.SelectMany(s => s.Knowledge).Select(k => k.Id))
            .Concat(file.Evidence.Where(e => !progress.Has(e.Id)).Select(e => e.Id))
            .Concat(file.Evidence.Where(e => !progress.Has(e.Id)).Select(e => e.Name))
            .Concat(choicesAllowed ? [] : file.Accusation.Motives.Concat(file.Accusation.Methods).Select(o => o.Id));
        Assert.False(hiddenIds.Any(texts.Contains), $"{where}: a hidden ID or name in a response.");
        Assert.False(fields.Any(f => ForbiddenFields.Any(x => f.Contains(x, StringComparison.OrdinalIgnoreCase))),
            $"{where}: a field that should not exist.");
    }

    private static HashSet<string> Known(CaseFile file, Progress progress, bool choices)
    {
        var known = new HashSet<string> { file.Title, file.Setting.Name, file.Setting.Description, file.Victim.Name, file.Victim.Occupation, file.Victim.Description };
        known.UnionWith(file.OpeningFacts);
        known.UnionWith(file.OpeningTimeline.Select(f => f.Text));

        foreach (var room in file.FloorPlan.Rooms)
        {
            known.UnionWith([room.Name, room.Description]);
            var open = room.Lock is null
                       || (room.Lock.OpensWith.EvidenceIds.All(progress.Has) && room.Lock.OpensWith.LieIds.All(id => progress.StageOf(id) == LieStage.Truth));
            // The locked door is there to be read from the start.
            if (room.Lock is not null) known.Add(room.Lock.Reason);
            if (open) known.UnionWith(room.Spots.Select(s => s.Name));
            // "Nothing found" is only ever shown where nothing was hidden.
            known.UnionWith(room.Spots.Where(s => progress.SearchedSpots.Contains(s.Id) && file.Evidence.All(e => e.Obtain.TargetId != s.Id)).Select(s => s.NothingFound));
        }

        foreach (var suspect in file.Suspects)
        {
            known.UnionWith([suspect.Name, suspect.Occupation, suspect.PublicFacts, suspect.OpeningStatement, .. suspect.Claims.Select(c => c.Text)]);
            foreach (var lie in suspect.Lies)
            {
                // Only the step reached now is on show, but earlier ones have been seen.
                var stage = progress.StageOf(lie.Id);
                if (stage >= LieStage.Denial) known.Add(lie.Stages.Denial);
                if (stage >= LieStage.PartialAdmission) known.Add(lie.Stages.PartialAdmission);
                if (stage >= LieStage.Truth) known.UnionWith([lie.Stages.Truth, .. lie.Proves.Select(f => f.Text)]);
            }
            // Whatever they have actually said. A reply still streaming is saved by the time it is checked.
            known.UnionWith(progress.TurnsWith(suspect.Id).Select(t => t.Reply).OfType<string>());
        }

        foreach (var found in progress.Evidence)
        {
            var item = file.Evidence.Single(e => e.Id == found.Id);
            known.UnionWith([item.Name, item.Description, JsonNamingPolicy.CamelCase.ConvertName(item.Kind.ToString()), .. item.Details.Select(d => d.Label)]);
            foreach (var detail in found.Inspected.Select(i => item.Details[i])) known.UnionWith([detail.Text, detail.Proves?.Text ?? ""]);
        }

        if (choices) known.UnionWith(file.Accusation.Motives.Concat(file.Accusation.Methods).Select(o => o.Text));
        return known;
    }

    private static List<string> AllStrings(string json)
    {
        var texts = new List<string>();
        Walk(JsonNode.Parse(json), texts, []);
        return texts;
    }

    private static void Walk(JsonNode? node, List<string> texts, List<string> fields)
    {
        switch (node)
        {
            case JsonObject item:
                foreach (var (name, value) in item) { fields.Add(name); Walk(value, texts, fields); }
                break;
            case JsonArray list:
                foreach (var value in list) Walk(value, texts, fields);
                break;
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                texts.Add(value.GetValue<string>());
                break;
        }
    }
}
