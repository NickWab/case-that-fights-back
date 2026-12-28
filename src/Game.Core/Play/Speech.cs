using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Game.Core.Play;

public static partial class Speech
{
    /// <summary>Lets a line out word by word, at the pace of someone talking.</summary>
    public static async IAsyncEnumerable<string> WordsAsync(string line, TimeSpan delay, [EnumeratorCancellation] CancellationToken cancel)
    {
        foreach (var word in Words().Matches(line).Select(m => m.Value))
        {
            yield return word;
            if (delay > TimeSpan.Zero) await Task.Delay(delay, cancel);
        }
    }

    [GeneratedRegex(@"\s*\S+\s*")] private static partial Regex Words();
}
