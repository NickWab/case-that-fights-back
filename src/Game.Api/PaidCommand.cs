using System.Globalization;
using Game.AI;

namespace Game.Api;

/// <summary>What the developer commands that cost money have in common: the key, the settings, and asking first.</summary>
internal sealed record PaidCommand(string Key, ModelSettings Models, IConfiguration Settings)
{
    public string Data => Settings["Data"] ?? "data";
    public string Cases => Settings["Cases"] ?? "cases";

    public static PaidCommand? Prepare(string[] args)
    {
        // The key comes from the environment and goes only to the client. It is never printed or saved.
        if (Environment.GetEnvironmentVariable(ClaudeModel.KeyVariable) is not { Length: > 0 } key)
        {
            Console.Error.WriteLine($"Set {ClaudeModel.KeyVariable} first. The README shows how.");
            return null;
        }
        var settings = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true).AddCommandLine(args).Build();
        return new(key, settings.GetSection("Models").Get<ModelSettings>() ?? new ModelSettings(), settings);
    }

    public static bool Confirm(decimal estimate, decimal limit)
    {
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Estimated cost: ${estimate:0.00}. It stops if it reaches ${limit:0.00}."));
        Console.Write("Go ahead? (y/n) ");
        if (Console.ReadLine()?.Trim().ToLowerInvariant() is "y" or "yes") return true;
        Console.WriteLine("Nothing was sent.");
        return false;
    }
}
