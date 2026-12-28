using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Helpers;
using Anthropic.Models.Beta.Messages;
using Game.Core.Play;

namespace Game.AI;

/// <summary>Talks to the Claude API.</summary>
public sealed class ClaudeModel(ModelSettings settings, CostMeter costs, string apiKey, HttpClient? http = null) : IChatModel
{
    public const string KeyVariable = "ANTHROPIC_API_KEY";

    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private readonly AnthropicClient client = http is null
        ? new() { ApiKey = apiKey, Timeout = TimeSpan.FromSeconds(60) }
        : new() { ApiKey = apiKey, Timeout = TimeSpan.FromSeconds(60), HttpClient = http, MaxRetries = 0 };

    public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancel)
    {
        var whole = new BetaMessageContentAggregator();
        await using var events = client.Beta.Messages.CreateStreaming(Parameters(request), cancel).CollectAsync(whole)
            .GetAsyncEnumerator(cancel);
        while (true)
        {
            try
            {
                if (!await events.MoveNextAsync()) break;
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancel.IsCancellationRequested)
            {
                throw Explain(error);
            }
            if (events.Current.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var text)) yield return text.Text;
        }

        var message = whole.Message();
        costs.Add(request.Role, new(message.Usage.InputTokens, message.Usage.CacheReadInputTokens ?? 0,
            message.Usage.CacheCreationInputTokens ?? 0, message.Usage.OutputTokens));
        if (message.StopReason == "refusal") throw new ModelRefusedException();
    }

    private MessageCreateParams Parameters(ChatRequest request)
    {
        var choice = settings.For(request.Role);
        var parameters = new MessageCreateParams
        {
            Model = choice.Model,
            MaxTokens = choice.MaxTokens,
            System = request.Instructions,
            Messages = [.. request.Messages.Select(ToParam)],
            // The conversation only ever grows at the end, so each question reuses what the last one sent.
            CacheControl = new BetaCacheControlEphemeral(),
        };
        if (choice.Effort.Length > 0) parameters = parameters with { OutputConfig = new BetaOutputConfig { Effort = choice.Effort } };
        if (!choice.Thinking) parameters = parameters with { Thinking = new BetaThinkingConfigDisabled() };
        if (choice.Fallback.Length > 0) parameters = parameters with { Betas = [FallbackBeta], Fallbacks = new([new(choice.Fallback)]) };
        return parameters;
    }

    private static BetaMessageParam ToParam(ChatMessage message) => message.From switch
    {
        Speaker.Detective => new BetaUserMessageParam { Content = message.Text },
        Speaker.Director => new BetaSystemMessageParam { Content = message.Text },
        _ => new BetaAssistantMessageParam { Content = message.Text },
    };

    /// <summary>Turns a failure into advice for the player. The original message is dropped, since it could quote the request.</summary>
    private static SuspectUnavailableException Explain(Exception error) => new(error switch
    {
        AnthropicUnauthorizedException or AnthropicForbiddenException =>
            $"Claude did not accept the server's API key. Check {KeyVariable}, then restart the game.",
        AnthropicRateLimitException => "Claude is busy with too many requests. Wait a moment, then try again.",
        AnthropicApiException when error.Message.Contains("credit balance", StringComparison.OrdinalIgnoreCase) =>
            "The Claude account has run out of credit. Add some in the Claude Console, then try again.",
        AnthropicNotFoundException or AnthropicBadRequestException =>
            "Claude rejected the request. Check the model names in appsettings.json.",
        _ => "The server could not reach Claude. Check its internet connection, then try again.",
    });
}
