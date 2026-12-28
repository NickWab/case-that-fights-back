using Game.Api;
using Game.Core.Play;

if (args is ["validate", var path]) return ValidateCommand.Run(path);

var builder = WebApplication.CreateBuilder(args);
var settings = builder.Configuration;
var port = settings.GetValue("Port", 5080);
var cases = settings["Cases"] ?? "cases";

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.ListenAnyIP(port);
    kestrel.Limits.MaxRequestBodySize = 256 * 1024;
    kestrel.AddServerHeader = false;
});
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(json => ApiJson.Configure(json.SerializerOptions));
builder.Services.AddSingleton(services =>
    new GameStore(settings["Data"] ?? "data", cases, services.GetRequiredService<ILogger<GameStore>>()));
builder.Services.AddSingleton<ISuspectActor>(_ => new ScriptedActor(
    Script.Read(File.ReadAllText(Path.Combine(cases, "sample", Script.FileName))),
    TimeSpan.FromMilliseconds(settings.GetValue("WordDelayMs", 45))));
builder.Services.AddSingleton<TurnRunner>();

var app = builder.Build();
app.Services.GetRequiredService<GameStore>();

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
if (!app.Environment.IsEnvironment("Testing")) app.Lifetime.ApplicationStarted.Register(() => PhoneAddress.Print(port));
app.Run();
return 0;

/// <summary>Visible to the tests.</summary>
public partial class Program;
