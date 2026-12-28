namespace Game.AI;

/// <summary>Each job can use a different model. See appsettings.json.</summary>
public enum ModelRole
{
    /// <summary>Speaks for a suspect.</summary>
    Suspect,
    /// <summary>Reads each sentence before the player does.</summary>
    Clerk,
}

public enum Speaker
{
    /// <summary>The player.</summary>
    Detective,
    /// <summary>The game itself. Sent on a channel that nothing the player types can reach.</summary>
    Director,
    Suspect,
}

public sealed record ChatMessage(Speaker From, string Text);
public sealed record ChatRequest(ModelRole Role, string Instructions, IReadOnlyList<ChatMessage> Messages);

/// <summary>A language model. The real one is <see cref="ClaudeModel"/>; tests use a fake.</summary>
public interface IChatModel
{
    IAsyncEnumerable<string> StreamAsync(ChatRequest request, CancellationToken cancel);
}

/// <summary>The model declined to answer.</summary>
public sealed class ModelRefusedException() : Exception("The model declined.");
