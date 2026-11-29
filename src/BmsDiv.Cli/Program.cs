using System.Globalization;
using System.Text;
using BmsDiv.Core;

Console.OutputEncoding = Encoding.UTF8;
var language = Environment.GetEnvironmentVariable("BMS_DIV_LANG") ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

string T(string zh, string ja, string en) => language switch { "zh" => zh, "ja" => ja, _ => en };

try
{
    var files = new List<string>();
    string? format = null, output = null, rpp = null;
    var includeMidi = false;
    var resolveBranches = false;
    var branches = new Dictionary<int, int>();
    var help = args.Length == 0;
    var version = false;
    var positional = false;
    for (var index = 0; index < args.Length; index++)
    {
        var option = args[index];
        string Value() => ++index < args.Length ? args[index] : throw new ArgumentException($"Missing value for {option}.");

        if (positional || !option.StartsWith('-'))
            files.Add(option);
        else
        {
            switch (option)
            {
                case "--": positional = true; break;
                case "-h": case "--help": help = true; break;
                case "--version": version = true; break;
                case "-o": case "--output": format = Value().ToLowerInvariant(); break;
                case "--out": output = Value(); break;
                case "--rpp2midi": rpp = Value(); break;
                case "--midi": includeMidi = true; break;
                case "--parse-branches": resolveBranches = true; break;
                case "--branch":
                    var pair = Value().Split('=', 2);
                    if (pair.Length != 2 || !int.TryParse(pair[0], NumberStyles.None, CultureInfo.InvariantCulture, out var block)
                        || !int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out var choice)
                        || block < 1 || choice < 1)
                        throw new ArgumentException("--branch expects BLOCK=VALUE with positive integers.");
                    if (!branches.TryAdd(block, choice))
                        throw new ArgumentException($"Multiple values were supplied for #RANDOM block {block}.");
                    resolveBranches = true;
                    break;
                case "--lang":
                    language = Value().ToLowerInvariant();
                    if (language is not ("zh" or "ja" or "en"))
                        throw new ArgumentException("--lang expects zh, ja, or en.");
                    break;
                default: throw new ArgumentException($"Unknown option {option}.");
            }
        }
    }
    if (version)
    {
        Console.WriteLine($"BMS_div .NET {typeof(Program).Assembly.GetName().Version?.ToString(3)}");
        return 0;
    }
    if (help)
    {
        Console.WriteLine(T("用法", "使い方", "Usage"));
        Console.WriteLine("""
            BmsDiv.Cli <chart.bms> [groups.json] [-o bms|rpp|dawproject|mid] [--midi] [--out PATH]
                [--parse-branches] [--branch BLOCK=VALUE ...]
            BmsDiv.Cli --rpp2midi <project.rpp> [--out PATH]
            BmsDiv.Cli [--lang zh|ja|en] [--help|--version]
            """);
        return 0;
    }
    if (rpp is not null)
    {
        if (files.Count != 0 || format is not null || includeMidi || resolveBranches)
            throw new ArgumentException("--rpp2midi only takes an input RPP and optional --out.");
        Print(BmsExports.AddMidiToRpp(rpp, output));
        return 0;
    }
    if (files.Count > 2)
        throw new ArgumentException("Expected a chart and an optional group JSON file.");
    if (format is not (null or "bms" or "rpp" or "dawproject" or "mid"))
        throw new ArgumentException("-o expects bms, rpp, dawproject, or mid.");
    if (output is not null && format is null)
        throw new ArgumentException("--out requires an export format.");
    if (files.Count == 0)
    {
        if (format is not null || resolveBranches)
            throw new ArgumentException("A BMS file is required for export or branch parsing.");
        Console.WriteLine($"BMS_DIV_LANG={language}");
        return 0;
    }

    var chart = BmsChart.Load(files[0], resolveBranches, branches);
    if (chart.HasBranches)
    {
        if (chart.BranchesResolved)
        {
            var selections = string.Join(", ", chart.BranchSelections.Select(selection => $"{selection.Block.Index}={selection.Value}"));
            Console.WriteLine(T("已解析差分", "分岐を解析しました", "Resolved chart branches")
                + (selections.Length > 0 ? $" · {selections}" : ""));
        }
        else
            Console.WriteLine(T("原样保留全部分支", "すべての分岐をそのまま保持", "All chart branches kept as written"));
    }
    var groups = new Grouping(chart);
    var stats = Midi.Inspect(chart);
    Console.WriteLine(T($"可转 MIDI 键音 {stats.Timed}/{stats.Total}，跳过 one-shot {stats.OneShots} 个",
        $"MIDI 変換可能 {stats.Timed}/{stats.Total}、ワンショット {stats.OneShots} 件を除外",
        $"MIDI: {stats.Timed}/{stats.Total} keysounds convertible, {stats.OneShots} one-shots skipped"));
    if (files.Count == 2)
    {
        groups.Import(Path.GetFullPath(files[1], chart.Directory));
        Console.WriteLine(T($"已导入 {groups.Groups.Count} 个分组", $"{groups.Groups.Count} グループを読み込みました",
            $"Imported {groups.Groups.Count} groups"));
    }
    switch (format)
    {
        case "bms":
            foreach (var path in BmsExports.WriteBms(groups, output))
                Print(new(path));
            break;
        case "rpp": Print(BmsExports.WriteRpp(groups, output, includeMidi)); break;
        case "dawproject": Print(BmsExports.WriteDawProject(groups, output)); break;
        case "mid": Print(BmsExports.WriteMidi(groups, output)); break;
        default:
            Console.WriteLine(T($"已加载 {chart.Path}", $"読み込み完了 {chart.Path}", $"Loaded {chart.Path}"));
            Console.WriteLine($"{chart.Encoding.WebName} · BPM {chart.InitialBpm:g} · WAV {chart.Keysounds.Count}");
            Console.WriteLine(T($"分组 {groups.Groups.Count}", $"グループ {groups.Groups.Count}", $"Groups {groups.Groups.Count}"));
            break;
    }
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(T("失败", "失敗", "Error") + " · " + error.Message);
    return 1;
}

void Print(ExportResult result)
{
    Console.WriteLine(T($"已写入 {result.Path}", $"出力完了 {result.Path}", $"Written {result.Path}"));
    if (result.Tracks > 0)
        Console.WriteLine(T($"MIDI 轨 {result.Tracks} 条，音符 {result.Notes} 个",
            $"MIDI トラック {result.Tracks} 件、ノート {result.Notes} 音", $"MIDI tracks {result.Tracks}, notes {result.Notes}"));
    foreach (var warning in result.Warnings ?? [])
        Console.Error.WriteLine(T("跳过音源", "音源をスキップ", "Skipped audio") + " · " + warning);
}
