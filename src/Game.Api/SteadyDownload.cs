using System.Net;
using System.Net.Http.Headers;

namespace Game.Api;

/// <summary>Fetches a large file over a connection that may drop. It carries on from what it already has, even after a restart.</summary>
public sealed class SteadyDownload(HttpClient http, TimeSpan pause, TimeSpan patience)
{
    /// <summary>How many times in a row it may get nothing at all before it gives up.</summary>
    private const int MaxEmptyTries = 8;

    /// <param name="target">Where the finished file goes. Until then, what has arrived is kept beside it.</param>
    public async Task FetchAsync(string source, string target, Action<long, long?> progress, CancellationToken cancel)
    {
        if (File.Exists(target)) return;
        var partial = target + ".part";
        for (var empty = 0; ;)
        {
            var before = Size(partial);
            try
            {
                if (await ContinueAsync(source, partial, progress, cancel)) break;
            }
            catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException && !cancel.IsCancellationRequested)
            {
                empty = Size(partial) > before ? 0 : empty + 1;
                if (empty >= MaxEmptyTries) throw;
                await Task.Delay(pause, cancel);
            }
        }
        File.Move(partial, target);
    }

    /// <summary>True when the file is complete.</summary>
    private async Task<bool> ContinueAsync(string source, string partial, Action<long, long?> progress, CancellationToken cancel)
    {
        // A connection that goes quiet counts as dropped.
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        waiting.CancelAfter(patience);

        var have = Size(partial);
        using var request = new HttpRequestMessage(HttpMethod.Get, source);
        if (have > 0) request.Headers.Range = new RangeHeaderValue(have, null);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, waiting.Token);
        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            if (response.Content.Headers.ContentRange?.Length == have) return true;
            File.Delete(partial);
            throw new IOException("What had arrived did not fit the file.");
        }
        response.EnsureSuccessStatusCode();
        // A server that ignores the question sends everything again.
        var continues = response.StatusCode == HttpStatusCode.PartialContent && response.Content.Headers.ContentRange?.From == have;
        if (!continues) have = 0;
        var total = have + response.Content.Headers.ContentLength;

        await using var arriving = await response.Content.ReadAsStreamAsync(waiting.Token);
        await using var file = new FileStream(partial, continues ? FileMode.Append : FileMode.Create);
        var buffer = new byte[81920];
        while (true)
        {
            waiting.CancelAfter(patience);
            var read = await arriving.ReadAsync(buffer, waiting.Token);
            if (read == 0) break;
            await file.WriteAsync(buffer.AsMemory(0, read), waiting.Token);
            progress(have += read, total);
        }
        if (total is not null && have != total) throw new IOException("The connection dropped.");
        return true;
    }

    private static long Size(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;
}
