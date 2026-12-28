using Game.AI;
using Game.Api;
using Game.Core.Play;

if (args is ["validate", var path]) return ValidateCommand.Run(path);

if (args is ["interview-check", ..]) return await InterviewCheck.RunAsync(args[1..]);

if (args is ["fairness-test", ..]) return await FairnessTest.RunAsync(args[1..]);

var builder = WebApplication.CreateBuilder(args);
var settings = builder.Configuration;
var port = settings.GetValue("Port", 5080);
var data = settings["Data"] ?? "data";
var library = new Library(settings["Cases"] ?? "cases");

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.ListenAnyIP(port);
    kestrel.Limits.MaxRequestBodySize = 256 * 1024;
    kestrel.AddServerHeader = false;
});
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(json => ApiJson.Configure(json.SerializerOptions));
builder.Services.AddSingleton(services =>
    new GameStore(data, library, services.GetRequiredService<ILogger<GameStore>>()));

// With an API key the suspects are played by AI, and without one they follow a script.
var key = Environment.GetEnvironmentVariable(ClaudeModel.KeyVariable);
var mode = settings["Suspects"] ?? "auto";
if (mode == "ai" && string.IsNullOrWhiteSpace(key))
{
    Console.Error.WriteLine($"AI suspects need an API key. Set {ClaudeModel.KeyVariable}, or start with --Suspects scripted.");
    return 1;
}
var about = new About(mode == "ai" || (mode == "auto" && !string.IsNullOrWhiteSpace(key)) ? SuspectsBy.Ai : SuspectsBy.Script);
var models = settings.GetSection("Models").Get<ModelSettings>() ?? new ModelSettings();
builder.Services.AddSingleton(about);
builder.Services.AddSingleton(new CostMeter(models));
if (about.Suspects == SuspectsBy.Ai)
    builder.Services.AddSingleton(new WritingModel(models, settings.GetValue("MaxCaseCost", 4m), meter => new ClaudeModel(models, meter, key!)));
builder.Services.AddSingleton(library);
builder.Services.AddSingleton(services => new CaseMaker(data, services.GetRequiredService<GameStore>(), services.GetService<WritingModel>(),
    services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping, services.GetRequiredService<ILogger<CaseMaker>>()));
builder.Services.AddSingleton<ISuspectActor>(services =>
{
    var delay = settings.GetValue<double?>("WordDelayMs");
    if (about.Suspects == SuspectsBy.Script)
        return new ScriptedActor(library.Scripts, TimeSpan.FromMilliseconds(delay ?? 45));
    var log = services.GetRequiredService<ILogger<AiActor>>();
    return new AiActor(new ClaudeModel(models, services.GetRequiredService<CostMeter>(), key!), TimeSpan.FromMilliseconds(delay ?? 25),
        finding =>
        {
            if (finding == Finding.Unchecked) log.LogWarning("The clerk could not be asked, so a line passed on the fixed rules alone.");
            else log.LogInformation("A line was held back ({Finding}).", finding);
        });
});
builder.Services.AddSingleton<TurnRunner>();
if (settings.GetValue("NaturalVoices", true) && !builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddSingleton<IVoices>(services => new NaturalVoices(data, new HttpClient { Timeout = Timeout.InfiniteTimeSpan },
        services.GetRequiredService<ILogger<NaturalVoices>>(), services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping));
else
    builder.Services.AddSingleton<IVoices, NoVoices>();

var app = builder.Build();
app.Services.GetRequiredService<GameStore>();
app.Services.GetRequiredService<CaseMaker>();
app.Services.GetRequiredService<IVoices>();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; font-src 'self' data:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // Built files have hashed names and never change. The page itself is always checked.
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
        file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
});
app.MapGame();
app.MapFallbackToFile("index.html");
if (!app.Environment.IsEnvironment("Testing")) app.Lifetime.ApplicationStarted.Register(() => PhoneAddress.Print(port, about));
using var awake = KeepAwake.Start();
app.Run();
return 0;

/// <summary>Visible to the tests.</summary>
public partial class Program;
