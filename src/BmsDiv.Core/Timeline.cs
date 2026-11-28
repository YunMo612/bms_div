using System.Globalization;
using System.Text.RegularExpressions;

namespace BmsDiv.Core;

internal sealed record Trigger(string Id, double Seconds, double QuarterNotes);
internal sealed record TempoPoint(double Seconds, double QuarterNotes, double Bpm);
internal sealed record MeterPoint(double Seconds, double QuarterNotes, int Numerator, int Denominator);

internal sealed class Timeline(BmsChart chart)
{
    private static readonly Regex Definition = new(@"^#(BPM[0-9A-Z]{2}|STOP[0-9A-Z]{2}|VOLWAV)\s+(\S+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public double MasterVolume { get; private set; } = 100;
    public List<Trigger> Triggers { get; } = [];
    public List<TempoPoint> Tempos { get; } = [new(0, 0, chart.InitialBpm)];
    public List<MeterPoint> Meters { get; } = [];

    public static Timeline Build(BmsChart chart)
    {
        var timeline = new Timeline(chart);
        var definitions = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in chart.Lines)
        {
            var match = Definition.Match(line.TrimStart());
            if (!match.Success || !double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                || !double.IsFinite(value))
                continue;
            definitions[match.Groups[1].Value] = value;
        }
        timeline.MasterVolume = Math.Max(0, definitions.GetValueOrDefault("VOLWAV", 100));

        var measures = chart.Data.ToLookup(row => row.Measure);
        var pending = new Dictionary<string, string>();
        var bpm = chart.InitialBpm;
        var seconds = 0d;
        var quarterNotes = 0d;
        var previousRatio = 0d;
        var lastMeasure = chart.Data.Select(row => row.Measure).DefaultIfEmpty().Max();
        for (var measure = 0; measure <= lastMeasure + 1; measure++)
        {
            var ratio = measures[measure].Where(row => row.Channel == "02")
                .Select(row => BmsChart.PositiveNumber(row.Value)).LastOrDefault(value => value > 0, 1);
            if (ratio != previousRatio && Signature(ratio) is { } meter)
                timeline.Meters.Add(new(seconds, quarterNotes, meter.Numerator, meter.Denominator));
            previousRatio = ratio;

            var slots = new Dictionary<(double Fraction, string Channel, int Layer), string>();
            foreach (var (row, layer) in measures[measure].Select((row, index) => (row, index)))
            {
                if (row.Channel is not ("03" or "08" or "09") && !IsSoundChannel(row.Channel))
                    continue;
                for (var index = 0; index + 1 < row.Value.Length; index += 2)
                {
                    var id = row.Value.Substring(index, 2).ToUpperInvariant();
                    if (id != "00")
                        slots[((double)index / row.Value.Length, row.Channel, row.Channel == "01" ? layer : 0)] = id;
                }
            }

            var previousFraction = 0d;
            foreach (var at in slots.GroupBy(slot => slot.Key.Fraction).OrderBy(at => at.Key))
            {
                seconds += (at.Key - previousFraction) * 240 * ratio / bpm;
                previousFraction = at.Key;
                var qn = quarterNotes + at.Key * 4 * ratio;

                foreach (var (location, id) in at.OrderBy(slot => slot.Key.Channel).ThenBy(slot => slot.Key.Layer))
                {
                    switch (location.Channel)
                    {
                        case "03":
                            if (int.TryParse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) && hex > 0)
                                SetTempo(hex);
                            break;
                        case "08":
                            if (definitions.TryGetValue("BPM" + id, out var defined) && defined != 0)
                                SetTempo(Math.Abs(defined));
                            break;
                        case "09":
                            break;
                        default:
                            if (IsLongChannel(location.Channel))
                            {
                                if (pending.GetValueOrDefault(location.Channel) == id)
                                {
                                    pending.Remove(location.Channel);
                                    break;
                                }
                                pending[location.Channel] = id;
                            }
                            if (chart.Keysounds.ContainsKey(id))
                                timeline.Triggers.Add(new(id, seconds, qn));
                            break;
                    }
                }

                if (slots.TryGetValue((at.Key, "09", 0), out var stopId)
                    && definitions.TryGetValue("STOP" + stopId, out var stop) && stop > 0)
                    seconds += stop * 240 / (192 * bpm);

                void SetTempo(double next)
                {
                    bpm = next;
                    var point = new TempoPoint(seconds, qn, bpm);
                    if (timeline.Tempos[^1].Seconds == seconds)
                        timeline.Tempos[^1] = point;
                    else
                        timeline.Tempos.Add(point);
                }
            }
            seconds += (1 - previousFraction) * 240 * ratio / bpm;
            quarterNotes += 4 * ratio;
        }

        if (timeline.Meters.Count == 0 || timeline.Meters[0].Seconds > 0)
            timeline.Meters.Insert(0, new(0, 0, 4, 4));
        return timeline;
    }

    private static bool IsSoundChannel(string channel) =>
        channel == "01" || (channel[0] is '1' or '2' or '5' or '6' && channel[1] is >= '1' and <= '9');

    private static bool IsLongChannel(string channel) => channel[0] is '5' or '6';

    private static (int Numerator, int Denominator)? Signature(double ratio)
    {
        for (var denominator = 4; denominator <= 256; denominator *= 2)
        {
            var numerator = Math.Round(ratio * denominator);
            if (numerator is >= 1 and <= 255 && Math.Abs(ratio * denominator - numerator) < 1e-8)
                return ((int)numerator, denominator);
        }
        return null;
    }
}
