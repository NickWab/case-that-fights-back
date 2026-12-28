using System.Runtime.CompilerServices;
using System.Text.Json;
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

    // Writing a case takes minutes of thought. A suspect who takes one minute has gone wrong.
    private readonly AnthropicClient quick = Client(apiKey, http, TimeSpan.FromMinutes(1)), slow = Client(apiKey, http, TimeSpan.FromMinutes(15));

    private static AnthropicClient Client(string apiKey, HttpClient? http, TimeSpan patience) => http is null
        ? new() { ApiKey = apiKey, Timeout = patience, HttpClient = new() { Timeout = Timeout.InfiniteTimeSpan } }
        : new() { ApiKey = apiKey, Timeout = patience, HttpClient = http, MaxRetries = 0 };

    public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken cancel)
    {
        var whole = new BetaMessageContentAggregator();
        var client = request.Role is ModelRole.Writer or ModelRole.Reviewer ? slow : quick;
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
        // Half an answer is no use when it was meant to be JSON. A suspect cut short has still said something.
        if (request.Schema is not null && message.StopReason != "end_turn") throw new ModelOutputException();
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
        var output = new BetaOutputConfig();
        if (choice.Effort.Length > 0) output = output with { Effort = choice.Effort };
        if (request.Schema is { } schema)
            output = output with { Format = new BetaJsonOutputFormat { Schema = schema.ToDictionary(p => p.Key, p => JsonSerializer.SerializeToElement(p.Value)) } };
        if (choice.Effort.Length > 0 || request.Schema is not null) parameters = parameters with { OutputConfig = output };
        if (!choice.Thinking) parameters = parameters with { Thinking = new BetaThinkingConfigDisabled() };
        if (choice.Fallback == "default") parameters = parameters with { Betas = [FallbackBeta], Fallbacks = new Default() };
        else if (choice.Fallback.Length > 0) parameters = parameters with { Betas = [FallbackBeta], Fallbacks = new([new(choice.Fallback)]) };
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
