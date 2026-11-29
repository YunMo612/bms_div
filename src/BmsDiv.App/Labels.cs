using System.Globalization;

namespace BmsDiv.App;

internal sealed class Labels
{
    public string Language { get; set; } = Environment.GetEnvironmentVariable("BMS_DIV_LANG")?.ToLowerInvariant()
        ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    private static readonly Dictionary<string, (string Zh, string Ja, string En)> Text = new()
    {
        ["Workspace"] = ("谱面分组", "譜面のグループ分け", "Chart groups"),
        ["Open"] = ("打开谱面", "譜面を開く", "Open chart"),
        ["NoChart"] = ("尚未打开谱面", "譜面が開かれていません", "No chart open"),
        ["Drop"] = ("将 BMS、BME、BML 或 PMS 文件拖到窗口", "BMS・BME・BML・PMS ファイルをここにドロップ", "Drop a BMS, BME, BML or PMS file here"),
        ["ChartSummary"] = ("{0} 个键音 · BPM {1:g} · {2}", "{0} キー音 · BPM {1:g} · {2}", "{0} keysounds · BPM {1:g} · {2}"),
        ["Language"] = ("界面语言", "表示言語", "Language"),
        ["Config"] = ("分组配置", "グループ設定", "Group config"),
        ["Import"] = ("导入 JSON", "JSON を読み込む", "Import JSON"),
        ["ExportJson"] = ("导出 JSON", "JSON を出力", "Export JSON"),
        ["Search"] = ("按键音文件名搜索", "キー音のファイル名で検索", "Search keysound names"),
        ["GroupMatches"] = ("将匹配项分组", "一致する音源をまとめる", "Group matches"),
        ["GroupRemaining"] = ("剩余键音分一组", "残りをまとめる", "Group remaining"),
        ["Undo"] = ("撤销（Ctrl+Z）", "元に戻す（Ctrl+Z）", "Undo (Ctrl+Z)"),
        ["Redo"] = ("重做（Ctrl+Y）", "やり直し（Ctrl+Y）", "Redo (Ctrl+Y)"),
        ["Pending"] = ("待分组", "未分類", "Ungrouped"),
        ["Groups"] = ("分组", "グループ", "Groups"),
        ["Detail"] = ("组内键音", "グループ内のキー音", "Group keysounds"),
        ["NoMatches"] = ("没有匹配的键音", "一致するキー音がありません", "No matching keysounds"),
        ["AllGrouped"] = ("所有键音已分组", "すべてのキー音を分類済みです", "All keysounds are grouped"),
        ["NoGroups"] = ("从待分组列表选择键音，或搜索后创建分组", "未分類のキー音を選択するか、検索してグループを作成", "Select ungrouped keysounds or search to create a group"),
        ["SelectGroup"] = ("选择一个分组以查看组内键音", "グループを選択するとキー音を表示します", "Select a group to view its keysounds"),
        ["Actions"] = ("管理分组", "グループ操作", "Group actions"),
        ["Move"] = ("移动到…", "移動…", "Move to…"),
        ["NewGroup"] = ("移入新组", "新しいグループへ移動", "Move to new group"),
        ["ExistingGroup"] = ("移入现有组", "既存のグループへ移動", "Move to existing group"),
        ["Remove"] = ("移出本组", "グループから外す", "Remove"),
        ["Rename"] = ("重命名", "名前を変更", "Rename"),
        ["Merge"] = ("合并分组", "グループを統合", "Merge groups"),
        ["Disband"] = ("解散分组", "グループを解除", "Disband groups"),
        ["GroupName"] = ("组名", "グループ名", "Group name"),
        ["Confirm"] = ("确定", "確認", "Confirm"),
        ["Cancel"] = ("取消", "キャンセル", "Cancel"),
        ["Export"] = ("导出", "出力", "Export"),
        ["ExportBms"] = ("分组 BMS", "グループ別 BMS", "Grouped BMS"),
        ["IncludeMidi"] = ("RPP 附带 MIDI 轨", "RPP に MIDI トラックを含める", "Include MIDI in RPP"),
        ["NoMidi"] = ("没有带时值的 Mid2BMS 键音", "音価付きの Mid2BMS キー音がありません", "No Mid2BMS keysounds with note lengths"),
        ["MidiStats"] = ("MIDI 可还原 {0}/{1} 个键音 · 跳过 {2} 个 one-shot",
            "MIDI 化 {0}/{1} キー音 · ワンショット {2} 件は除外", "MIDI: {0}/{1} keysounds · {2} one-shots skipped"),
        ["NoChartSounds"] = ("谱面没有定义键音", "譜面にキー音の定義がありません", "This chart defines no keysounds"),
        ["Loading"] = ("正在读取谱面…", "譜面を読み込み中…", "Opening chart…"),
        ["Working"] = ("正在处理…", "処理中…", "Working…"),
        ["Ready"] = ("就绪", "準備完了", "Ready"),
        ["Saved"] = ("已导出", "出力完了", "Export complete"),
        ["SavedBms"] = ("已导出 {0} 个谱面到 {1}", "{0} 件の譜面を {1} に出力しました", "Exported {0} charts to {1}"),
        ["SavedMidi"] = ("{0} 条 MIDI 轨 · {1} 个音符", "MIDI {0} トラック · {1} ノート", "{0} MIDI tracks · {1} notes"),
        ["Skipped"] = ("跳过了 {0} 个缺失或无法读取的音源", "見つからないか読み取れない音源を {0} 件除外しました", "Skipped {0} missing or unreadable audio files"),
        ["Imported"] = ("已导入 {0} 个分组", "{0} グループを読み込みました", "Imported {0} groups"),
        ["Error"] = ("操作失败", "操作に失敗しました", "Operation failed"),
        ["PreviewError"] = ("无法预览音频", "音声を再生できません", "Could not preview audio"),
        ["PreviewChart"] = ("预览整谱", "譜面全体を試聴", "Preview full chart"),
        ["PreparingChartPreview"] = ("正在合成谱面音频…", "譜面の音声を準備しています…", "Preparing chart audio…"),
        ["CloseChartPreview"] = ("关闭整谱预览", "譜面の試聴を閉じる", "Close chart preview"),
        ["ChartBranches"] = ("选择谱面差分", "譜面の分岐を選択", "Choose chart branches"),
        ["ChartVariant"] = ("谱面难度", "譜面の難易度", "Chart difficulty"),
        ["SwitchVariants"] = ("切换差分", "譜面を切り替え", "Switch chart variant"),
        ["BranchHelp"] = ("从下拉列表选择各区块的分支，也可以选择随机。",
            "各区画の分岐を一覧から選ぶか、ランダムに設定できます。",
            "Pick each branch from the list or choose Random."),
        ["RawBranchesHelp"] = ("原样读取会保留全部分支内容。",
            "そのまま開くと、すべての分岐の内容を保持します。",
            "Opening as written keeps all branch content."),
        ["FixedBranchHelp"] = ("可解析谱面指定的分支，也可原样保留所有分支内容。",
            "譜面で指定された分岐を解析するか、全分岐の内容を保持して開けます。",
            "Resolve the branches specified by the chart or keep all branch content as written."),
        ["RandomBlock"] = ("区块 {0} · 第 {1} 行 · 1–{2}", "区画 {0} · {1} 行目 · 1–{2}", "Block {0} · Line {1} · 1–{2}"),
        ["RandomValue"] = ("随机", "ランダム", "Random"),
        ["ResolveBranches"] = ("解析差分", "分岐を解析", "Resolve branches"),
        ["KeepBranches"] = ("原样读取", "そのまま開く", "Open as written"),
        ["BranchesResolved"] = ("已解析差分", "分岐を解析済み", "Branches resolved"),
        ["BranchesKept"] = ("原样读取", "分岐を保持", "All branches kept"),
        ["ChartType"] = ("BMS 谱面", "BMS 譜面", "BMS chart")
    };

    public string this[string key] => Language switch
    {
        "zh" => Text[key].Zh,
        "ja" => Text[key].Ja,
        _ => Text[key].En
    };

    public string Format(string key, params object[] args) => string.Format(CultureInfo.CurrentCulture, this[key], args);
}
