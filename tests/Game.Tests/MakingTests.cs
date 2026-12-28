using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Game.AI;
using Game.AI.Writing;
using Game.Core;

namespace Game.Tests;

/// <summary>New cases as the phone sees them being made.</summary>
public partial class ApiTests
{
    private static async Task<JsonNode> MakeAsync(HttpClient client, string? actionId = null, string? scenery = null)
    {
        var started = await client.PostAsJsonAsync("/api/making", new { actionId = actionId ?? NewId(), scenery });
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        for (var i = 0; i < 400; i++)
        {
            var state = (await client.GetFromJsonAsync<JsonNode>("/api/making"))!;
            if (state["state"]!.GetValue<string>() != "working") return state;
            await Task.Delay(25);
        }
        throw new TimeoutException("The case was never finished.");
    }

    [Fact]
    public async Task A_new_case_can_be_made_and_played_to_the_end_without_leaking()
    {
        var writer = new StubWriter();
        await using var server = new TestServer(writer: writer, actor: new AiActor(writer, TimeSpan.Zero));
        var client = server.CreateClient();
        var idle = (await client.GetFromJsonAsync<JsonNode>("/api/making"))!;
        Assert.True(idle["available"]!.GetValue<bool>());
        Assert.Equal("idle", idle["state"]!.GetValue<string>());

        var made = await MakeAsync(client, scenery: "abbey");
        Assert.Equal("ready", made["state"]!.GetValue<string>());
        var game = made["caseId"]!.GetValue<string>();
        var truth = Path.Combine(server.DataFolder, "cases", game, CaseJson.TruthFileName);
        var before = await System.IO.File.ReadAllTextAsync(truth);
        await PlayThroughAsync(server, client, game, CaseJson.Read(before));
        // Nothing said or done in play changes the truth.
        Assert.Equal(before, await System.IO.File.ReadAllTextAsync(truth));
        Assert.Equal("abbey", (await client.GetFromJsonAsync<JsonNode>($"/api/cases/{game}"))!["scenery"]!.GetValue<string>());
    }

    [Fact]
    public async Task Asking_twice_makes_one_case()
    {
        var writer = new StubWriter();
        await using var server = new TestServer(writer: writer);
        var client = server.CreateClient();
        var action = NewId();
        await Task.WhenAll(MakeAsync(client, action), MakeAsync(client, action));
        await MakeAsync(client, action);
        Assert.Single((await client.GetFromJsonAsync<JsonArray>("/api/cases"))!);
        Assert.Equal(1, writer.Asked(WritingStep.Truth));
    }

    private sealed class Stuck : IChatModel
    {
        public readonly TaskCompletionSource Stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async IAsyncEnumerable<string> StreamAsync(ChatRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancel)
        {
            try { await Task.Delay(Timeout.Infinite, cancel); }
            finally { Stopped.TrySetResult(); }
            yield break;
        }
    }

    [Fact]
    public async Task Making_a_case_can_be_stopped_and_a_restart_says_what_happened()
    {
        var stuck = new Stuck();
        string folder;
        await using (var server = new TestServer(writer: stuck))
        {
            folder = server.DataFolder;
            var client = server.CreateClient();
            await client.PostAsJsonAsync("/api/making", new { actionId = NewId() });
            var gone = await client.DeleteAsync("/api/making");
            Assert.Equal("idle", (await gone.Content.ReadFromJsonAsync<JsonNode>())!["state"]!.GetValue<string>());
            // It may be stopped before it reaches the model at all.
            await Task.WhenAny(stuck.Stopped.Task, Task.Delay(500));
            Assert.Equal("idle", (await client.GetFromJsonAsync<JsonNode>("/api/making"))!["state"]!.GetValue<string>());
            await client.PostAsJsonAsync("/api/making", new { actionId = NewId() });
        }
        await using var second = new TestServer(folder, writer: stuck);
        var later = second.CreateClient();
        var state = (await later.GetFromJsonAsync<JsonNode>("/api/making"))!;
        Assert.Equal("failed", state["state"]!.GetValue<string>());
        Assert.Contains("closed", state["problem"]!.GetValue<string>());
    }

    private sealed class Broken : IChatModel
    {
        public IAsyncEnumerable<string> StreamAsync(ChatRequest request, CancellationToken cancel) => throw new InvalidOperationException("SECRET");
    }

    [Fact]
    public async Task A_failure_is_explained_without_quoting_anything()
    {
        await using var server = new TestServer(writer: new Broken());
        var state = await MakeAsync(server.CreateClient());
        Assert.Equal("failed", state["state"]!.GetValue<string>());
        Assert.DoesNotContain("SECRET", state.ToJsonString());
    }

    [Fact]
    public async Task Without_a_key_there_are_no_new_cases_and_their_people_say_why()
    {
        string folder, game;
        await using (var server = new TestServer(writer: new StubWriter()))
        {
            folder = server.DataFolder;
            game = (await MakeAsync(server.CreateClient()))["caseId"]!.GetValue<string>();
        }
        await using var scripted = new TestServer(folder);
        var client = scripted.CreateClient();
        Assert.False((await client.GetFromJsonAsync<JsonNode>("/api/making"))!["available"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/making", new { actionId = NewId() })).StatusCode);
        var answer = await AskAsync(client, game, "s1", NewId());
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("API key", await answer.Content.ReadAsStringAsync());
        Assert.Empty(await TurnsAsync(client, game, "s1"));
    }

    [Fact]
    public async Task The_library_shows_covers_only()
    {
        await using var server = new TestServer();
        var covers = (await server.CreateClient().GetFromJsonAsync<JsonArray>("/api/library"))!;
        Assert.Equal(Sample.Library.Covers.Count, covers.Count);
        Assert.All(covers, c => Assert.Equal(["id", "title", "note"], c!.AsObject().Select(p => p.Key)));
    }
}
