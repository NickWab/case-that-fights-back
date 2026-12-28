using System.Text.Json;
using Game.Core;
using Game.Core.Play;

namespace Game.Api;

/// <param name="CaseId">Which hand-written case to open.</param>
public sealed record StartRequest(string ActionId, string CaseId);
public sealed record MakeRequest(string ActionId, Scenery? Scenery = null);
public sealed record SearchRequest(string ActionId, string SpotId);
public sealed record NudgeRequest(string ActionId);
public sealed record InspectRequest(string ActionId, string EvidenceId, int Detail);

/// <summary>One line of a streamed reply: the view as the question lands, pieces of text, then the final view or an error.</summary>
public sealed record StreamLine(string? Text = null, PlayerView? View = null, string? Error = null);

public enum SuspectsBy { Script, Ai }
/// <summary>How this server is set up, as far as the player needs to know.</summary>
public sealed record About(SuspectsBy Suspects);

public static class Endpoints
{
    public static void MapGame(this WebApplication app)
    {
        var api = app.MapGroup("/api").AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            try
            {
                return await next(context);
            }
            catch (RuleException error)
            {
                return Problem(error.Message, error.Conflict ? 409 : 400);
            }
        });

        api.MapGet("/about", (About about) => about);

        api.MapGet("/voices", (IVoices voices) => voices.Status);

        // The words come from the phone, so this can only ever say what the player has already been shown.
        api.MapPost("/speech", async (SpeechRequest request, IVoices voices, HttpContext http) =>
        {
            if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > NaturalVoices.MaxText || request.Pace is not (>= 0.5 and <= 1.5)
                || !NaturalVoices.Knows(request.Voice)) throw new RuleException("That can't be read out.");
            return await voices.SpeakAsync(request, http.RequestAborted) is { } wav
                ? Results.Bytes(wav, "audio/wav")
                : Problem("There is no voice for that now.", 409);
        });

        api.MapGet("/cases", (GameStore store) => store.All.Select(PlayerViews.Summary));

        api.MapPost("/cases", async (StartRequest request, GameStore store) =>
        {
            CheckAction(request.ActionId);
            return PlayerViews.Summary(await store.StartAsync(request.ActionId, request.CaseId));
        });

        api.MapGet("/library", (Library library) => library.Covers);

        api.MapGet("/making", (CaseMaker maker) => maker.View);
        api.MapPost("/making", (MakeRequest request, CaseMaker maker) =>
        {
            CheckAction(request.ActionId);
            return maker.Start(request.ActionId, request.Scenery);
        });
        api.MapDelete("/making", (CaseMaker maker) => maker.Dismiss());

        api.MapGet("/cases/{id}", (string id, GameStore store) => With(store, id, game => View(game, game.Progress)));

        api.MapPost("/cases/{id}/search", (string id, SearchRequest request, GameStore store) =>
            Act(store, id, (game, progress) => game.Engine.Search(progress, request.ActionId, request.SpotId)));

        api.MapPost("/cases/{id}/inspect", (string id, InspectRequest request, GameStore store) =>
            Act(store, id, (game, progress) => game.Engine.Inspect(progress, request.ActionId, request.EvidenceId, request.Detail)));

        api.MapPost("/cases/{id}/nudge", (string id, NudgeRequest request, GameStore store) =>
            Act(store, id, (game, progress) => game.Engine.Nudge(progress, request.ActionId)));

        // Removing something that is already gone is fine, so a retry does no harm.
        api.MapDelete("/cases/{id}", async (string id, GameStore store) => { await store.RemoveAsync(id); return Results.NoContent(); });

        api.MapPut("/cases/{id}/board", (string id, Board board, GameStore store) => WithAsync(store, id, async game =>
        {
            await game.UpdateAsync(progress => { game.Engine.SaveBoard(progress, board); return true; });
            return Results.NoContent();
        }));

        api.MapGet("/cases/{id}/accusation", (string id, GameStore store) => With(store, id, game => Results.Ok(PlayerViews.Choices(game.File))));

        api.MapPost("/cases/{id}/accusation", (string id, Accusation accusation, GameStore store) => WithAsync(store, id, async game =>
        {
            var (progress, _) = await game.UpdateAsync(p => { game.Engine.Accuse(p, accusation); return true; });
            return View(game, progress);
        }));

        api.MapGet("/cases/{id}/reveal", (string id, GameStore store) => With(store, id, game =>
            Reveals.For(game.File, game.Progress) is { } reveal ? Results.Ok(reveal) : Problem("Make your accusation first.", 409)));

        api.MapPost("/cases/{id}/suspects/{suspectId}/turns", TurnAsync);

        api.MapFallback(() => Problem("There is nothing here.", 404));
    }

    private static void CheckAction(string id)
    {
        if (id.Length is < 8 or > 64) throw new RuleException("That action has no valid ID.");
    }

    private static Task<IResult> TurnAsync(string id, string suspectId, TurnRequest request, GameStore store, ISuspectActor actor, TurnRunner runner, HttpContext http) =>
        WithAsync(store, id, async game =>
        {
            if (!actor.CanPlay(game.File.Id)) throw new RuleException("The people in this case are played by AI. Start the game with your API key to question them.");
            // The question, and anything it unlocks, is saved before the suspect starts to speak.
            var (begun, _) = await game.UpdateAsync(progress => game.Engine.BeginTurn(progress, suspectId, request));

            var response = http.Response;
            response.ContentType = "application/x-ndjson; charset=utf-8";
            response.Headers["X-Accel-Buffering"] = "no";
            try
            {
                await Line(new(View: PlayerViews.For(game.Engine, begun)));
                await foreach (var text in runner.ListenAsync(game, suspectId, request.Id, http.RequestAborted)) await Line(new(Text: text));
                await Line(new(View: PlayerViews.For(game.Engine, game.Progress)));
            }
            catch (ReplyFailedException error)
            {
                await Line(new(Error: error.Message));
            }
            catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
            {
                // The phone has gone. The reply carries on without it.
            }
            return Results.Empty;

            async Task Line(StreamLine line)
            {
                await response.WriteAsync(JsonSerializer.Serialize(line, ApiJson.Lines) + "\n", http.RequestAborted);
                await response.Body.FlushAsync(http.RequestAborted);
            }
        });

    private static Task<IResult> Act(GameStore store, string id, Func<GameSession, Progress, ActionResult> act) => WithAsync(store, id, async game =>
    {
        var (progress, result) = await game.UpdateAsync(p => act(game, p));
        return Results.Ok(new ActionResponse(result, PlayerViews.For(game.Engine, progress)));
    });

    private static IResult View(GameSession game, Progress progress) => Results.Ok(PlayerViews.For(game.Engine, progress));

    private static IResult With(GameStore store, string id, Func<GameSession, IResult> use) =>
        store.Find(id) is { } game ? use(game) : Problem("That case isn't here.", 404);

    private static async Task<IResult> WithAsync(GameStore store, string id, Func<GameSession, Task<IResult>> use) =>
        store.Find(id) is { } game ? await use(game) : Problem("That case isn't here.", 404);

    private static IResult Problem(string message, int status) => Results.Json(new { error = message }, statusCode: status);
}

public static class ApiJson
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.DefaultIgnoreCondition = CaseJson.Options.DefaultIgnoreCondition;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        foreach (var converter in CaseJson.Options.Converters) options.Converters.Add(converter);
    }

    public static JsonSerializerOptions Lines { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Configure(options);
        return options;
    }
}
