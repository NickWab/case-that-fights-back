using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Game.AI;

public static partial class Sentences
{
    /// <summary>
    /// Turns a stream of fragments into whole sentences. An unfinished last sentence is dropped, unless it is all there is.
    /// </summary>
    public static async IAsyncEnumerable<string> From(IAsyncEnumerable<string> pieces, [EnumeratorCancellation] CancellationToken cancel)
    {
        var waiting = new StringBuilder();
        var any = false;
        await foreach (var piece in pieces.WithCancellation(cancel))
        {
            waiting.Append(piece);
            while (End().Match(waiting.ToString()) is { Success: true } end)
            {
                var sentence = Tidy(waiting.ToString(0, end.Index + end.Length));
                waiting.Remove(0, end.Index + end.Length);
                if (sentence.Length == 0) continue;
                any = true;
                yield return sentence;
            }
        }
        var rest = Tidy(waiting.ToString());
        if (rest.Length > 0 && (!any || Finished().IsMatch(rest))) yield return rest;
    }

    // Asterisks would be stage directions or emphasis; both belong to print, not speech.
    private static string Tidy(string text) => Spaces().Replace(Directions().Replace(text, " ").Replace("*", ""), " ").Trim();

    [GeneratedRegex("""(?<!\b(?:Dr|Mr|Mrs|Ms|St|Prof))[.!?…]+["”’')]*(?=\s)|\n+""")] private static partial Regex End();
    [GeneratedRegex("""[.!?…]["”’')]*$""")] private static partial Regex Finished();
    [GeneratedRegex(@"\*[^*]{2,120}\*(?=\s*$)|^\s*\*[^*]{2,120}\*|\([^)]{2,120}\)\s*$")] private static partial Regex Directions();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
}
