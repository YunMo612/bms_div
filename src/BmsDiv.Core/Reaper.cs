using System.Globalization;
using System.Text;

namespace BmsDiv.Core;

internal static class Reaper
{
    private sealed record RppItem(string Name, string Source, double Position);
    private sealed class RppTrack
    {
        public string Name { get; set; } = "";
        public int FolderDelta { get; set; }
        public int CloseLine { get; set; }
        public bool HasMidi { get; set; }
        public List<RppItem> Items { get; } = [];
    }

    public static ExportResult Write(Grouping grouping, string path, bool includeMidi)
    {
        var chart = grouping.Chart;
        var timeline = Timeline.Build(chart);
        var audio = AudioClips.Build(chart, timeline);
        var tempo = new TempoMap(timeline.Tempos);
        var midi = includeMidi ? Midi.Collect(chart, timeline) : [];
        var midiTracks = 0;
        var midiNotes = 0;

        AtomicFile.Write(path, stream =>
        {
            using var writer = new StreamWriter(stream) { NewLine = "\n" };
            var firstMeter = timeline.Meters[0];
            writer.WriteLine("<REAPER_PROJECT 0.1 \"7.0\" 0");
            writer.WriteLine($"TEMPO {Num(timeline.Tempos[0].Bpm)} {firstMeter.Numerator} {firstMeter.Denominator}");
            writer.WriteLine($"MASTER_VOLUME {Num(timeline.MasterVolume / 300)} 0 -1 -1 1");
            writer.WriteLine("PANMODE 3");
            writer.WriteLine("<TEMPOENVEX");
            var meters = timeline.Meters.ToDictionary(point => point.Seconds);
            var tempos = timeline.Tempos.ToDictionary(point => point.Seconds);
            foreach (var time in meters.Keys.Union(tempos.Keys).Order())
            {
                var bpm = tempos.GetValueOrDefault(time)?.Bpm ?? tempo.BpmAt(time);
                var meter = meters.GetValueOrDefault(time);
                writer.WriteLine(meter is null ? $"PT {Num(time)} {Num(bpm)} 1" :
                    $"PT {Num(time)} {Num(bpm)} 1 {meter.Denominator * 65536 + meter.Numerator} 0 3");
            }
            writer.WriteLine(">");

            foreach (var (group, ids) in grouping.Groups)
            {
                OpenTrack(writer, group, "1 1");
                writer.WriteLine(">");
                for (var index = 0; index < ids.Count; index++)
                    WriteAudio(chart.Keysounds[ids[index]], index == ids.Count - 1 ? "2 -1" : "0 0");
                WriteMidi(group, ids);
            }

            var remaining = grouping.Remaining.ToArray();
            foreach (var sound in remaining.Where(sound => audio.ById.ContainsKey(sound.Id)))
                WriteAudio(sound, "0 0");
            WriteMidi("ungrouped", remaining.Select(sound => sound.Id));
            writer.WriteLine(">");

            void WriteAudio(Keysound sound, string bus)
            {
                OpenTrack(writer, sound.Stem, bus);
                if (audio.ById.TryGetValue(sound.Id, out var clips))
                {
                    var type = Path.GetExtension(sound.Path).ToLowerInvariant() switch
                    {
                        ".wav" => "WAVE",
                        ".ogg" => "VORBIS",
                        ".mp3" => "MP3",
                        ".flac" => "FLAC",
                        ".m4a" => "VIDEO",
                        _ => "WAVE"
                    };
                    foreach (var clip in clips)
                    {
                        writer.WriteLine("<ITEM");
                        writer.WriteLine($"POSITION {Num(clip.Trigger.Seconds)}");
                        writer.WriteLine($"LENGTH {Num(clip.Duration)}");
                        writer.WriteLine("LOOP 0");
                        writer.WriteLine($"NAME {Quote(sound.Name)}");
                        writer.WriteLine($"<SOURCE {type}");
                        writer.WriteLine($"FILE {Quote(sound.Path)}");
                        writer.WriteLine(">");
                        writer.WriteLine(">");
                    }
                }
                writer.WriteLine(">");
            }

            void WriteMidi(string group, IEnumerable<string> ids)
            {
                var notes = Midi.ForIds(ids, midi);
                if (notes.Length == 0)
                    return;
                WriteMidiTrack(writer, group, notes, tempo);
                midiTracks++;
                midiNotes += notes.Length;
            }
        });
        return new(path, midiTracks, midiNotes, audio.Warnings);
    }

