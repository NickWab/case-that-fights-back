using System.Buffers.Binary;
using System.Formats.Tar;
using ICSharpCode.SharpZipLib.BZip2;
using SherpaOnnx;

namespace Game.Api;

public enum VoiceState { Off, Downloading, Starting, Ready, Failed }

/// <summary>Whether this computer can speak for the characters, and how far the one-time download has got.</summary>
public sealed record VoiceStatus(VoiceState State, int Percent = 0);

public sealed record SpeechRequest(string Voice, double Pace, string Text);

/// <summary>Turns text into speech. Tests use a stand-in, because the real one needs a large download.</summary>
public interface IVoices
{
    VoiceStatus Status { get; }

    /// <summary>A WAV recording, or null when there is no voice to be had.</summary>
    Task<byte[]?> SpeakAsync(SpeechRequest request, CancellationToken cancel);
}

public sealed class NoVoices : IVoices
{
    public VoiceStatus Status { get; } = new(VoiceState.Off);
    public Task<byte[]?> SpeakAsync(SpeechRequest request, CancellationToken cancel) => Task.FromResult<byte[]?>(null);
}

/// <summary>
/// Kokoro, an open voice model that runs on this computer. Nothing that is said leaves the house, and it costs nothing.
/// The model is fetched once, in the background; until then, and if anything goes wrong, the phone uses its own voices.
/// </summary>
public sealed class NaturalVoices : IVoices, IDisposable
{
    public const int MaxText = 600;

    private const string Source = "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/kokoro-multi-lang-v1_0.tar.bz2";
    private const long SourceSize = 349_894_751;
    private static readonly string[] Needed = ["model.onnx", "voices.bin", "tokens.txt", "lexicon-gb-en.txt", "espeak-ng-data/phontab"];

    /// <summary>The voices the game casts from, with their numbers in the model.</summary>
    private static readonly Dictionary<string, int> Numbers = new()
    {
        ["alice"] = 20, ["emma"] = 21, ["isabella"] = 22, ["lily"] = 23,
        ["daniel"] = 24, ["fable"] = 25, ["george"] = 26, ["lewis"] = 27, ["michael"] = 16,
    };

    private readonly string folder;
    private readonly ILogger log;
    private readonly HttpClient http;
    private readonly CancellationToken stopping;
    private readonly SemaphoreSlim oneAtATime = new(1, 1);
    private readonly SpeechCache cache = new(40_000_000);
    private OfflineTts? model;
    private volatile VoiceStatus status = new(VoiceState.Starting);

    public NaturalVoices(string dataFolder, HttpClient http, ILogger<NaturalVoices> log, CancellationToken stopping)
    {
        folder = Path.GetFullPath(Path.Combine(dataFolder, "voices"));
        (this.http, this.log, this.stopping) = (http, log, stopping);
        _ = Task.Run(PrepareAsync, CancellationToken.None);
    }

    public VoiceStatus Status => status;

    public static bool Knows(string voice) => Numbers.ContainsKey(voice);

    public async Task<byte[]?> SpeakAsync(SpeechRequest request, CancellationToken cancel)
    {
        if (status.State != VoiceState.Ready) return null;
        if (cache.Find(request) is { } heard) return heard;

        await oneAtATime.WaitAsync(cancel);
        try
        {
            // The phone may have asked twice while the first was being made.
            if (cache.Find(request) is { } made) return made;
            var sound = await Task.Run(() => model!.Generate(request.Text, (float)request.Pace, Numbers[request.Voice]), CancellationToken.None);
            var wav = Wav(sound.Samples, sound.SampleRate);
            cache.Keep(request, wav);
            return wav;
        }
        catch (Exception error)
        {
            log.LogWarning("A line could not be spoken ({Problem}).", error.GetType().Name);
            return null;
        }
        finally
        {
            oneAtATime.Release();
        }
    }

