using System.Runtime.InteropServices;
using BmsDiv.Core;
using NAudio.Utils;
using NAudio.Wave;

namespace BmsDiv.App;

internal sealed record RenderedChart(FileStream Audio, int SkippedAudio) : IDisposable
{
    public void Dispose() => Audio.Dispose();
}

internal static class ChartPreviewRenderer
{
    private const int BlockFrames = 4096;
    private static readonly WaveFormat Format = PreviewAudioReader.Format;
    private static readonly WaveFormat OutputFormat = new(Format.SampleRate, 16, Format.Channels);
    private sealed record Media(FileStream Cache, long Offset, long Frames);
    private sealed record Placement(long Start, long End, Media Media);

    public static RenderedChart Render(BmsChart chart, CancellationToken cancellation)
    {
        var plan = ChartPlaybackPlan.Build(chart, cancellation);
        var sources = plan.Clips.GroupBy(clip => clip.Path, StringComparer.OrdinalIgnoreCase)
            .Select(clips => (Clips: clips, Frames: Frame(clips.Max(clip => clip.Duration))))
            .OrderByDescending(source => source.Frames)
            .ToArray();
        if (sources.Length == 0)
            throw new InvalidDataException("The chart has no playable audio.");

        // Each worker uses its own store. Mixing can then read it without synchronizing with the decoders.
        var workers = Math.Min(sources.Length, Math.Clamp(Environment.ProcessorCount - 1, 1, 6));
        var stores = new FileStream?[workers];
        var placements = new List<Placement>[workers];
        var skipped = new int[workers];
        try
        {
            Parallel.For(0, workers, new ParallelOptions { CancellationToken = cancellation }, worker =>
            {
                var cache = stores[worker] = TemporaryFile(".pcm");
                var scratch = new byte[BlockFrames * Format.BlockAlign];
                var tracks = placements[worker] = [];
                for (var index = worker; index < sources.Length; index += workers)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var (clips, frames) = sources[index];
                    var offset = cache.Position;
                    var media = new Media(cache, offset, Decode(clips.Key, frames, cache, scratch, cancellation));
                    if (media.Frames == 0)
                    {
                        cache.SetLength(offset);
                        cache.Position = offset;
                        skipped[worker]++;
                        continue;
                    }

                    foreach (var clip in clips)
                    {
                        var start = Frame(clip.Position);
                        var length = Math.Min(media.Frames, Frame(clip.Duration));
                        if (length > 0)
                            tracks.Add(new(start, checked(start + length), media));
                    }
                }
                cache.Flush();
            });

            var timeline = placements.SelectMany(tracks => tracks).OrderBy(clip => clip.Start).ToArray();
            return RenderMix(timeline, plan.Gain, plan.Warnings.Count + skipped.Sum(), cancellation);
        }
        finally
        {
            foreach (var cache in stores)
                cache?.Dispose();
        }
    }

    private static RenderedChart RenderMix(Placement[] timeline, double gain, int skipped, CancellationToken cancellation)
    {
        if (timeline.Length == 0)
            throw new InvalidDataException("The chart has no playable audio.");
        var end = timeline.Max(clip => clip.End);
        if (end > (uint.MaxValue - 128L) / OutputFormat.BlockAlign)
            throw new InvalidDataException("The preview exceeds the maximum size of a WAV file.");

        var output = TemporaryFile(".wav");
        try
        {
            using (var writer = new WaveFileWriter(new IgnoreDisposeStream(output), OutputFormat))
                Mix(writer, timeline, end, gain, cancellation);
            output.Position = 0;
            return new(output, skipped);
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    private static long Decode(string path, long frames, FileStream cache, byte[] scratch, CancellationToken cancellation)
    {
        if (frames == 0)
            return 0;
        PreviewAudioReader reader;
        try { reader = new PreviewAudioReader(path); }
        catch (Exception error) when (Unreadable(error)) { return 0; }

        using (reader)
        {
            var written = 0L;
            while (written < frames)
            {
                cancellation.ThrowIfCancellationRequested();
                var count = (int)Math.Min(BlockFrames, frames - written) * Format.BlockAlign;
                try { count = reader.Read(scratch, 0, count); }
                catch (Exception error) when (Unreadable(error)) { return 0; }
                var decodedFrames = count / Format.BlockAlign;
                if (decodedFrames == 0)
                    break;
                cache.Write(scratch, 0, decodedFrames * Format.BlockAlign);
                written += decodedFrames;
            }
            return written;
        }
    }

    private static void Mix(WaveFileWriter writer, Placement[] timeline, long end, double gain, CancellationToken cancellation)
    {
        // Keep only the clips that overlap the current output block in the mixing loop.
        var active = new List<Placement>();
        var scratch = new byte[BlockFrames * Format.BlockAlign];
        var samples = new float[BlockFrames * Format.Channels];
        var pcm = new byte[BlockFrames * OutputFormat.BlockAlign];
        var next = 0;
        for (var frame = 0L; frame < end; frame += BlockFrames)
        {
            cancellation.ThrowIfCancellationRequested();
            var until = Math.Min(end, frame + BlockFrames);
            active.RemoveAll(clip => clip.End <= frame);
            while (next < timeline.Length && timeline[next].Start < until)
                active.Add(timeline[next++]);

            var block = samples.AsSpan(0, (int)(until - frame) * Format.Channels);
            block.Clear();
            foreach (var clip in active)
            {
                var from = Math.Max(frame, clip.Start);
                var bytes = (int)(Math.Min(until, clip.End) - from) * Format.BlockAlign;
                var cache = clip.Media.Cache;
                cache.Position = clip.Media.Offset + (from - clip.Start) * Format.BlockAlign;
                cache.ReadExactly(scratch.AsSpan(0, bytes));
                var source = MemoryMarshal.Cast<byte, float>(scratch.AsSpan(0, bytes));
                var destination = block.Slice((int)(from - frame) * Format.Channels, source.Length);
                for (var index = 0; index < source.Length; index++)
                    destination[index] += source[index];
            }

            var output = MemoryMarshal.Cast<byte, short>(pcm.AsSpan(0, block.Length * sizeof(short)));
            for (var index = 0; index < block.Length; index++)
                output[index] = (short)(Math.Clamp(block[index] * gain, -1, 1) * short.MaxValue);
            writer.Write(pcm, 0, block.Length * sizeof(short));
        }
    }

    private static bool Unreadable(Exception error) =>
        error is IOException or UnauthorizedAccessException or InvalidDataException or FormatException or ArgumentException
            or NotSupportedException or InvalidOperationException or COMException;

    private static long Frame(double seconds) => checked((long)Math.Round(seconds * Format.SampleRate));

    private static FileStream TemporaryFile(string extension) =>
        new(Path.Combine(Path.GetTempPath(), $"bmsdiv-{Guid.NewGuid():N}{extension}"),
            FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 64 * 1024, FileOptions.DeleteOnClose);
}
