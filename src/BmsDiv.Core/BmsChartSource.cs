using System.Text;
using System.Text.RegularExpressions;

namespace BmsDiv.Core;

public sealed record BmsRandomBlock(int Index, int Line, int Maximum);
public sealed record BmsBranchSelection(BmsRandomBlock Block, int Value);

public sealed class BmsChartSource
{
    private readonly BmsBranches branches;

    internal BmsChartSource(string path, string text, Encoding encoding, BmsAudioFiles audioFiles)
    {
        Path = path;
        Encoding = encoding;
        AudioFiles = audioFiles;
        NewLine = Regex.Match(text, @"\r\n|\r|\n") is { Success: true } lineBreak ? lineBreak.Value : "\n";
        Lines = Regex.Split(text, @"\r\n|\r|\n");
        branches = new(Lines);
    }

    public string Path { get; }
    public bool HasBranches => branches.HasDirectives;
    public IReadOnlyList<BmsRandomBlock> RandomBlocks => branches.Blocks;
    internal string[] Lines { get; }
    internal string NewLine { get; }
    public Encoding Encoding { get; }
    internal BmsAudioFiles AudioFiles { get; }

    public BmsChartSource ReadVariant(string path) => BmsChart.ReadSource(path, AudioFiles);

    public IReadOnlyList<int> BranchChoices(BmsRandomBlock block, int previous = 0) => branches.Choices(block, previous);

    public BmsChart Parse(bool resolveBranches = false, IReadOnlyDictionary<int, int>? choices = null)
    {
        resolveBranches |= choices is { Count: > 0 };
        var selections = new List<BmsBranchSelection>();
        var lines = resolveBranches
            ? branches.Resolve(Lines, choices, selections)
            : Lines.Select((text, index) => (text, index + 1));
        return new(this, lines, resolveBranches && HasBranches, selections.AsReadOnly());
    }
}
