using NAudio.Vorbis;
using NAudio.Wave;

namespace BmsDiv.App;

internal sealed class AudioPreview : IDisposable
{
    private WaveOutEvent? output;
    private WaveStream? source;

    public void Play(string path)
    {
        Dispose();
        try
        {
            source = Path.GetExtension(path).Equals(".ogg", StringComparison.OrdinalIgnoreCase)
                ? new VorbisWaveReader(path) : new AudioFileReader(path);
            output = new WaveOutEvent { DesiredLatency = 80 };
            output.Init(source);
            output.Play();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        output?.Dispose();
        source?.Dispose();
        output = null;
        source = null;
    }
}
