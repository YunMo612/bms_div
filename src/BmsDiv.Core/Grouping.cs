using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BmsDiv.Core;

public sealed class Grouping
{
    private static readonly Regex Variant = new(@"_[vlo]\d", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Separator = new(@"[^0-9A-Za-z]+");
    private static readonly Regex Serial = new(@"\d+$");
    private static readonly Regex IndexName = new(@"^[0-9A-Z]{2}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly List<Dictionary<string, IReadOnlyList<string>>> undo = [];
    private readonly Stack<Dictionary<string, IReadOnlyList<string>>> redo = [];
    private Dictionary<string, IReadOnlyList<string>> groups = new(StringComparer.Ordinal);
    private HashSet<string> assigned = new(StringComparer.OrdinalIgnoreCase);

    public Grouping(BmsChart chart, IReadOnlyDictionary<string, IReadOnlyList<string>>? previousAssignments = null)
    {
        Chart = chart;
        var automatic = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        if (!chart.Keysounds.Values.All(sound => IndexName.IsMatch(sound.Stem)))
        {
            automatic = chart.Keysounds.Values.GroupBy(sound => Family(sound.Stem))
                .Where(family => family.Key is not null && family.Count() >= 2)
                .ToDictionary(family => family.Key!, family => family.Select(sound => sound.Id).ToList());
        }

        if (previousAssignments is not null)
        {
            foreach (var members in automatic.Values)
                members.RemoveAll(previousAssignments.ContainsKey);
            foreach (var (id, names) in previousAssignments)
            {
                if (!chart.Keysounds.ContainsKey(id))
                    continue;
                foreach (var name in names)
                {
                    if (!automatic.TryGetValue(name, out var members))
                        automatic.Add(name, members = []);
                    members.Add(id);
                }
            }
        }

        var nonempty = automatic.Where(group => group.Value.Count > 0)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)group.Value.ToArray());
        if (nonempty.Count > 0)
            Commit(nonempty);
    }

    public BmsChart Chart { get; }
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Groups => groups;
    public IEnumerable<Keysound> Remaining => Chart.Keysounds.Values.Where(sound => !assigned.Contains(sound.Id));
    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;

    public bool Undo()
    {
        if (!CanUndo)
            return false;
        redo.Push(groups);
        Apply(undo[^1]);
        undo.RemoveAt(undo.Count - 1);
        return true;
    }

    public bool Redo()
    {
        if (!CanRedo)
            return false;
        Remember();
        Apply(redo.Pop());
        return true;
    }

    public bool GroupBySearch(string query)
    {
        query = query.Trim();
        return query.Length > 0 && Move(Remaining.Where(sound => sound.Stem.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(sound => sound.Id), query);
    }

    public bool GroupRemaining()
    {
        var name = "remaining_group";
        while (groups.ContainsKey(name))
            name += ".1";
        return Move(Remaining.Select(sound => sound.Id), name);
    }

    public bool Move(IEnumerable<string> ids, string target)
    {
        var selected = ids.Where(Chart.Keysounds.ContainsKey).Select(id => Chart.Keysounds[id].Id).Distinct().ToArray();
        if (selected.Length == 0 || string.IsNullOrWhiteSpace(target))
            return false;

        var existing = groups.GetValueOrDefault(target) ?? [];
        var next = RemoveIds(selected.ToHashSet(), name => name != target);
        var members = existing.Concat(selected).Distinct().ToArray();
        if (members.Length == existing.Count && next.All(entry => ReferenceEquals(entry.Value, groups[entry.Key])) && next.Count == groups.Count)
            return false;
        next[target] = members;
        Commit(next);
        return true;
    }

    public bool Remove(string group, IEnumerable<string> ids)
    {
        var selected = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!groups.TryGetValue(group, out var members) || !members.Any(selected.Contains))
            return false;
        Commit(RemoveIds(selected, name => name == group));
        return true;
    }

