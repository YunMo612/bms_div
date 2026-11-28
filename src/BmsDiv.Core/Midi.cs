using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace BmsDiv.Core;

public sealed record MidiCapability(int Timed, int OneShots, int Total);
internal sealed record KeysoundNote(int Pitch, int Velocity, double? Duration);
internal sealed record MidiNote(double QuarterNotes, double Seconds, double Duration, int Pitch, int Velocity);
internal sealed record MidiEvent(int Tick, byte Status, byte Pitch, byte Velocity);
internal sealed record MidiTrack(string Name, MidiNote[] Notes);

public static class Midi
{
    internal const int Ppq = 960;
    internal const string TrackSuffix = " (MIDI)";
    private static readonly Regex NamePattern = new(
        @"^[brp]_.+_v(\d+)(?:l(\d+)(?:-(\d+))?)?o(\d)(c|cp|d|dp|e|f|fp|g|gp|a|ap|b)(?:-o\d[a-g]p?)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly string[] Semitones = ["c", "cp", "d", "dp", "e", "f", "fp", "g", "gp", "a", "ap", "b"];

    public static MidiCapability Inspect(BmsChart chart)
    {
        var notes = chart.Keysounds.Values.Select(sound => Decode(sound.Stem)).OfType<KeysoundNote>().ToArray();
        return new(notes.Count(note => note.Duration > 0), notes.Count(note => note.Duration is null), chart.Keysounds.Count);
    }

    internal static KeysoundNote? Decode(string stem)
    {
        var match = NamePattern.Match(stem);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out var velocity))
            return null;

        double? duration = null;
        if (match.Groups[2].Success)
        {
            if (!int.TryParse(match.Groups[2].Value, out var den) || den == 0)
                return null;
            var num = 1;
            if (match.Groups[3].Success && (!int.TryParse(match.Groups[3].Value, out num) || num == 0))
                return null;
            duration = 4d * num / den;
        }
        var pitch = (match.Groups[4].Value[0] - '0') * 12 + Array.IndexOf(Semitones, match.Groups[5].Value.ToLowerInvariant());
        return new(pitch, Math.Clamp(velocity, 1, 127), duration);
    }

    internal static Dictionary<string, MidiNote[]> Collect(BmsChart chart, Timeline timeline)
    {
        var sounds = chart.Keysounds.Values.ToDictionary(sound => sound.Id, sound => Decode(sound.Stem));
        // Keep the last simultaneous trigger of a file, matching the audio writer.
        return timeline.Triggers.GroupBy(trigger => (chart.Keysounds[trigger.Id].Path.ToUpperInvariant(), trigger.Seconds))
            .Select(group => group.Last())
            .Where(trigger => sounds[trigger.Id]?.Duration > 0)
            .GroupBy(trigger => trigger.Id)
            .ToDictionary(group => group.Key, group => group.Select(trigger =>
            {
                var note = sounds[trigger.Id]!;
                return new MidiNote(trigger.QuarterNotes, trigger.Seconds, note.Duration!.Value, note.Pitch, note.Velocity);
            }).ToArray());
    }

    internal static MidiNote[] ForIds(IEnumerable<string> ids, Dictionary<string, MidiNote[]> byId) =>
        ids.SelectMany(id => byId.GetValueOrDefault(id) ?? []).OrderBy(note => note.QuarterNotes).ThenBy(note => note.Pitch).ToArray();

    internal static IEnumerable<MidiEvent> Events(IEnumerable<MidiNote> notes, double offset)
    {
        return notes.SelectMany(note =>
        {
            var start = Tick(note.QuarterNotes - offset);
            var end = checked(start + Math.Max(1, Tick(note.Duration)));
            return new MidiEvent[]
            {
                new(start, 0x90, (byte)note.Pitch, (byte)note.Velocity),
                new(end, 0x80, (byte)note.Pitch, 0)
            };
        }).OrderBy(item => item.Tick).ThenBy(item => item.Status);
    }

    internal static void Write(Stream stream, Timeline timeline, MidiTrack[] tracks)
    {
        stream.Write("MThd"u8);
        WriteInt(stream, 6, 4);
        WriteInt(stream, 1, 2);
        WriteInt(stream, checked((ushort)(tracks.Length + 1)), 2);
        WriteInt(stream, Ppq, 2);

        var tempos = timeline.Tempos.Select(point =>
        {
            var microseconds = (int)Math.Clamp(Math.Round(60_000_000 / point.Bpm), 1, 0xffffff);
            return (Tick(point.QuarterNotes), new byte[] { 0xff, 0x51, 3, (byte)(microseconds >> 16), (byte)(microseconds >> 8), (byte)microseconds });
        });
        var meters = timeline.Meters.Select(point =>
            (Tick(point.QuarterNotes), new byte[] { 0xff, 0x58, 4, (byte)point.Numerator, (byte)System.Numerics.BitOperations.Log2((uint)point.Denominator), 24, 8 }));
        WriteTrack(stream, tempos.Concat(meters).OrderBy(item => item.Item1));

        foreach (var track in tracks)
        {
            var name = Encoding.UTF8.GetBytes(track.Name);
            using var title = new MemoryStream();
            title.Write([0xff, 3]);
            WriteVariable(title, name.Length);
            title.Write(name);
            WriteTrack(stream, Events(track.Notes, 0).Select(item => (item.Tick, new[] { item.Status, item.Pitch, item.Velocity }))
                .Prepend((0, title.ToArray())));
        }
    }

    private static int Tick(double quarterNotes) => checked((int)Math.Round(quarterNotes * Ppq));

    private static void WriteTrack(Stream stream, IEnumerable<(int Tick, byte[] Data)> events)
    {
        using var body = new MemoryStream();
        var previous = 0;
        foreach (var (tick, data) in events)
        {
            WriteVariable(body, tick - previous);
            body.Write(data);
            previous = tick;
        }
        body.Write([0, 0xff, 0x2f, 0]);
        stream.Write("MTrk"u8);
        WriteInt(stream, (int)body.Length, 4);
        body.Position = 0;
        body.CopyTo(stream);
    }

    private static void WriteVariable(Stream stream, int value)
    {
        if (value is < 0 or > 0x0fffffff)
            throw new InvalidDataException("MIDI event exceeds the supported time range.");
        Span<byte> bytes = stackalloc byte[4];
        var index = bytes.Length - 1;
        bytes[index] = (byte)(value & 0x7f);
        while ((value >>= 7) != 0)
            bytes[--index] = (byte)((value & 0x7f) | 0x80);
        stream.Write(bytes[index..]);
    }

    private static void WriteInt(Stream stream, int value, int bytes)
    {
        Span<byte> buffer = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(buffer, value);
        stream.Write(buffer[(buffer.Length - bytes)..]);
    }
}
