namespace BmsDiv.Core;

public sealed record ChartPlaybackClip(string Path, double Position, double Duration);

public sealed record ChartPlaybackPlan(
    IReadOnlyList<ChartPlaybackClip> Clips, double Gain, IReadOnlyList<string> Warnings)
{
    public static ChartPlaybackPlan Build(BmsChart chart, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        var timeline = Timeline.Build(chart);
        var audio = AudioClips.Build(chart, timeline, cancellation);
        var clips = audio.ById.SelectMany(entry => entry.Value.Select(clip =>
                new ChartPlaybackClip(chart.Keysounds[entry.Key].Path, clip.Trigger.Seconds, clip.Duration)))
            .OrderBy(clip => clip.Position)
            .ToArray();
        return new(clips, timeline.MasterVolume / 300, audio.Warnings);
    }
}
