using NAudio.Vorbis;
using NAudio.Wave;

namespace BmsDiv.App;

internal sealed class PreviewAudioReader : IWaveProvider, IDisposable
{
    public static WaveFormat Format { get; } = WaveFormat.CreateIeeeFloatWaveFormat(48_000, 2);

    private readonly WaveStream reader;
    private readonly MediaFoundationResampler? resampler;

    public PreviewAudioReader(string path)
    {
        reader = Path.GetExtension(path).Equals(".ogg", StringComparison.OrdinalIgnoreCase)
            ? new VorbisWaveReader(path) : new AudioFileReader(path);
        try
        {
            if (!Format.Equals(reader.WaveFormat))
                resampler = new MediaFoundationResampler(reader, Format) { ResamplerQuality = 60 };
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    public WaveFormat WaveFormat => Format;

    public int Read(byte[] buffer, int offset, int count)
    {
        IWaveProvider source = resampler is null ? reader : resampler;
        return source.Read(buffer, offset, count);
    }

    public void Dispose()
    {
        resampler?.Dispose();
        reader.Dispose();
    }
}
