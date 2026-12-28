using System.Runtime.CompilerServices;
using Game.AI;

namespace Game.Tests;

/// <summary>Stands in for Claude. It remembers every request and says whatever the test tells it to.</summary>
internal sealed class FakeModel(Func<ChatRequest, string> suspect, Func<ChatRequest, string>? clerk = null) : IChatModel
{
    private readonly Lock gate = new();
    private readonly List<ChatRequest> requests = [];

    public List<ChatRequest> To(ModelRole role) { lock (gate) return [.. requests.Where(r => r.Role == role)]; }

    public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancel)
    {
        lock (gate) requests.Add(request);
        await Task.Yield();
        var text = request.Role == ModelRole.Suspect ? suspect(request) : clerk?.Invoke(request) ?? "FINE";
        // Small pieces, so words and secrets arrive cut in half as they do in real life.
        foreach (var piece in text.Chunk(5)) { cancel.ThrowIfCancellationRequested(); yield return new string(piece); }
    }
}
