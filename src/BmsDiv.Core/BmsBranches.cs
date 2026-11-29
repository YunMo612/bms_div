using System.Globalization;
using System.Text.RegularExpressions;

namespace BmsDiv.Core;

internal sealed class BmsBranches
{
    private static readonly Regex Command = new(
        @"^\s*#(RANDOM|SETRANDOM|ENDRANDOM|IF|ELSEIF|ELSE|ENDIF)(?=\s|$)(?:\s+(\S+))?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly Dictionary<int, Directive> directives = [];
    private readonly List<BmsRandomBlock> blocks = [];
    private readonly int[] caseLabels;

    private sealed record Directive(string Name, int? Value, BmsRandomBlock? Block);
    private sealed record RandomScope(int Value, int ConditionDepth);

    private sealed class Condition(int value, bool parentActive, int line)
    {
        private bool matched, hasElse;
        public int Line { get; } = line;
        public bool Active { get; private set; }

        public void Select(int? label, int sourceLine)
        {
            if (hasElse)
                throw Error(sourceLine, "No branch can follow #ELSE.");
            var selected = !matched && (label is null || value == label);
            Active = parentActive && selected;
            matched |= selected;
            hasElse = label is null;
        }
    }

    public BmsBranches(string[] lines)
    {
        for (var index = 0; index < lines.Length; index++)
        {
            var match = Command.Match(lines[index]);
            if (!match.Success)
                continue;

            var name = match.Groups[1].Value.ToUpperInvariant();
            int? value = int.TryParse(match.Groups[2].ValueSpan, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                ? number : null;
            BmsRandomBlock? block = null;
            if (name == "RANDOM" && value is > 0)
            {
                block = new(blocks.Count + 1, index + 1, value.Value);
                blocks.Add(block);
            }
            directives.Add(index, new(name, value, block));
        }
        Blocks = blocks.AsReadOnly();
        caseLabels = directives.Values.Where(directive => (directive.Name is "IF" or "ELSEIF") && directive.Value is > 0)
            .Select(directive => directive.Value!.Value).Distinct().Order().ToArray();
    }

    public bool HasDirectives => directives.Count > 0;
    public IReadOnlyList<BmsRandomBlock> Blocks { get; }

    public int[] Choices(BmsRandomBlock block, int previous)
    {
        if (block.Maximum <= 128)
            return Enumerable.Range(1, block.Maximum).ToArray();

        // Values with no matching #IF label take the same fallback path.
        var labels = caseLabels.TakeWhile(value => value <= block.Maximum).ToList();
        var fallback = 1L;
        foreach (var label in labels)
        {
            if (label != fallback)
                break;
            fallback++;
        }
        if (fallback <= block.Maximum)
            labels.Add((int)fallback);
        if (previous > 0 && previous <= block.Maximum && !labels.Contains(previous))
            labels.Add(previous);
        labels.Sort();
        return labels.ToArray();
    }

    public IEnumerable<(string Text, int Number)> Resolve(string[] lines, IReadOnlyDictionary<int, int>? choices,
        List<BmsBranchSelection> selections)
    {
        if (choices is not null)
        {
            foreach (var (index, value) in choices)
            {
                if (index < 1 || index > blocks.Count)
                    throw new InvalidDataException($"The chart has no #RANDOM block {index}.");
                var block = blocks[index - 1];
                if (value < 1 || value > block.Maximum)
                    throw Error(block.Line, $"Block {index} expects a value from 1 to {block.Maximum}.");
            }
        }

        var scopes = new Stack<RandomScope>();
        var conditions = new Stack<Condition>();
        for (var index = 0; index < lines.Length; index++)
        {
            var line = index + 1;
            var active = !conditions.TryPeek(out var parent) || parent.Active;
            if (!directives.TryGetValue(index, out var directive))
            {
                if (active)
                    yield return (lines[index], line);
                continue;
            }

            var (name, value, block) = directive;
            switch (name)
            {
                case "RANDOM":
                    if (block is null)
                        throw Error(line, "#RANDOM requires a positive integer.");
                    var pick = 0;
                    if (active)
                    {
                        pick = choices is not null && choices.TryGetValue(block.Index, out var chosen)
                            ? chosen : (int)Random.Shared.NextInt64(1, (long)block.Maximum + 1);
                        selections.Add(new(block, pick));
                    }
                    scopes.Push(new(pick, conditions.Count));
                    break;
                case "SETRANDOM":
                    scopes.Push(new(Argument(), conditions.Count));
                    break;
                case "ENDRANDOM":
                    if (!scopes.TryPeek(out var scope) || scope.ConditionDepth != conditions.Count)
                        throw Error(line, "#ENDRANDOM has no matching #RANDOM at this level.");
                    scopes.Pop();
                    break;
                case "IF":
                    if (!scopes.TryPeek(out var random))
                        throw Error(line, "#IF requires a preceding #RANDOM or #SETRANDOM.");
                    var condition = new Condition(random.Value, active, line);
                    condition.Select(Argument(), line);
                    conditions.Push(condition);
                    break;
                case "ELSEIF":
                case "ELSE":
                case "ENDIF":
                    if (parent is null)
                        throw Error(line, $"#{name} has no matching #IF.");
                    // An implicit end to a local #RANDOM is also allowed when leaving its branch.
                    while (scopes.TryPeek(out var local) && local.ConditionDepth == conditions.Count)
                        scopes.Pop();
                    if (name == "ENDIF")
                        conditions.Pop();
                    else
                        parent.Select(name == "ELSE" ? null : Argument(), line);
                    break;
            }

            int Argument() => value ?? throw Error(line, $"#{name} requires an integer.");
        }

        if (conditions.TryPeek(out var incomplete))
            throw Error(incomplete.Line, "#IF has no matching #ENDIF.");
    }

    private static InvalidDataException Error(int line, string message) => new($"Line {line}: {message}");
}
