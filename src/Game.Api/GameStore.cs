using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Core.Play;

namespace Game.Api;

/// <summary>One case being played. The file never changes; progress is replaced on every save.</summary>
public sealed class GameSession(string folder, CaseFile file, Progress progress)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private volatile Progress progress = progress;

    public CaseEngine Engine { get; } = new(file);
    public CaseFile File => Engine.File;
    public Progress Progress => progress;

    private bool removed;

    /// <summary>Throws the case away. A reply still being spoken has nowhere to go after this.</summary>
    public async Task RemoveAsync()
    {
        await gate.WaitAsync();
        try
        {
            removed = true;
            Directory.Delete(folder, recursive: true);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Applies a change to a copy and saves it before anyone can see it, so memory and disk never disagree.</summary>
    public async Task<(Progress Progress, T Result)> UpdateAsync<T>(Func<Progress, T> change)
    {
        await gate.WaitAsync();
        try
        {
            if (removed) throw new RuleException("That case isn't here any more.");
            var next = progress.Copy();
            var result = change(next);
            next.UpdatedAt = DateTimeOffset.UtcNow;
            next.Version++;
            await GameStore.WriteAsync(Path.Combine(folder, GameStore.ProgressFileName), JsonSerializer.Serialize(next, CaseJson.Options));
            progress = next;
            return (next, result);
        }
        finally
        {
            gate.Release();
        }
    }
}

/// <summary>Keeps every case in its own folder under the data directory.</summary>
public sealed partial class GameStore
{
    public const string ProgressFileName = "progress.json";

    private readonly string root;
    private readonly Library library;
    private readonly ConcurrentDictionary<string, GameSession> sessions = [];
    private readonly SemaphoreSlim starting = new(1, 1);

    public GameStore(string dataDirectory, Library library, ILogger<GameStore> log)
    {
        root = Path.Combine(dataDirectory, "cases");
        this.library = library;
        Directory.CreateDirectory(root);

        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            var id = Path.GetFileName(folder);
            try
            {
                var file = CaseJson.Read(System.IO.File.ReadAllText(Path.Combine(folder, CaseJson.TruthFileName)));
                var progress = JsonSerializer.Deserialize<Progress>(System.IO.File.ReadAllText(Path.Combine(folder, ProgressFileName)), CaseJson.Options)!;
                sessions[id] = new GameSession(folder, file, progress);
            }
            catch (Exception error) when (error is IOException or JsonException)
            {
                // The type only: a JSON error can quote the case.
                log.LogWarning("Skipped save {Id}: it could not be read ({Problem}).", id, error.GetType().Name);
            }
        }
    }

    public IEnumerable<GameSession> All => sessions.Values.OrderByDescending(s => s.Progress.UpdatedAt);

    public GameSession? Find(string id) => IdPattern().IsMatch(id) ? sessions.GetValueOrDefault(id) : null;

    /// <summary>Opens a fresh copy of a hand-written case.</summary>
    public Task<GameSession> StartAsync(string actionId, string caseId) =>
        library.Find(caseId) is { } file ? StartAsync(actionId, file) : throw new RuleException("That case isn't here.");

    /// <summary>Puts a case in the cabinet, ready to play. Repeating the same action returns the same game.</summary>
    public async Task<GameSession> StartAsync(string actionId, CaseFile file)
    {
        await starting.WaitAsync();
        try
        {
            if (sessions.Values.FirstOrDefault(s => s.Progress.StartedBy == actionId) is { } existing) return existing;

            var id = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(6));
            var folder = Path.Combine(root, id);
            var progress = new CaseEngine(file).Start(id, actionId, DateTimeOffset.UtcNow);

            Directory.CreateDirectory(folder);
            await WriteAsync(Path.Combine(folder, CaseJson.TruthFileName), CaseJson.Write(file));
            await WriteAsync(Path.Combine(folder, ProgressFileName), JsonSerializer.Serialize(progress, CaseJson.Options));
            return sessions[id] = new GameSession(folder, file, progress);
        }
        finally
        {
            starting.Release();
        }
    }

    public async Task RemoveAsync(string id)
    {
        if (Find(id) is { } game && sessions.TryRemove(id, out _)) await game.RemoveAsync();
    }

    /// <summary>Writes beside the old file and swaps, so a crash never leaves half a save.</summary>
    public static async Task WriteAsync(string path, string text)
    {
        var temporary = path + ".tmp";
        await System.IO.File.WriteAllTextAsync(temporary, text);
        System.IO.File.Move(temporary, path, overwrite: true);
    }

    [GeneratedRegex("^[0-9a-f]{12}$")] private static partial Regex IdPattern();
}
