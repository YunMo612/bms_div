using System.Text.RegularExpressions;

namespace BmsDiv.Core;

public sealed record ExportResult(string Path, int Tracks = 0, int Notes = 0, IReadOnlyList<string>? Warnings = null);

public static class BmsExports
{
    private static readonly Regex InvalidFileChars = new(@"[\\/:*?""<>|\x00-\x1F]");
    private static readonly Regex DeviceName = new(@"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static IReadOnlyList<string> WriteBms(Grouping grouping, string? directory = null)
    {
        RequireGroups(grouping);
        var chart = grouping.Chart;
        var outputDirectory = Path.GetFullPath(directory ?? chart.Directory);
        // Split charts keep resolving paths to the audio and BGA in the chart folder.
        if (!string.Equals(outputDirectory.TrimEnd('/', '\\'), chart.Directory.TrimEnd('/', '\\'),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidDataException("Grouped BMS files must be written beside their source chart.");

        var outputs = new List<string>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { chart.Path };
        foreach (var (group, ids) in grouping.Groups)
        {
            var name = InvalidFileChars.Replace(group, "_").Trim(' ', '.');
            if (name.Length == 0 || DeviceName.IsMatch(name))
                name = "_" + name;
            if (name.Length > 120)
                name = name[..(char.IsHighSurrogate(name[119]) ? 119 : 120)].TrimEnd(' ', '.');
            var output = Path.Combine(outputDirectory, name + ".bms");
            for (var suffix = 2; !used.Add(output); suffix++)
                output = Path.Combine(outputDirectory, $"{name}_{suffix}.bms");

            var members = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
            AtomicFile.Write(output, stream =>
            {
                using var writer = new StreamWriter(stream, chart.Encoding);
                var lines = chart.Lines.Select(line => chart.FilterLine(line, members)).OfType<string>();
                writer.Write(string.Join(chart.NewLine, lines));
            });
            outputs.Add(output);
        }
        return outputs;
    }

    public static ExportResult WriteMidi(Grouping grouping, string? path = null)
    {
        var chart = grouping.Chart;
        path = ExportPath(chart, path, ".mid");
        var timeline = Timeline.Build(chart);
        var notes = Midi.Collect(chart, timeline);
        var sections = grouping.Groups.Select(group => new MidiTrack(group.Key, Midi.ForIds(group.Value, notes)))
            .Append(new("ungrouped", Midi.ForIds(grouping.Remaining.Select(sound => sound.Id), notes)))
            .Where(track => track.Notes.Length > 0)
            .ToArray();
        if (sections.Length == 0)
            throw new InvalidDataException("The chart has no playable Mid2BMS keysounds with note lengths.");

        AtomicFile.Write(path, stream => Midi.Write(stream, timeline, sections));
        return new(path, sections.Length, sections.Sum(track => track.Notes.Length));
    }

    public static ExportResult WriteRpp(Grouping grouping, string? path = null, bool includeMidi = false)
    {
        RequireGroups(grouping);
        path = ExportPath(grouping.Chart, path, ".rpp");
        return Reaper.Write(grouping, path, includeMidi);
    }

    public static ExportResult WriteDawProject(Grouping grouping, string? path = null) =>
        DawProject.Write(grouping, ExportPath(grouping.Chart, path, ".dawproject"));

    public static ExportResult AddMidiToRpp(string input, string? output = null) => Reaper.AddMidi(input, output);

    private static void RequireGroups(Grouping grouping)
    {
        if (grouping.Groups.Count == 0)
            throw new InvalidDataException("Create at least one group before exporting.");
    }

    private static string ExportPath(BmsChart chart, string? path, string extension)
    {
        path = Path.GetFullPath(path ?? Path.ChangeExtension(chart.Path, extension));
        if (!Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The output filename must end in {extension}.");
        return path;
    }

}
