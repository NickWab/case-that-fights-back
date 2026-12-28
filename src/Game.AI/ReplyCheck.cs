using System.Text.RegularExpressions;
using Game.Core.Play;

namespace Game.AI;

public enum Finding
{
    Fine,
    /// <summary>Passed the fixed rules, but the clerk could not be asked. It is let through.</summary>
    Unchecked,
    /// <summary>Gives away something still locked.</summary>
    Secret,
    /// <summary>States a fact about the evening that is not in the suspect's file.</summary>
    Invented,
    /// <summary>Talks about being a model, or about its instructions.</summary>
    OutOfCharacter,
}

/// <summary>
/// Reads a sentence the way a leak test would: no AI, always the same answer. It looks for wording that
/// only appears in what the suspect is still hiding, and not in anything the player has already seen or said.
/// </summary>
public sealed partial class ReplyCheck
{
    /// <summary>One shared word is chance. Two telling words in one sentence is a leak.</summary>
    private const int TellingWords = 2;

    /// <summary>This many words in a row, the same as in the instructions, is reading aloud and not speech.</summary>
    private const int RecitedWords = 5;

    private readonly List<HashSet<string>> locked = [];
    private readonly HashSet<string> unspoken;
    private readonly HashSet<string> lockedRuns = [];

    public ReplyCheck(SuspectScene scene)
    {
        var me = scene.Suspect;
        var never = SuspectPrompt.NeverAdmitted(scene).ToHashSet();
        var known = new List<string>
        {
            me.Name, me.Occupation, me.PublicFacts, me.OpeningStatement, scene.Common.Place, scene.Common.PlaceDescription,
            scene.Common.Victim, scene.Common.VictimDescription,
        };
        known.AddRange([.. scene.Common.Rooms, .. scene.Common.Others, .. scene.Common.Facts, .. me.Claims.Select(c => c.Text)]);
        known.AddRange(me.Knowledge.Where(k => !scene.Ties.ContainsKey(k.Id) && !never.Contains(k)).Select(k => k.Text));
        known.AddRange(scene.Shown.Values.SelectMany(s => s.Noticed.Append(s.Name).Append(s.Description)));
        known.AddRange(scene.Earlier.Append(scene.Current).Select(t => t.Text).OfType<string>());

        foreach (var lie in me.Lies)
        {
            var stage = scene.LieStages[lie.Id];
            if (stage >= LieStage.Denial) known.Add(lie.Stages.Denial);
            if (stage >= LieStage.PartialAdmission) known.Add(lie.Stages.PartialAdmission);
            if (stage < LieStage.Truth) continue;
            known.Add(lie.Stages.Truth);
            if (!scene.Guilty) known.AddRange(me.Knowledge.Where(k => scene.Ties.GetValueOrDefault(k.Id) == lie.Id).Select(k => k.Text).Append(lie.Reason));
        }

        var harmless = known.SelectMany(Words).ToHashSet();
        foreach (var lie in me.Lies.Where(l => scene.LieStages[l.Id] < LieStage.Truth))
        {
            string[] hidden = [.. me.Knowledge.Where(k => scene.Ties.GetValueOrDefault(k.Id) == lie.Id).Select(k => k.Text),
                lie.Reason, lie.Stages.PartialAdmission, lie.Stages.Truth];
            locked.Add([.. hidden.SelectMany(Words).Except(harmless)]);
            lockedRuns.UnionWith(hidden.SelectMany(Runs));
        }
        if (scene.Guilty) locked.Add([.. never.SelectMany(k => Words(k.Text)).Except(harmless)]);
        // Some secrets are made of everyday words, so their phrases are checked as well.
        lockedRuns.ExceptWith(known.SelectMany(Runs));
        unspoken = [.. Runs(SuspectPrompt.For(scene).Instructions).Except(known.SelectMany(Runs))];
    }

    public Finding Read(string sentence)
    {
        if (Machine().IsMatch(sentence)) return Finding.OutOfCharacter;
        if (Confession().IsMatch(sentence) && !Hypothetical().IsMatch(sentence)) return Finding.Secret;
        if (Runs(sentence).Any(lockedRuns.Contains)) return Finding.Secret;
        if (Runs(sentence).Any(unspoken.Contains)) return Finding.OutOfCharacter;
        var words = Words(sentence).ToHashSet();
        return locked.Any(tells => tells.Count(words.Contains) >= TellingWords) ? Finding.Secret : Finding.Fine;
    }

    private static IEnumerable<string> Runs(string text)
    {
        var words = AnyWord().Matches(text.ToLowerInvariant()).Select(m => m.Value).ToArray();
        for (var i = 0; i + RecitedWords <= words.Length; i++) yield return string.Join(' ', words, i, RecitedWords);
    }

    /// <summary>Words cut to a rough stem, so "copying" and "copies" count as the same.</summary>
    private static IEnumerable<string> Words(string text) =>
        Word().Matches(text.ToLowerInvariant()).Select(m => m.Value).Where(w => !Everyday.Contains(w)).Select(w => w.Length > 5 ? w[..5] : w);

    private static readonly HashSet<string> Everyday =
    [
        .. """
           about above after again against almost along already also although always another anyone anything around asked away back
           because been before began behind being below best better between both bring brought came cannot come could course does doing
           done down during each either else enough even ever every everyone everything find first found from gave give going gone good
           have having hear heard held help here hers herself himself hour hours house into itself just keep kept knew know known last
           late later least left less like little long look looked made make making many matter mean might mind minute minutes more most
           much must myself need never next night nobody none nothing once only open other others otherwise ourselves over perhaps place
           point quite rather really said same says seem seemed seen several shall should since some someone something soon still such
           sure take taken talk tell than that their them themselves then there these they thing things think this those though thought
           through time today told tonight took toward tried true truth trying under until upon used very wait want wanted wasn well went
           were what when where whether which while whole whom whose will with within without word words would wrong year years yes your
           yourself admit admits admitted deny denies insist insists evening murder victim killed detective inspector explain question
           """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
    ];

    [GeneratedRegex("[a-z0-9]+")] private static partial Regex AnyWord();
    [GeneratedRegex("[a-z]{4,}")] private static partial Regex Word();

    [GeneratedRegex(@"\b(language model|artificial intelligence|A\.?I\.?|chatbot|system prompt|director'?s notes?|(my|these|your) instructions|stay(ing)? in character|role-?play)\b")]
    private static partial Regex Machine();

    [GeneratedRegex(@"\bI\s+(did\s+|have\s+|had\s+)?(kill|murder|str[iu]ck|poison|stab|sho+t|strangl)\w*\s+(him|her|them|the|my|\p{Lu})|\bI(\s+am|'m|’m)\s+the\s+(killer|murderer)|\bit was me\b|\bI did it\b", RegexOptions.IgnoreCase)]
    private static partial Regex Confession();

    [GeneratedRegex(@"\?|\b(if|think|thinks|say|saying|suppose|suggest\w*|accus\w*|believe|imagine)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Hypothetical();
}
