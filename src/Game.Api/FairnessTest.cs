using System.Globalization;
using Game.AI;
using Game.Core;

namespace Game.Api;

/// <summary>
/// Developer command: AI detectives play a case several times, with limited questions and only a player's moves.
/// The report holds numbers only, so it is safe to read before playing.
/// </summary>
public static class FairnessTest
{
    private const int Attempts = 5;
    private const int DefaultQuestions = 30;
    private const string TranscriptName = "fairness-test.SPOILER.log";

    public static async Task<int> RunAsync(string[] args)
    {
        var name = args is [var first, ..] && !first.StartsWith('-') ? first : null;
        if (PaidCommand.Prepare(name is null ? args : args[1..]) is not { } command) return 1;
        if (Find(command, name) is not var (what, file))
        {
            Console.Error.WriteLine("There is no such case. Give the name of a folder in cases/ or data/cases/, or nothing for the newest case you have.");
            return 1;
        }

        var questions = Math.Clamp(command.Settings.GetValue("Questions", DefaultQuestions), 5, 100);
        var estimate = Estimate(command.Models, questions);
        Console.WriteLine($"This sends {Attempts} AI detectives through {what}, with {questions} questions each.");
        if (!PaidCommand.Confirm(estimate, estimate * 2)) return 0;

        var costs = new CostMeter(command.Models);
        var model = new ClaudeModel(command.Models, costs, command.Key);
        Console.WriteLine("They are at work. This takes several minutes.");
        var runs = Enumerable.Range(1, Attempts).Select(async n =>
        {
            var sleuth = new Sleuth(file, model, questions, () => { if (costs.Dollars > estimate * 2) throw new OverBudgetException(); });
            try
            {
                var attempt = await sleuth.PlayAsync(CancellationToken.None);
                Console.WriteLine($"  Detective {n} has closed the case.");
                return (Attempt: attempt, sleuth.Transcript, Problem: (string?)null);
            }
            catch (Exception error)
            {
                // Messages meant for the player are safe to print. Others could quote the case.
                var problem = error switch
                {
                    OverBudgetException => "the spending limit was reached",
                    Game.Core.Play.SuspectUnavailableException => error.Message,
                    ModelRefusedException => "the model declined to go on",
                    _ => error.GetType().Name,
                };
                Console.WriteLine($"  Detective {n} did not finish: {problem}");
                return (Attempt: (Attempt?)null, sleuth.Transcript, Problem: problem);
            }
        });
        var done = await Task.WhenAll(runs);

        Directory.CreateDirectory(command.Data);
        var log = Path.Combine(command.Data, TranscriptName);
        await File.WriteAllTextAsync(log, string.Join("\n", done.Select((d, i) => $"\n######## Detective {i + 1} ########\n{d.Transcript}")));
        Console.WriteLine(Report([.. done.Select(d => d.Attempt).OfType<Attempt>()], questions));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Cost: ${costs.Dollars:0.00}. Everything they said is in {log}, which gives the solution away."));
        return done.All(d => d.Attempt is not null) ? 0 : 1;
    }

    public static string Report(IReadOnlyList<Attempt> attempts, int questions)
    {
        if (attempts.Count == 0) return "\nNobody finished, so there is nothing to report.";
        var solved = attempts.Count(a => a.Verdict.Solved);
        var used = attempts.Select(a => a.Questions).Order().ToList();
        var typical = used[used.Count / 2];
        var conclusion =
            attempts.Count < Attempts ? "Too few detectives finished to be sure."
            : solved == 0 ? "PROBABLY UNFAIR: nobody found the killer."
            : solved == Attempts && typical <= questions / 3 ? "PROBABLY TOO EASY: everybody found the killer, and quickly."
            : "LOOKS FAIR.";
        return $"""

            Found the killer        {solved} of {attempts.Count}
            Found the motive        {attempts.Count(a => a.Motive)} of {attempts.Count}
            Found the method        {attempts.Count(a => a.Method)} of {attempts.Count}
            Questions used          {string.Join(", ", used)} (of {questions})
            Clues missed            {string.Join(", ", attempts.Select(a => a.Clues - a.CluesFound))} (of {attempts[0].Clues})
            Lies left standing      {string.Join(", ", attempts.Select(a => a.Lies - a.LiesBroken))} (of {attempts[0].Lies})
            Scores                  {string.Join(", ", attempts.Select(a => a.Verdict.Total))} (of 100)

            {conclusion}
            """;
    }

    /// <summary>The description never holds more than the title, which is on the cover anyway.</summary>
    private static (string What, CaseFile File)? Find(PaidCommand command, string? name)
    {
        // A bare name only, so that this can't wander off through the disk.
        if (name is not null && name != Path.GetFileName(name)) return null;
        var saves = new DirectoryInfo(Path.Combine(command.Data, "cases"));
        IEnumerable<string> folders = name is not null
            ? [Path.Combine(command.Cases, name), Path.Combine(saves.FullName, name)]
            : saves.Exists ? saves.EnumerateDirectories().OrderByDescending(d => d.CreationTimeUtc).Select(d => d.FullName) : [];
        var path = folders.Select(f => Path.Combine(f, CaseJson.TruthFileName)).FirstOrDefault(File.Exists);
        if (path is null) return null;
        var file = CaseJson.Read(File.ReadAllText(path));
        return ($"\"{file.Title}\"", file);
    }

    /// <summary>Assumes every question is used, a detective's call for every two of them, and conversations of about 12,000 tokens.</summary>
    public static decimal Estimate(ModelSettings models, int questions)
    {
        var suspect = 1500 * models.Suspect.CacheReadPrice + 900 * models.Suspect.CacheWritePrice + 300 * models.Suspect.OutputPrice
                      + 4 * (900 * models.Clerk.CacheWritePrice + 5 * models.Clerk.OutputPrice);
        var sleuth = 12_000 * models.Sleuth.CacheReadPrice + 900 * models.Sleuth.CacheWritePrice + 700 * models.Sleuth.OutputPrice;
        return Math.Ceiling(Attempts * (questions * suspect + (questions / 2 + 6) * sleuth) / 10_000m) / 100m;
    }

    private sealed class OverBudgetException : Exception;
}
