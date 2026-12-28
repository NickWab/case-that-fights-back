namespace Game.AI;

/// <summary>Which model does each job. Prices are in dollars per million tokens and only used to report costs.</summary>
public sealed class ModelSettings
{
    public ModelChoice Suspect { get; init; } = new()
    {
        Model = "claude-sonnet-5-6", Effort = "low", Fallback = "claude-sonnet-5-5", MaxTokens = 4000,
        InputPrice = 2, OutputPrice = 10, CacheReadPrice = 0.10m, CacheWritePrice = 2.50m,
    };

    public ModelChoice Clerk { get; init; } = new()
    {
        Model = "claude-haiku-5-5", Thinking = false, MaxTokens = 20,
        InputPrice = 0.10m, OutputPrice = 0.50m, CacheReadPrice = 0.01m, CacheWritePrice = 0.125m,
    };

    public ModelChoice Writer { get; init; } = new()
    {
        Model = "claude-opus-5-6", Effort = "medium", Fallback = "default", MaxTokens = 32000,
        InputPrice = 4, OutputPrice = 20, CacheReadPrice = 0.20m, CacheWritePrice = 5,
    };

    public ModelChoice Reviewer { get; init; } = new()
    {
        Model = "claude-opus-5-6", Effort = "medium", Fallback = "default", MaxTokens = 32000,
        InputPrice = 4, OutputPrice = 20, CacheReadPrice = 0.20m, CacheWritePrice = 5,
    };

    public ModelChoice Sleuth { get; init; } = new()
    {
        Model = "claude-sonnet-5-6", Effort = "low", Fallback = "default", MaxTokens = 6000,
        InputPrice = 2, OutputPrice = 10, CacheReadPrice = 0.10m, CacheWritePrice = 2.50m,
    };

    public ModelChoice For(ModelRole role) => role switch
    {
        ModelRole.Suspect => Suspect,
        ModelRole.Clerk => Clerk,
        ModelRole.Writer => Writer,
        ModelRole.Reviewer => Reviewer,
        ModelRole.Sleuth => Sleuth,
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };
}

public sealed class ModelChoice
{
    public string Model { get; set; } = "";
    /// <summary>low, medium, high, xhigh or max. Empty leaves it to the model.</summary>
    public string Effort { get; set; } = "";
    /// <summary>False switches thinking off, for models that allow it.</summary>
    public bool Thinking { get; set; } = true;
    /// <summary>Answers instead when the first model declines: a model name, or "default" to let Claude choose. Empty for none.</summary>
    public string Fallback { get; set; } = "";
    public int MaxTokens { get; set; } = 4000;
    public decimal InputPrice { get; set; }
    public decimal OutputPrice { get; set; }
    public decimal CacheReadPrice { get; set; }
    public decimal CacheWritePrice { get; set; }
}
