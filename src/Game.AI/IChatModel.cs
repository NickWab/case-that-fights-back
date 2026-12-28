using System.Text.Json.Nodes;

namespace Game.AI;

/// <summary>Each job can use a different model. See appsettings.json.</summary>
public enum ModelRole
{
    /// <summary>Speaks for a suspect.</summary>
    Suspect,
    /// <summary>Reads each sentence before the player does.</summary>
    Clerk,
    /// <summary>Writes new cases.</summary>
    Writer,
    /// <summary>Reads a new case for plot holes before anyone plays it.</summary>
    Reviewer,
    /// <summary>Plays cases to see whether they are fair.</summary>
    Sleuth,
}

public enum Speaker
{
    /// <summary>The player. When a case is being written, this is the game asking for the next part.</summary>
    Detective,
    /// <summary>The game itself. Sent on a channel that nothing the player types can reach.</summary>
    Director,
    Suspect,
}

public sealed record ChatMessage(Speaker From, string Text);
/// <param name="Schema">When given, the answer is JSON of this shape.</param>
public sealed record ChatRequest(ModelRole Role, string Instructions, IReadOnlyList<ChatMessage> Messages, JsonObject? Schema = null);

/// <summary>A language model. The real one is <see cref="ClaudeModel"/>; tests use a fake.</summary>
public interface IChatModel
{
    IAsyncEnumerable<string> StreamAsync(ChatRequest request, CancellationToken cancel);
}

/// <summary>The model declined to answer.</summary>
public sealed class ModelRefusedException() : Exception("The model declined.");

/// <summary>The answer broke off, or did not have the shape that was asked for. Asking again can help.</summary>
public sealed class ModelOutputException() : Exception("The model's answer was not usable.");
