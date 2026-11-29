using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BmsDiv.Core;

namespace BmsDiv.App;

internal sealed record ChartVariant(string Path, string Title, int Player, int Difficulty, string Level)
{
    private static readonly Regex DifficultySuffix = new(@"\s*\[[^\[\]]+\]\s*$", RegexOptions.CultureInvariant);

    public string Song => DifficultySuffix.Replace(Title, "").Trim();
    public string Display => Level.Length == 0 ? Title : $"{Title} · Lv. {Level}";
}

internal sealed class ChartVariantSet
{
    private readonly BmsChartSource original;
    private readonly ConcurrentDictionary<string, BmsChartSource> sources = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BmsChart> visited = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IReadOnlyList<string>> assignments = new(StringComparer.OrdinalIgnoreCase);

    private ChartVariantSet(BmsChartSource original, IReadOnlyList<ChartVariant> variants)
    {
        this.original = original;
        Variants = variants;
        sources[original.Path] = original;
    }

    public IReadOnlyList<ChartVariant> Variants { get; }

    public static ChartVariantSet Open(string path, string[] extensions)
    {
        var source = BmsChart.ReadSource(path);
        var selected = ReadHeader(source.Path, source.Encoding);
        var variants = new List<ChartVariant> { selected };
        var directory = Path.GetDirectoryName(source.Path)!;
        string[] neighbors;
        try { neighbors = Directory.GetFiles(directory); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { neighbors = []; }
        foreach (var other in neighbors)
        {
            if (string.Equals(other, source.Path, StringComparison.OrdinalIgnoreCase)
                || !extensions.Contains(Path.GetExtension(other), StringComparer.OrdinalIgnoreCase))
                continue;
            try
            {
                var variant = ReadHeader(other, source.Encoding);
                if (string.Equals(variant.Song, selected.Song, StringComparison.OrdinalIgnoreCase))
                    variants.Add(variant);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or DecoderFallbackException)
            {
                // The selected chart can still be opened when another file in the folder is unavailable.
            }
        }

        return new(source, variants.OrderBy(variant => variant.Player).ThenBy(variant => variant.Difficulty)
            .ThenBy(variant => variant.Title, StringComparer.CurrentCultureIgnoreCase).ThenBy(variant => variant.Path).ToArray());
    }

    public BmsChartSource Read(string path) => sources.GetOrAdd(path, original.ReadVariant);
    public BmsChart? LastSelection(string path) => visited.GetValueOrDefault(path);

    public void Remember(Grouping grouping)
    {
        var chart = grouping.Chart;
        visited[chart.Path] = chart;
        var memberships = grouping.Groups.SelectMany(group => group.Value.Select(id => (Id: id, Group: group.Key)))
            .ToLookup(item => item.Id, item => item.Group);
        foreach (var sound in chart.Keysounds.Values)
            assignments[SoundIdentity(sound)] = memberships[sound.Id].ToArray();
    }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> AssignmentsFor(BmsChart chart)
    {
        var matches = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var sound in chart.Keysounds.Values)
        {
            if (assignments.TryGetValue(SoundIdentity(sound), out var groups))
                matches.Add(sound.Id, groups);
        }
        return matches;
    }

    private static string SoundIdentity(Keysound sound) => $"{sound.Id}\0{sound.Path}";

    private static ChartVariant ReadHeader(string path, Encoding encoding)
    {
        using var reader = new StreamReader(path, encoding, detectEncodingFromByteOrderMarks: true);
        var title = "";
        var level = "";
        var player = 1;
        var difficulty = 0;
        for (var index = 0; index < 256 && reader.ReadLine() is { } line; index++)
        {
            var header = line.AsSpan().TrimStart();
            var split = header.IndexOfAny(' ', '\t');
            if (split < 1 || header[0] != '#')
                continue;
            var name = header[..split];
            var value = header[split..].Trim();
            if (name.Equals("#TITLE", StringComparison.OrdinalIgnoreCase) && title.Length == 0)
                title = value.ToString();
            else if (name.Equals("#PLAYLEVEL", StringComparison.OrdinalIgnoreCase))
                level = value.ToString();
            else if (name.Equals("#PLAYER", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var sides))
                player = sides;
            else if (name.Equals("#DIFFICULTY", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var difficultyValue))
                difficulty = difficultyValue;
        }
        return new(path, title.Length > 0 ? title : Path.GetFileNameWithoutExtension(path), player, difficulty, level);
    }
}