    public bool Disband(IEnumerable<string> names)
    {
        var removed = names.ToHashSet(StringComparer.Ordinal);
        var next = groups.Where(entry => !removed.Contains(entry.Key)).ToDictionary();
        if (next.Count == groups.Count)
            return false;
        Commit(next);
        return true;
    }

    public bool Merge(IEnumerable<string> names, string target)
    {
        var sources = names.Where(groups.ContainsKey).ToHashSet(StringComparer.Ordinal);
        if (sources.Count == 0 || string.IsNullOrWhiteSpace(target) || (sources.Count == 1 && sources.Contains(target)))
            return false;
        var next = groups.Where(entry => !sources.Contains(entry.Key)).ToDictionary();
        var existing = next.GetValueOrDefault(target) ?? [];
        next[target] = existing.Concat(groups.Where(entry => sources.Contains(entry.Key)).SelectMany(entry => entry.Value)).Distinct().ToArray();
        Commit(next);
        return true;
    }

    public void Import(string path)
    {
        using var stream = File.OpenRead(path);
        var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)
            ?? throw new InvalidDataException("The file must contain a group object.");
        var next = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var (name, entries) in data)
        {
            if (entries is null || string.IsNullOrWhiteSpace(name))
                throw new InvalidDataException($"Invalid group: {name}");

            var ids = new List<string>();
            foreach (var (id, audioPath) in entries)
            {
                if (!Chart.Keysounds.TryGetValue(id, out var sound))
                    throw new InvalidDataException($"This chart does not contain keysound ID [{id}].");
                if (audioPath is null || !string.Equals(BmsChart.FileName(audioPath), sound.Name, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"The filename for keysound ID [{id}] does not match {sound.Name}.");
                ids.Add(sound.Id);
            }
            if (ids.Count > 0)
                next.Add(name, ids.Distinct().ToArray());
        }
        Commit(next);
    }

    public void Export(string path)
    {
        var data = groups.ToDictionary(group => group.Key, group => group.Value.ToDictionary(id => id, id =>
        {
            var audioPath = Chart.Keysounds[id].Path;
            var relative = Path.GetRelativePath(Chart.Directory, audioPath);
            return relative == ".." || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                ? audioPath : relative;
        }));
        AtomicFile.Write(path, stream => JsonSerializer.Serialize(stream, data, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }));
    }

    private static string? Family(string stem)
    {
        var variant = Variant.Match(stem);
        if (variant.Success)
        {
            var prefix = stem[..variant.Index].Trim(' ', '_', '-', '#');
            return prefix.Length >= 2 && prefix.Any(char.IsLetter) ? prefix : null;
        }

        var parts = new List<string>();
        foreach (var part in Separator.Replace(stem, "_").Split('_', StringSplitOptions.RemoveEmptyEntries))
        {
            if (parts.Count > 0 && part.All(char.IsAsciiDigit))
                break;
            parts.Add(part);
        }
        if (parts.Count == 0)
            return null;
        var last = Serial.Replace(parts[^1], "");
        if (last.Length >= 2 && last.Any(char.IsLetter))
            parts[^1] = last;
        var family = string.Join('_', parts);
        return family.Length >= 2 && family.Any(char.IsLetter) ? family : null;
    }

    private Dictionary<string, IReadOnlyList<string>> RemoveIds(HashSet<string> ids, Func<string, bool> from)
    {
        var next = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var (name, entries) in groups)
        {
            var members = from(name) && entries.Any(ids.Contains) ? entries.Where(id => !ids.Contains(id)).ToArray() : entries;
            if (members.Count > 0)
                next.Add(name, members);
        }
        return next;
    }

    private void Commit(Dictionary<string, IReadOnlyList<string>> next)
    {
        Remember();
        redo.Clear();
        Apply(next);
    }

    private void Remember()
    {
        if (undo.Count == 100)
            undo.RemoveAt(0);
        undo.Add(groups);
    }

    private void Apply(Dictionary<string, IReadOnlyList<string>> next)
    {
        groups = next;
        assigned = next.Values.SelectMany(ids => ids).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
