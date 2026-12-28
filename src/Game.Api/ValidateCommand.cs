using System.Text.Json;
using Game.Core;
using Game.Core.Validation;

namespace Game.Api;

/// <summary>Developer command: checks a case without printing anything that gives it away.</summary>
public static class ValidateCommand
{
    public static int Run(string path)
    {
        var truthPath = Path.Combine(path, CaseJson.TruthFileName);
        if (!File.Exists(truthPath))
        {
            Console.Error.WriteLine($"No {CaseJson.TruthFileName} in {path}.");
            return 2;
        }

        CaseFile file;
        try
        {
            file = CaseJson.Read(File.ReadAllText(truthPath));
        }
        catch (JsonException error)
        {
            // Only the position is printed: the message itself could quote the case.
            Console.Error.WriteLine($"The case file is not valid JSON for a case (line {error.LineNumber + 1}).");
            return 1;
        }

        var result = CaseValidator.Validate(file);
        Console.WriteLine($"{path}: {result.SafeSummary()}");
        if (result.IsValid) return 0;

        const string logName = "validation.SPOILER.log";
        File.WriteAllLines(Path.Combine(path, logName), result.Issues.Select(i => $"{i.Code}: {i.Detail}"));
        Console.WriteLine($"Details, which give the solution away, are in {logName}.");
        return 1;
    }
}
