using System.Collections.Concurrent;

namespace BmsDiv.Core;

internal sealed class BmsAudioFiles(string directory)
{
    private static readonly string[] Extensions = [".wav", ".ogg", ".mp3", ".m4a", ".flac"];
    private readonly ConcurrentDictionary<string, (string Path, bool Exists)> resolved = new(StringComparer.Ordinal);

    public string Directory { get; } = directory;

    public (string Path, bool Exists) Resolve(string definition) => resolved.GetOrAdd(definition, Find);

    private (string Path, bool Exists) Find(string definition)
    {
        var normalized = definition.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        var path = Path.GetFullPath(normalized, Directory);
        if (File.Exists(path))
            return (path, true);
        foreach (var extension in Extensions)
        {
            var alternate = Path.ChangeExtension(path, extension);
            if (alternate != path && File.Exists(alternate))
                return (alternate, true);
        }
        return (path, false);
    }
}
