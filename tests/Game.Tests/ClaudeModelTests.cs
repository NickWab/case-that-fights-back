using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Game.AI;
using Game.Core.Play;
using Microsoft.Extensions.Configuration;

namespace Game.Tests;

/// <summary>The real client, talking to a pretend network.</summary>
public class ClaudeModelTests
{
    private const string Key = "sk-test-not-a-real-key";
    private static readonly ModelSettings Settings = new();

    private static readonly ChatRequest Question = new(ModelRole.Suspect, "You are a character.",
        [new(Speaker.Detective, "First."), new(Speaker.Suspect, "Hm."), new(Speaker.Detective, "Second."), new(Speaker.Director, "Note.")]);

    private sealed class PretendNetwork(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request;
        public string Sent = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Request = request;
            Sent = await request.Content!.ReadAsStringAsync(cancel);
            return new(status) { Content = new StringContent(body, Encoding.UTF8, status == HttpStatusCode.OK ? "text/event-stream" : "application/json") };
        }
    }

    private static string Stream(string stopReason, params string[] pieces)
    {
        var events = new List<object>
        {
            new { type = "message_start", message = new { id = "msg_1", type = "message", role = "assistant", model = "m", content = Array.Empty<object>(), stop_reason = (string?)null, stop_sequence = (string?)null, usage = new { input_tokens = 1000, cache_read_input_tokens = 10000, cache_creation_input_tokens = 2000, output_tokens = 1 } } },
            new { type = "content_block_start", index = 0, content_block = new { type = "text", text = "" } },
        };
        events.AddRange(pieces.Select(p => new { type = "content_block_delta", index = 0, delta = new { type = "text_delta", text = p } }));
        events.Add(new { type = "content_block_stop", index = 0 });
        events.Add(new { type = "message_delta", delta = new { stop_reason = stopReason, stop_sequence = (string?)null }, usage = new { output_tokens = 100 } });
        events.Add(new { type = "message_stop" });
        return string.Concat(events.Select(e => { var json = JsonSerializer.Serialize(e); return $"event: {JsonNode.Parse(json)!["type"]}\ndata: {json}\n\n"; }));
    }

    private static async Task<string> RunAsync(PretendNetwork network, CostMeter? costs = null, ChatRequest? request = null)
    {
        var text = "";
        var model = new ClaudeModel(Settings, costs ?? new(Settings), Key, new HttpClient(network));
        await foreach (var piece in model.StreamAsync(request ?? Question, CancellationToken.None)) text += piece;
        return text;
    }

    [Fact]
    public async Task Each_speaker_gets_their_own_role_and_the_key_stays_in_its_header()
    {
        var network = new PretendNetwork(HttpStatusCode.OK, Stream("end_turn", "Good ", "evening."));
        Assert.Equal("Good evening.", await RunAsync(network));

        var body = JsonNode.Parse(network.Sent)!;
        Assert.Equal(["user", "assistant", "user", "system"], body["messages"]!.AsArray().Select(m => m!["role"]!.GetValue<string>()));
        Assert.Equal("You are a character.", body["system"]!.GetValue<string>());
        Assert.Equal(Settings.Suspect.Model, body["model"]!.GetValue<string>());
        Assert.Equal("low", body["output_config"]!["effort"]!.GetValue<string>());
        Assert.Equal(Settings.Suspect.Fallback, body["fallbacks"]![0]!["model"]!.GetValue<string>());
        Assert.NotNull(body["cache_control"]);
        Assert.Equal($"Bearer {Key}", network.Request!.Headers.Authorization!.ToString());
        Assert.DoesNotContain(network.Request.Headers.Where(h => h.Key != "Authorization"), h => h.Value.Any(v => v.Contains(Key)));
        Assert.DoesNotContain(Key, network.Sent);
        Assert.DoesNotContain(Key, network.Request.RequestUri!.ToString());
    }

    [Fact]
    public async Task The_clerk_uses_its_own_model_without_thinking()
    {
        var network = new PretendNetwork(HttpStatusCode.OK, Stream("end_turn", "FINE"));
        await RunAsync(network, request: new(ModelRole.Clerk, "Check.", [new(Speaker.Detective, "{}")]));
        var body = JsonNode.Parse(network.Sent)!;
        Assert.Equal(Settings.Clerk.Model, body["model"]!.GetValue<string>());
        Assert.Equal("disabled", body["thinking"]!["type"]!.GetValue<string>());
        Assert.Null(body["fallbacks"]);
    }

    [Fact]
    public async Task The_writer_is_held_to_a_shape()
    {
        var request = new ChatRequest(ModelRole.Writer, "Write.", [new(Speaker.Detective, "Go.")],
            JsonNode.Parse("""{"type":"object","properties":{"title":{"type":"string"}},"required":["title"],"additionalProperties":false}""")!.AsObject());
        var network = new PretendNetwork(HttpStatusCode.OK, Stream("end_turn", "{}"));
        await RunAsync(network, request: request);
        var body = JsonNode.Parse(network.Sent)!;
        Assert.Equal("json_schema", body["output_config"]!["format"]!["type"]!.GetValue<string>());
        Assert.True(JsonNode.DeepEquals(request.Schema, body["output_config"]!["format"]!["schema"]));
        Assert.Equal("medium", body["output_config"]!["effort"]!.GetValue<string>());
        Assert.Equal("default", body["fallbacks"]!.GetValue<string>());

        foreach (var reason in new[] { "max_tokens", "schema_enforcement_failed" })
            await Assert.ThrowsAsync<ModelOutputException>(() => RunAsync(new(HttpStatusCode.OK, Stream(reason, "{")), request: request));
    }

    [Fact]
    public async Task Costs_add_up_from_the_reported_usage()
    {
        var costs = new CostMeter(Settings);
        await RunAsync(new(HttpStatusCode.OK, Stream("end_turn", "Yes.")), costs);
        Assert.Equal((1000 * 2m + 10000 * 0.10m + 2000 * 2.50m + 100 * 10m) / 1_000_000m, costs.Dollars);
    }

    [Fact]
    public async Task A_refusal_is_told_apart_from_an_answer() =>
        await Assert.ThrowsAsync<ModelRefusedException>(() => RunAsync(new(HttpStatusCode.OK, Stream("refusal", "I"))));

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "API key")]
    [InlineData(HttpStatusCode.TooManyRequests, "busy")]
    [InlineData(HttpStatusCode.NotFound, "appsettings.json")]
    [InlineData(HttpStatusCode.InternalServerError, "could not reach")]
    public async Task Failures_give_advice_and_never_repeat_the_key_or_the_request(HttpStatusCode status, string advice)
    {
        var body = JsonSerializer.Serialize(new { type = "error", error = new { type = "some_error", message = $"PRIVATE {Key} You are a character." } });
        var error = await Assert.ThrowsAsync<SuspectUnavailableException>(() => RunAsync(new(status, body)));
        Assert.Contains(advice, error.Message);
        Assert.DoesNotContain(Key, error.ToString());
        Assert.DoesNotContain("PRIVATE", error.ToString());
        Assert.DoesNotContain("character", error.ToString());
    }

    [Fact]
    public async Task Running_out_of_credit_says_so()
    {
        var body = """{"type":"error","error":{"type":"invalid_request_error","message":"Your credit balance is too low to access the Anthropic API."}}""";
        var error = await Assert.ThrowsAsync<SuspectUnavailableException>(() => RunAsync(new(HttpStatusCode.BadRequest, body)));
        Assert.Contains("run out of credit", error.Message);
    }

    [Fact]
    public void The_settings_file_matches_the_built_in_settings()
    {
        var read = new ConfigurationBuilder().AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.example.json")).Build()
            .GetSection("Models").Get<ModelSettings>();
        // Comparing numbers, not text: 2 and 2.00 are the same price.
        Assert.True(JsonNode.DeepEquals(Plain(Settings), Plain(read!)), "appsettings.json and ModelSettings.cs differ.");
        static JsonNode Plain(ModelSettings settings) => JsonSerializer.SerializeToNode(new[] { settings.Suspect, settings.Clerk, settings.Writer, settings.Reviewer, settings.Sleuth }
            .Select(c => new { c.Model, c.Effort, c.Thinking, c.Fallback, c.MaxTokens, Prices = new[] { (double)c.InputPrice, (double)c.OutputPrice, (double)c.CacheReadPrice, (double)c.CacheWritePrice } }))!;
    }
}
