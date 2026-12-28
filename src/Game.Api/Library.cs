using System.Text.Json;
using Game.Core;
using Game.Core.Play;

namespace Game.Api;

/// <summary>What the cover of a hand-written case says.</summary>
public sealed record Cover(string Id, string Title, string Note);

/// <summary>The hand-written cases that come with the game, each in its own folder with a script for its suspects.</summary>
public sealed class Library
{
    private const string FileName = "library.json";
    private sealed record Entry(string Id, string Note);

    private readonly Dictionary<string, CaseFile> files = [];

    public IReadOnlyList<Cover> Covers { get; }
    public IReadOnlyDictionary<string, Script> Scripts { get; }

    public Library(string folder)
    {
        var entries = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(Path.Combine(folder, FileName)), CaseJson.Options)!;
        foreach (var entry in entries) files[entry.Id] = CaseJson.Read(File.ReadAllText(Path.Combine(folder, entry.Id, CaseJson.TruthFileName)));
        Covers = [.. entries.Select(e => new Cover(e.Id, files[e.Id].Title, e.Note))];
        Scripts = entries.ToDictionary(e => files[e.Id].Id, e => Script.Read(File.ReadAllText(Path.Combine(folder, e.Id, Script.FileName))));
    }

    public CaseFile? Find(string id) => files.GetValueOrDefault(id);
}
