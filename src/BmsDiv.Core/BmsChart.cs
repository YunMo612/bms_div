using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UtfUnknown;

namespace BmsDiv.Core;

public sealed record Keysound(string Id, string Definition, string Path)
{
    public string Name => System.IO.Path.GetFileName(Path);
    public string Stem => System.IO.Path.GetFileNameWithoutExtension(Path);
    public string Display => $"{Id} · {Name}";
}

internal sealed record ChartData(int Measure, string Channel, string Value);

public sealed class BmsChart
{
    private static readonly Regex WaveDefinition = new(@"^#WAV([0-9A-Z]{2})\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex DataLine = new(@"^\s*#([0-9]{3})([0-9A-Z]{2}):\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex BpmLine = new(@"^\s*#BPM\s+(\S+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly HashSet<string> ProtectedChannels = ["02", "03", "04", "06", "07", "08", "09", "97", "98"];
    private static readonly string[] AudioExtensions = [".wav", ".ogg", ".mp3", ".m4a", ".flac"];

    static BmsChart() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    private BmsChart(string path, string text, Encoding encoding, string directory)
    {
        Path = path;
        Directory = directory;
        Encoding = encoding;
        NewLine = Regex.Match(text, @"\r\n|\r|\n") is { Success: true } lineBreak ? lineBreak.Value : "\n";
        Lines = Regex.Split(text, @"\r\n|\r|\n");

        var keysounds = new Dictionary<string, Keysound>(StringComparer.OrdinalIgnoreCase);
        var data = new List<ChartData>();
        foreach (var (line, index) in Lines.Select((line, index) => (line, index)))
        {
            var wave = WaveDefinition.Match(line.TrimStart());
            if (wave.Success)
            {
                var id = wave.Groups[1].Value.ToUpperInvariant();
                var definition = wave.Groups[2].Value.Trim();
                keysounds[id] = new(id, definition, ResolveAudio(directory, definition));
            }

            var track = DataLine.Match(line);
            if (!track.Success)
                continue;

            var channel = track.Groups[2].Value.ToUpperInvariant();
            var value = track.Groups[3].Value.Trim();
            if (!ProtectedChannels.Contains(channel) && value.Length % 2 != 0)
                throw new InvalidDataException($"Line {index + 1}: channel {channel} requires two characters per object ID.");
            data.Add(new(int.Parse(track.Groups[1].Value, CultureInfo.InvariantCulture), channel, value));
        }

        Keysounds = keysounds;
        Data = data;
        InitialBpm = Lines.Select(line => BpmLine.Match(line))
            .Where(match => match.Success)
            .Select(match => PositiveNumber(match.Groups[1].Value))
            .FirstOrDefault(bpm => bpm > 0, 120);
    }

    public string Path { get; }
    public string Directory { get; }
    public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
    public Encoding Encoding { get; }
    public double InitialBpm { get; }
    public IReadOnlyDictionary<string, Keysound> Keysounds { get; }
    internal string[] Lines { get; }
    internal string NewLine { get; }
    internal IReadOnlyList<ChartData> Data { get; }

    public static BmsChart Load(string path)
    {
        path = System.IO.Path.GetFullPath(path);
        var directory = System.IO.Path.GetDirectoryName(path)!;
        var bytes = File.ReadAllBytes(path);
        var (text, encoding) = Decode(bytes, directory);
        return new(path, text, encoding, directory);
    }

    internal string? FilterLine(string line, HashSet<string> ids)
    {
        var wave = WaveDefinition.Match(line.TrimStart());
        if (wave.Success)
            return ids.Contains(wave.Groups[1].Value) ? line : null;

        var track = DataLine.Match(line);
        if (!track.Success || ProtectedChannels.Contains(track.Groups[2].Value.ToUpperInvariant()))
            return line;

        var value = track.Groups[3].Value.Trim();
        var filtered = new StringBuilder(line[..(line.IndexOf(':') + 1)]);
        for (var index = 0; index < value.Length; index += 2)
        {
            var id = value.Substring(index, 2);
            filtered.Append(ids.Contains(id) ? id : "00");
        }
        return filtered.ToString();
    }

    internal static double PositiveNumber(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
        && double.IsFinite(number) && number > 0 ? number : 0;

    internal static string FileName(string path) => System.IO.Path.GetFileName(path.Replace('\\', '/'));

    private static (string Text, Encoding Encoding) Decode(byte[] bytes, string directory)
    {
        Encoding[] withBom = [Encoding.UTF32, new UTF32Encoding(true, true), Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode];
        foreach (var encoding in withBom)
        {
            var preamble = encoding.GetPreamble();
            if (bytes.AsSpan().StartsWith(preamble))
                return (encoding.GetString(bytes.AsSpan(preamble.Length)), encoding);
        }

        var utf8 = new UTF8Encoding(false, true);
        try
        {
            return (utf8.GetString(bytes), utf8);
        }
        catch (DecoderFallbackException)
        {
            var detected = CharsetDetector.DetectFromBytes(bytes).Detected?.Encoding;
            Encoding[] candidates = [detected ?? Encoding.GetEncoding(932), Encoding.GetEncoding(932),
                Encoding.GetEncoding(54936), Encoding.GetEncoding(950), Encoding.GetEncoding(949)];
            return candidates.DistinctBy(encoding => encoding.CodePage)
                .Select(encoding => (Text: encoding.GetString(bytes), Encoding: encoding))
                .MaxBy(candidate => CountFoundWaves(candidate.Text, directory));
        }
    }

    private static int CountFoundWaves(string text, string directory) =>
        Regex.Split(text, @"\r\n|\r|\n").Select(line => WaveDefinition.Match(line.TrimStart()))
            .Count(match => match.Success && File.Exists(ResolveAudio(directory, match.Groups[2].Value.Trim())));

    private static string ResolveAudio(string directory, string definition)
    {
        var normalized = definition.Replace('\\', System.IO.Path.DirectorySeparatorChar)
            .Replace('/', System.IO.Path.DirectorySeparatorChar);
        var path = System.IO.Path.GetFullPath(normalized, directory);
        if (File.Exists(path))
            return path;
        return AudioExtensions.Select(ext => System.IO.Path.ChangeExtension(path, ext)).FirstOrDefault(File.Exists) ?? path;
    }
}
