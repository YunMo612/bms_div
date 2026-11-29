using NAudio.Utils;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace BmsDiv.App;

internal sealed class ChartPreviewPlayer : IDisposable
{
    private readonly IRandomAccessStream stream;

    public ChartPreviewPlayer(RenderedChart chart)
    {
        chart.Audio.Position = 0;
        stream = new IgnoreDisposeStream(chart.Audio).AsRandomAccessStream();
        try
        {
            Source = MediaSource.CreateFromStream(stream, "audio/wav");
            try
            {
                Player = new MediaPlayer();
            }
            catch
            {
                Source.Dispose();
                throw;
            }
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public MediaPlayer Player { get; }
    public MediaSource Source { get; }

    public void Dispose()
    {
        Player.Dispose();
        Source.Dispose();
        stream.Dispose();
    }
}
