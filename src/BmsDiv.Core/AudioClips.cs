namespace BmsDiv.Core;

internal sealed record AudioInfo(double Duration, int SampleRate, int Channels);
internal sealed record AudioClip(Trigger Trigger, double Duration, AudioInfo Info);

internal sealed class AudioClips
{
    public Dictionary<string, List<AudioClip>> ById { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Warnings { get; } = [];

    public static AudioClips Build(BmsChart chart, Timeline timeline, CancellationToken cancellation = default)
    {
        var result = new AudioClips();
        foreach (var pathGroup in timeline.Triggers.GroupBy(trigger => chart.Keysounds[trigger.Id].Path, StringComparer.OrdinalIgnoreCase))
        {
            cancellation.ThrowIfCancellationRequested();
            AudioInfo info;
            try
            {
                using var file = TagLib.File.Create(pathGroup.Key);
                var properties = file.Properties;
                info = new(properties.Duration.TotalSeconds, properties.AudioSampleRate, properties.AudioChannels);
                if (info.Duration <= 0 || info.SampleRate <= 0 || info.Channels <= 0)
                    throw new InvalidDataException("Audio duration, sample rate, or channels are unavailable.");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
                or TagLib.CorruptFileException or TagLib.UnsupportedFormatException or ArgumentException or ArithmeticException)
            {
                result.Warnings.Add($"{pathGroup.Key}: {error.Message}");
                continue;
            }

            var triggers = pathGroup.ToArray();
            for (var index = 0; index < triggers.Length; index++)
            {
                var trigger = triggers[index];
                var duration = index + 1 < triggers.Length
                    ? Math.Min(info.Duration, triggers[index + 1].Seconds - trigger.Seconds) : info.Duration;
                if (duration <= 0)
                    continue;
                if (!result.ById.TryGetValue(trigger.Id, out var clips))
                    result.ById.Add(trigger.Id, clips = []);
                clips.Add(new(trigger, duration, info));
            }
        }
        return result;
    }
}
