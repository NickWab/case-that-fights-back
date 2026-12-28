using Game.Core;

namespace Game.AI.Writing;

/// <summary>A starting point drawn at random, so that cases don't all come out alike.</summary>
/// <param name="Used">Titles and places of earlier cases, to stay away from.</param>
public sealed record Premise(Scenery Scenery, string Place, string Era, string Weather, string Quarrel, string Flavour, IReadOnlyList<string> Used)
{
    private static readonly Dictionary<Scenery, string[]> Places = new()
    {
        [Scenery.Observatory] = ["a private observatory on a bare ridge", "a university weather station in the hills"],
        [Scenery.Manor] = ["a country house with more rooms than servants", "a moated grange that is being sold up", "a clock collector's house in the fens", "a rose breeder's estate"],
        [Scenery.Island] = ["a lighthouse on a tidal rock", "a bird warden's station on a small island", "a sea fort turned into a private home"],
        [Scenery.Ship] = ["a small passenger steamer held off a fogbound port", "a river boat frozen into the ice", "a yacht at anchor in a sheltered inlet"],
        [Scenery.Theatre] = ["a provincial theatre after the last performance", "a puppet theatre on the eve of its hundredth season", "a small opera house closed for repairs"],
        [Scenery.Hotel] = ["a mountain hotel out of season", "a spa hotel on its last weekend", "a railway hotel at the end of a branch line"],
        [Scenery.Abbey] = ["an abbey turned into a school, in the holidays", "a priory that makes honey and candles", "a cathedral library during a stocktaking"],
    };

    private static readonly string[] Eras = ["1911", "1923", "1928", "1934", "1937", "1948", "1953", "1958", "1962"];
    private static readonly string[] Weathers =
        ["snow has closed the road", "the river has flooded the only bridge", "fog has settled so thickly that nobody can leave", "a gale has brought the telephone line down", "the last train has gone and the next is tomorrow", "a landslip has cut the road"];
    private static readonly string[] Quarrels =
    [
        "a reputation that rests on someone else's work", "a will about to be changed", "a promise broken many years ago", "a theft hidden in the accounts",
        "a false identity about to be found out", "a forged object that everyone admired", "a letter that should have been delivered and never was",
        "protecting someone else from the truth", "a partnership in which one side has been cheated", "an accident long ago that was no accident",
        "a formula or design sold to a rival", "a testimony given falsely in another case",
    ];
    private static readonly string[] Flavours =
        ["wry and dry", "melancholy, with flashes of warmth", "brisk and theatrical", "quiet and precise", "faintly absurd, played perfectly straight", "stately and a little sinister"];

    public static IReadOnlyCollection<Scenery> Choices => Places.Keys;

    public static Premise Draw(Random random, Scenery? wanted, IReadOnlyList<string> used)
    {
        var scenery = wanted ?? Pick([.. Places.Keys]);
        return new(scenery, Pick(Places[scenery]), Pick(Eras), Pick(Weathers), Pick(Quarrels), Pick(Flavours), used);

        T Pick<T>(T[] from) => from[random.Next(from.Length)];
    }
}
