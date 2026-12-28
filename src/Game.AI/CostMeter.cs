namespace Game.AI;

public sealed record TokenCount(long Input, long CacheRead, long CacheWrite, long Output);

/// <summary>Adds up what the API calls cost. It sees numbers only, never text.</summary>
public sealed class CostMeter(ModelSettings settings)
{
    private readonly Lock gate = new();
    private decimal dollars;

    public decimal Dollars { get { lock (gate) return dollars; } }

    public void Add(ModelRole role, TokenCount used)
    {
        var price = settings.For(role);
        var cost = (used.Input * price.InputPrice + used.CacheRead * price.CacheReadPrice
                    + used.CacheWrite * price.CacheWritePrice + used.Output * price.OutputPrice) / 1_000_000m;
        lock (gate) dollars += cost;
    }
}
