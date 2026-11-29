using NAudio.Wave;

namespace BmsDiv.App;

internal sealed class AudioPreview : IDisposable
{
    private readonly PreviewOutput stream = new();
    private WaveOutEvent? output;
    private CancellationTokenSource? pending;
    private bool disposed;

    public async Task PlayAsync(string path)
    {
        if (disposed)
            return;

        pending?.Cancel();
        using var request = new CancellationTokenSource();
        pending = request;
        try
        {
            using var clip = await Task.Run(() => new BufferedPreview(path, request.Token), request.Token);
            request.Token.ThrowIfCancellationRequested();
            stream.Select(clip.Buffer);
            StartOutput();
            await Task.Run(() => clip.RefillAsync(request.Token), request.Token);
        }
        catch (Exception) when (request.IsCancellationRequested) { }
        catch
        {
            stream.Select(null);
            throw;
        }
        finally
        {
            if (ReferenceEquals(pending, request))
                pending = null;
        }
    }

    public void Stop()
    {
        pending?.Cancel();
        stream.Select(null);
    }

    public void Dispose()
    {
        disposed = true;
        Stop();
        output?.Dispose();
        output = null;
    }

    private void StartOutput()
    {
        if (output?.PlaybackState == PlaybackState.Playing)
            return;

        output?.Dispose();
        output = null;
        var device = new WaveOutEvent { DesiredLatency = 90, NumberOfBuffers = 3 };
        try
        {
            device.Init(stream);
            device.Play();
            output = device;
        }
        catch
        {
            device.Dispose();
            throw;
        }
    }

    private sealed class PreviewOutput : IWaveProvider
    {
        private BufferedWaveProvider? selected;

        public WaveFormat WaveFormat => PreviewAudioReader.Format;

        public void Select(BufferedWaveProvider? source) => Volatile.Write(ref selected, source);

        public int Read(byte[] buffer, int offset, int count)
        {
            // The device reads only buffered samples or silence, including between clips.
            var source = Volatile.Read(ref selected);
            if (source is not null)
                return source.Read(buffer, offset, count);

            Array.Clear(buffer, offset, count);
            return count;
        }
    }

    private sealed class BufferedPreview : IDisposable
    {
        private readonly PreviewAudioReader reader;
        private readonly byte[] block;

        public BufferedPreview(string path, CancellationToken cancellation)
        {
            var format = PreviewAudioReader.Format;
            Buffer = new BufferedWaveProvider(format) { BufferDuration = TimeSpan.FromSeconds(2), ReadFully = true };
            block = new byte[format.ConvertLatencyToByteSize(500)];

            cancellation.ThrowIfCancellationRequested();
            reader = new PreviewAudioReader(path);
            try
            {
                if (!ReadBlock())
                    throw new InvalidDataException("The audio file contains no playable samples.");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public BufferedWaveProvider Buffer { get; }

        public async Task RefillAsync(CancellationToken cancellation)
        {
            while (true)
            {
                cancellation.ThrowIfCancellationRequested();
                if (Buffer.BufferLength - Buffer.BufferedBytes < block.Length)
                    await Task.Delay(25, cancellation).ConfigureAwait(false);
                else if (!ReadBlock())
                    return;
            }
        }

        private bool ReadBlock()
        {
            var count = reader.Read(block, 0, block.Length);
            Buffer.AddSamples(block, 0, count);
            return count > 0;
        }

        public void Dispose() => reader.Dispose();
    }
}