    private async Task PrepareAsync()
    {
        try
        {
            if (!Complete(folder)) await DownloadAsync();
            status = new(VoiceState.Starting);
            model = Load();
            // The first sentence is always the slowest, so it is said to an empty room.
            model.Generate("Good evening.", 1, Numbers["george"]);
            status = new(VoiceState.Ready);
            log.LogInformation("Natural voices are ready.");
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
        catch (Exception error)
        {
            status = new(VoiceState.Failed);
            log.LogWarning("Natural voices are not available ({Problem}), so the phone will use its own. Restart the game to try again.", error.GetType().Name);
        }
    }

    // The library ends the whole program when a file is missing, so nothing is loaded unless all of it is there.
    private static bool Complete(string folder) => Needed.All(f => File.Exists(Path.Combine(folder, f)));

    private async Task DownloadAsync()
    {
        status = new(VoiceState.Downloading);
        log.LogInformation("Fetching natural voices, once only ({Megabytes} MB). You can play meanwhile.", SourceSize / 1_000_000);
        var parent = Path.GetDirectoryName(folder)!;
        Directory.CreateDirectory(parent);
        foreach (var abandoned in Directory.EnumerateDirectories(parent, "voices-unpacking-*")) Directory.Delete(abandoned, recursive: true);
        var unpacking = Path.Combine(parent, $"voices-unpacking-{Guid.NewGuid():N}");
        Directory.CreateDirectory(unpacking);

        using var response = await http.GetAsync(Source, HttpCompletionOption.ResponseHeadersRead, stopping);
        response.EnsureSuccessStatusCode();
        var size = response.Content.Headers.ContentLength ?? SourceSize;
        await using var arriving = new CountingStream(await response.Content.ReadAsStreamAsync(stopping),
            read => status = new(VoiceState.Downloading, (int)Math.Min(99, read * 100 / size)));
        await using var archive = new BZip2InputStream(arriving);
        await using var tar = new TarReader(archive);
        while (await tar.GetNextEntryAsync(cancellationToken: stopping) is { } entry)
        {
            // Everything sits in one top folder, and the Chinese parts are not needed.
            var path = string.Join('/', entry.Name.Split('/', StringSplitOptions.RemoveEmptyEntries).SkipWhile(p => p == ".").Skip(1));
            if (path.Length == 0 || path.StartsWith("dict/", StringComparison.Ordinal) || path.Contains("zh", StringComparison.Ordinal)) continue;
            var target = Path.GetFullPath(Path.Combine(unpacking, path));
            if (!target.StartsWith(unpacking + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidDataException();
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await entry.ExtractToFileAsync(target, overwrite: true, stopping);
        }
        if (!Complete(unpacking)) throw new InvalidDataException();
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        Directory.Move(unpacking, folder);
    }

    private OfflineTts Load()
    {
        var config = new OfflineTtsConfig();
        config.Model.Kokoro.Model = Path.Combine(folder, "model.onnx");
        config.Model.Kokoro.Voices = Path.Combine(folder, "voices.bin");
        config.Model.Kokoro.Tokens = Path.Combine(folder, "tokens.txt");
        config.Model.Kokoro.DataDir = Path.Combine(folder, "espeak-ng-data");
        config.Model.Kokoro.Lexicon = Path.Combine(folder, "lexicon-gb-en.txt");
        config.Model.NumThreads = Math.Clamp(Environment.ProcessorCount / 2, 2, 8);
        config.Model.Provider = "cpu";
        return new OfflineTts(config);
    }

    /// <summary>Sixteen-bit mono, with the silence at both ends trimmed so that sentences follow on naturally.</summary>
    public static byte[] Wav(ReadOnlySpan<float> samples, int rate)
    {
        const float quiet = 0.008f;
        var (start, end) = (0, samples.Length);
        while (start < end && Math.Abs(samples[start]) < quiet) start++;
        while (end > start && Math.Abs(samples[end - 1]) < quiet) end--;
        var margin = rate / 25;
        (start, end) = (Math.Max(0, start - margin), Math.Min(samples.Length, end + margin));
        var spoken = samples[start..end];

        var wav = new byte[44 + spoken.Length * 2];
        var header = wav.AsSpan();
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], wav.Length - 8);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], rate);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], rate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], spoken.Length * 2);
        for (var i = 0; i < spoken.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(header[(44 + i * 2)..], (short)(Math.Clamp(spoken[i], -1, 1) * short.MaxValue));
        return wav;
    }

    public void Dispose()
    {
        // A sentence may still be in the making. The program is ending, so it is not worth waiting long.
        if (oneAtATime.Wait(TimeSpan.FromSeconds(5))) model?.Dispose();
    }

    private sealed class CountingStream(Stream inner, Action<long> report) : Stream
    {
        private long total;

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default) => Count(await inner.ReadAsync(buffer, cancel));
        private int Count(int read) { report(total += read); return read; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => total; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
    }
}

/// <summary>Remembers recent lines, so hearing one again is instant. It forgets the oldest first.</summary>
public sealed class SpeechCache(long limit)
{
    private readonly Lock gate = new();
    private readonly Dictionary<SpeechRequest, byte[]> lines = [];
    private readonly Queue<SpeechRequest> order = [];
    private long size;

    public byte[]? Find(SpeechRequest request) { lock (gate) return lines.GetValueOrDefault(request); }

    public void Keep(SpeechRequest request, byte[] wav)
    {
        lock (gate)
        {
            if (!lines.TryAdd(request, wav)) return;
            order.Enqueue(request);
            for (size += wav.Length; size > limit && order.Count > 1;)
                if (lines.Remove(order.Dequeue(), out var old)) size -= old.Length;
        }
    }
}
