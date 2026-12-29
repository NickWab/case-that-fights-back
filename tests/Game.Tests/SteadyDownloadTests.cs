using System.Net;
using System.Net.Http.Headers;
using Game.Api;

namespace Game.Tests;

public sealed class SteadyDownloadTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("steady").FullName;
    private static readonly byte[] Whole = [.. Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7 + i / 251))];

    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>Sends at most a fixed amount, then breaks off, the way a bad connection does.</summary>
    private sealed class BadLine(int perTry, bool ranges = true) : HttpMessageHandler
    {
        public int Tries { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Tries++;
            var from = ranges ? (int)(request.Headers.Range?.Ranges.Single().From ?? 0) : 0;
            if (from >= Whole.Length)
            {
                var done = new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable) { Content = new ByteArrayContent([]) };
                done.Content.Headers.ContentRange = new(Whole.Length);
                return Task.FromResult(done);
            }
            var rest = Whole.Length - from;
            var response = new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK)
            {
                Content = new StreamContent(new MemoryStream(Whole, from, Math.Min(perTry, rest))),
            };
            response.Content.Headers.ContentLength = rest;
            if (from > 0) response.Content.Headers.ContentRange = new ContentRangeHeaderValue(from, Whole.Length - 1, Whole.Length);
            return Task.FromResult(response);
        }
    }

    private Task Fetch(BadLine line) =>
        new SteadyDownload(new(line), TimeSpan.Zero, TimeSpan.FromSeconds(10)).FetchAsync("http://voices.test/file", Target, (_, _) => { }, CancellationToken.None);

    private string Target => Path.Combine(folder, "file");

    [Fact]
    public async Task A_dropping_connection_is_picked_up_where_it_stopped()
    {
        var line = new BadLine(20_000);
        await Fetch(line);
        Assert.Equal(15, line.Tries);
        Assert.Equal(Whole, File.ReadAllBytes(Target));
        Assert.False(File.Exists(Target + ".part"));
    }

    [Theory, InlineData(100_000), InlineData(300_000)]
    public async Task A_restart_keeps_what_had_arrived(int had)
    {
        File.WriteAllBytes(Target + ".part", Whole[..had]);
        var line = new BadLine(int.MaxValue);
        await Fetch(line);
        Assert.Equal(1, line.Tries);
        Assert.Equal(Whole, File.ReadAllBytes(Target));
    }

    [Fact]
    public async Task A_server_that_starts_over_does_not_spoil_the_file()
    {
        File.WriteAllBytes(Target + ".part", Whole[..100_000]);
        await Fetch(new(int.MaxValue, ranges: false));
        Assert.Equal(Whole, File.ReadAllBytes(Target));
    }

    [Fact]
    public async Task A_dead_connection_is_given_up_on()
    {
        var line = new BadLine(0);
        await Assert.ThrowsAsync<IOException>(() => Fetch(line));
        Assert.Equal(8, line.Tries);
    }
}