    public static ExportResult AddMidi(string input, string? output)
    {
        input = Path.GetFullPath(input);
        output = Path.GetFullPath(output ?? Path.Combine(Path.GetDirectoryName(input)!, Path.GetFileNameWithoutExtension(input) + "_midi.rpp"));
        if (!Path.GetExtension(output).Equals(".rpp", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The output filename must end in .rpp.");
        if (string.Equals(input, output, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Choose a separate output file for the converted project.");

        var lines = File.ReadAllLines(input);
        var tracks = new List<RppTrack>();
        var tempos = new SortedDictionary<double, double> { [0] = 120 };
        var depth = 0;
        var tempoDepth = 0;
        RppTrack? track = null;
        RppItem? item = null;
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.StartsWith('<'))
            {
                if (depth == 1 && line.StartsWith("<TRACK", StringComparison.Ordinal))
                    track = new();
                else if (depth == 1 && line.StartsWith("<TEMPOENVEX", StringComparison.Ordinal))
                    tempoDepth = depth + 1;
                else if (depth == 2 && track is not null && line.StartsWith("<ITEM", StringComparison.Ordinal))
                    item = new("", "", 0);
                else if (depth == 3 && item is not null && line == "<SOURCE MIDI")
                    track!.HasMidi = true;
                depth++;
                continue;
            }

            if (line == ">")
            {
                if (depth == tempoDepth)
                    tempoDepth = 0;
                if (depth == 3 && item is not null)
                {
                    track!.Items.Add(item);
                    item = null;
                }
                if (depth == 2 && track is not null)
                {
                    track.CloseLine = index;
                    tracks.Add(track);
                    track = null;
                }
                depth--;
                continue;
            }

            var space = line.IndexOf(' ');
            if (space < 0)
                continue;
            var key = line[..space];
            var value = line[(space + 1)..].TrimStart();
            if (depth == 1 && key == "TEMPO" && ReadNumber(Fields(value).FirstOrDefault()) is var initial && initial > 0)
                tempos[0] = initial;
            else if (tempoDepth > 0 && depth == tempoDepth && key == "PT" && Fields(value) is [var time, var bpm, ..]
                && ReadNumber(time) is var seconds && seconds >= 0 && ReadNumber(bpm) is var rate && rate > 0)
                tempos[seconds] = rate;
            else if (depth == 2 && track is not null)
            {
                if (key == "NAME")
                    track.Name = ReadToken(value);
                else if (key == "ISBUS" && Fields(value) is [_, var delta, ..] && int.TryParse(delta, out var change))
                    track.FolderDelta = change;
            }
            else if (item is not null && depth == 3)
            {
                if (key == "POSITION")
                    item = item with { Position = ReadNumber(Fields(value).FirstOrDefault()) };
                else if (key == "NAME")
                    item = item with { Name = ReadToken(value) };
            }
            else if (item is not null && depth == 4 && key == "FILE")
                item = item with { Source = ReadToken(value) };
        }
        if (tracks.Count == 0)
            throw new InvalidDataException($"No track found in {Path.GetFileName(input)}.");

        var map = new TempoMap(tempos.Select(point => new TempoPoint(point.Key, 0, point.Value)));
        var additions = new Dictionary<int, (string Name, MidiNote[] Notes)>();
        var folderStart = 0;
        var folderDepth = 0;
        for (var index = 0; index < tracks.Count; index++)
        {
            var current = tracks[index];
            if (folderDepth == 0)
            {
                if (current.FolderDelta <= 0)
                    continue;
                folderStart = index;
            }
            folderDepth += current.FolderDelta;
            if (folderDepth > 0)
                continue;

            folderDepth = 0;
            var name = string.IsNullOrEmpty(tracks[folderStart].Name) ? "Folder" : tracks[folderStart].Name;
            if (index + 1 < tracks.Count && tracks[index + 1].HasMidi && tracks[index + 1].Name == name + Midi.TrackSuffix)
                continue;
            var notes = tracks.Skip(folderStart + 1).Take(index - folderStart).SelectMany(child => child.Items)
                .Where(clip => double.IsFinite(clip.Position))
                .Select(clip => (Clip: clip, Note: DecodeFile(clip.Name) ?? DecodeFile(clip.Source)))
                .Where(item => item.Note?.Duration > 0)
                .Select(item => new MidiNote(0, item.Clip.Position, item.Note!.Duration!.Value, item.Note.Pitch, item.Note.Velocity))
                .ToArray();
            if (notes.Length > 0)
                additions.Add(current.CloseLine, (name, notes));
        }

        AtomicFile.Write(output, stream =>
        {
            using var writer = new StreamWriter(stream) { NewLine = "\n" };
            for (var index = 0; index < lines.Length; index++)
            {
                writer.WriteLine(lines[index]);
                if (additions.TryGetValue(index, out var insertion))
                    WriteMidiTrack(writer, insertion.Name, insertion.Notes, map);
            }
        });
        return new(output, additions.Count, additions.Values.Sum(group => group.Notes.Length));
    }

    private static void WriteMidiTrack(TextWriter writer, string group, MidiNote[] notes, TempoMap map)
    {
        var projectNotes = notes.Select(note => note with { QuarterNotes = map.QnAt(note.Seconds) }).ToArray();
        var start = projectNotes.Min(note => note.QuarterNotes);
        var end = projectNotes.Max(note => note.QuarterNotes + note.Duration);
        var position = map.TimeAt(start);
        var name = group + Midi.TrackSuffix;
        OpenTrack(writer, name, "0 0");
        writer.WriteLine("<ITEM");
        writer.WriteLine($"POSITION {Num(position)}");
        writer.WriteLine($"LENGTH {Num(Math.Max(map.TimeAt(end) - position, 1d / Midi.Ppq))}");
        writer.WriteLine("LOOP 0");
        writer.WriteLine($"NAME {Quote(name)}");
        writer.WriteLine("<SOURCE MIDI");
        writer.WriteLine($"HASDATA 1 {Midi.Ppq} QN");
        writer.WriteLine("CCINTERP 32");
        var previous = 0;
        foreach (var item in Midi.Events(projectNotes, start))
        {
            writer.WriteLine($"E {item.Tick - previous} {item.Status:x2} {item.Pitch:x2} {item.Velocity:x2}");
            previous = item.Tick;
        }
        writer.WriteLine($"E {Midi.Ppq} b0 7b 00");
        writer.WriteLine(">");
        writer.WriteLine(">");
        writer.WriteLine(">");
    }

    private static void OpenTrack(TextWriter writer, string name, string folder)
    {
        writer.WriteLine("<TRACK");
        writer.WriteLine($"NAME {Quote(name)}");
        writer.WriteLine("VOLPAN 1 0 -1 -1 1");
        writer.WriteLine($"ISBUS {folder}");
    }

    private static KeysoundNote? DecodeFile(string name)
    {
        var leaf = BmsChart.FileName(name);
        return Midi.Decode(leaf) ?? Midi.Decode(Path.GetFileNameWithoutExtension(leaf));
    }

    private static string Quote(string value)
    {
        value = value.Replace('\n', ' ').Replace('\r', ' ');
        foreach (var quote in new[] { '"', '\'', '\u0060' })
        {
            if (!value.Contains(quote))
                return $"{quote}{value}{quote}";
        }
        return $"\"{value.Replace('"', '”')}\"";
    }

    private static string ReadToken(string text)
    {
        if (text.Length > 1 && text[0] is '"' or '\'' or '\u0060')
        {
            var end = text.IndexOf(text[0], 1);
            if (end >= 0)
                return text[1..end];
        }
        return text;
    }

    private static string[] Fields(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    private static string Num(double value) => value.ToString("0.###############", CultureInfo.InvariantCulture);
    private static double ReadNumber(string? text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : double.NaN;

    private sealed class TempoMap
    {
        private readonly double[] time;
        private readonly double[] qn;
        private readonly double[] bpm;

        public TempoMap(IEnumerable<TempoPoint> tempos)
        {
            var points = tempos.ToArray();
            time = points.Select(point => point.Seconds).ToArray();
            bpm = points.Select(point => point.Bpm).ToArray();
            qn = new double[points.Length];
            for (var index = 1; index < points.Length; index++)
                qn[index] = qn[index - 1] + (time[index] - time[index - 1]) * bpm[index - 1] / 60;
        }

        public double BpmAt(double seconds) => bpm[Segment(time, seconds)];

        public double QnAt(double seconds)
        {
            var index = Segment(time, seconds);
            return qn[index] + (seconds - time[index]) * bpm[index] / 60;
        }

        public double TimeAt(double quarterNotes)
        {
            var index = Segment(qn, quarterNotes);
            return time[index] + (quarterNotes - qn[index]) * 60 / bpm[index];
        }

        private static int Segment(double[] starts, double value)
        {
            var index = Array.BinarySearch(starts, value);
            return index >= 0 ? index : Math.Max(0, ~index - 1);
        }
    }
}
