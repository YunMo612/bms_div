<p align="center">
  <a href="#zh">简体中文</a> · <a href="#ja">日本語</a> · <a href="#en">English</a>
</p>

# BMS_div

<a id="zh"></a>

## 简体中文

### 项目简介

BMS_div 是一款基于 .NET 10 和 WinUI 3 的 Windows 键音整理工具。打开 BMS、BME、BML 或 PMS 谱面后，可以按文件名自动分组，试听键音、调整分组，再导出分组谱面或 DAW 工程。

### 主要功能

- 按文件名自动分组，或通过关键词和多选手动移动键音。支持重命名、合并、解散分组以及撤销和重做。
- 通过「分组配置」导入和导出 JSON，支持原 Python 版生成的分组配置。
- 导出分组 BMS，保留源谱面编码和素材路径。每个分组写成一个 BMS 文件，保存在源谱面旁边。
- 导出 REAPER `.rpp` 工程，保留分组和键音时间轴，可勾选「RPP 附带 MIDI 轨」。
- 导出 `.dawproject`，将分组、键音时间轴和可读取的音频打包进工程。
- 从 Mid2BMS 文件名还原 MIDI，支持单独导出 SMF Type 1 的 `.mid`，也能给已有的 RPP 补 MIDI 轨。
- 在窗口右上角切换简体中文、日本語或 English。

### 系统要求与启动

桌面版面向 Windows x64，最低目标为 Windows 10 2004（19041）。解压自包含发行包后，双击 `BmsDiv.exe`。移动或分发时请保留可执行文件同目录的运行时文件。

如果从源码运行，需要 .NET 10 SDK。在仓库根目录执行：

```powershell
dotnet run --project src/BmsDiv.App -c Release
```

### GUI 快捷操作

| 操作 | 用法 |
| --- | --- |
| 打开谱面 | `Ctrl+O`，或把谱面文件拖进窗口 |
| 将搜索匹配项分组 | 在搜索框按 `Enter` |
| 撤销／重做 | `Ctrl+Z`／`Ctrl+Y` |
| 重命名分组 | 选中一个分组后按 `F2` |
| 解散分组 | 在分组列表选中分组后按 `Delete` |
| 预览键音 | 左键单击键音 |
| 填入并编辑搜索词 | 中键单击键音以填入文件名主体，再按 `Backspace` 逐段删除后缀 |
| 管理选中项 | 右键键音可移动或移出分组，右键分组可重命名、合并或解散 |

### 命令行与 MIDI

[命令行示例](#cli)涵盖加载谱面、导入 JSON、四种导出格式和给已有 RPP 补 MIDI 轨。相对的 JSON 路径以谱面目录为基准。省略 `--out` 时，导出文件保存在输入文件旁边。分组 BMS 和 REAPER 导出需要至少一个分组。

[MIDI 文件名规则](#midi)适用于 RPP 内的 MIDI 轨和单独导出的 `.mid`。每个包含可还原音符的分组各生成一条 MIDI 轨，未分组的可还原键音放在 `ungrouped` 轨。缺少时值的 one-shot 会跳过。谱面中没有带时值的 Mid2BMS 键音名称时，两项 MIDI 导出选项会置灰。

---

<a id="ja"></a>

## 日本語

### プロジェクト概要

BMS_div は .NET 10 と WinUI 3 で作られた Windows 用のキー音整理ツールです。BMS・BME・BML・PMS 譜面を開き、キー音のファイル名で自動分類し、試聴しながらグループを編集できます。

### 主な機能

- ファイル名による自動分類のほか、キーワード検索や複数選択でキー音を移動できます。グループの名前変更、統合、解除、元に戻す操作とやり直しに対応します。
- グループ設定を JSON で読み込み・出力できます。旧 Python 版で作成した設定も読み込めます。
- 元の文字コードと素材パスを保ったまま、グループ別 BMS を元の譜面と同じフォルダーに出力できます。
- グループとキー音の配置を保持した REAPER `.rpp` や、音声を同梱した `.dawproject` を出力できます。
- Mid2BMS のファイル名から MIDI を復元し、REAPER プロジェクトの MIDI トラック、または SMF Type 1 の `.mid` として出力できます。
- ウィンドウ右上で简体中文・日本語・Englishを切り替えられます。

### 必要環境と起動

デスクトップ版は Windows 10 2004（19041）以降の Windows x64 を対象としています。自己完結型の配布ファイルを展開し、`BmsDiv.exe` を実行します。移動や配布の際は、同じフォルダーにあるランタイムファイルも含めてください。

ソースから実行するには .NET 10 SDK が必要です。リポジトリのルートで実行します。

```powershell
dotnet run --project src/BmsDiv.App -c Release
```

### GUI のショートカット

| 操作 | 入力 |
| --- | --- |
| 譜面を開く | `Ctrl+O`、またはファイルをウィンドウにドロップ |
| 検索結果をグループ化 | 検索欄で `Enter` |
| 元に戻す／やり直し | `Ctrl+Z`／`Ctrl+Y` |
| グループの名前変更 | グループを1つ選択して `F2` |
| グループの解除 | グループ一覧で選択して `Delete` |
| キー音の試聴 | キー音を左クリック |
| ファイル名で検索 | キー音を中クリックして拡張子を除いた名前を入力し、`Backspace` で末尾を区切りごとに削除 |
| 選択項目の操作 | キー音またはグループを右クリック |

### CLI と MIDI

[コマンド例](#cli)には、譜面と JSON の読み込み、各形式への出力、既存の RPP への MIDI トラック追加が含まれます。相対パスの JSON は譜面のフォルダーを基準に読み込みます。`--out` を省略すると入力ファイルと同じフォルダーに出力します。グループ別 BMS と REAPER の出力にはグループが1つ以上必要です。

[MIDI のファイル名規則](#midi)を満たし、音価を含むキー音が対象です。変換できる音符を含むグループごとに MIDI トラックを作成し、未分類の音符は `ungrouped` トラックにまとめます。音価のないワンショットは除外します。該当するキー音名が譜面にない場合、GUI の MIDI 出力項目は無効になります。

---

<a id="en"></a>

## English

### Project overview

BMS_div is a Windows desktop tool built with .NET 10 and WinUI 3. Open a BMS, BME, BML, or PMS chart to group keysounds by filename, preview them, and export the arrangement as split charts or a DAW project.

### Features

- Group keysounds automatically or make selections using keyword search. Move sounds, rename, merge, and disband groups, and undo or redo grouping edits.
- Import and export group configurations as JSON. The app can read configurations created by the original Python version.
- Export one BMS file per group beside the source chart, preserving its encoding and asset paths.
- Export REAPER `.rpp` projects with the original keysound placement and optional MIDI tracks.
- Export `.dawproject` archives with groups, timing, and embedded audio.
- Rebuild MIDI from Mid2BMS filenames as a standalone SMF Type 1 `.mid`, or add MIDI tracks to an existing RPP.
- Switch between Simplified Chinese, Japanese, and English from the upper-right corner.

### Requirements and startup

The desktop build targets Windows x64 with Windows 10 version 2004 (build 19041) as the minimum. Extract the self-contained release and open `BmsDiv.exe`. Keep the runtime files together with the executable when moving or distributing the app.

To run from source, install the .NET 10 SDK and run this command from the repository root.

```powershell
dotnet run --project src/BmsDiv.App -c Release
```

### GUI shortcuts

| Action | Input |
| --- | --- |
| Open a chart | `Ctrl+O`, or drop the chart onto the window |
| Group search matches | `Enter` in the search box |
| Undo or redo grouping | `Ctrl+Z` or `Ctrl+Y` |
| Rename a group | Select one group and press `F2` |
| Disband groups | Select groups in the group list and press `Delete` |
| Preview a keysound | Left-click the keysound |
| Fill and edit the search term | Middle-click a keysound to fill in its filename stem, then press `Backspace` to remove one suffix segment at a time |
| Manage a selection | Right-click a keysound or group |

### CLI and MIDI

The [CLI examples](#cli) cover loading charts, importing JSON, exporting all four formats, and adding MIDI to an existing RPP. Relative JSON paths resolve from the chart folder. Without `--out`, exports are saved beside the input. Grouped BMS and REAPER exports require at least one group.

The [MIDI filename format](#midi) applies to both standalone `.mid` files and RPP MIDI tracks. Export creates a track for each group with convertible notes and an `ungrouped` track for any remaining convertible notes. One-shots with no duration in the filename are skipped. The GUI enables MIDI export options when the chart has at least one Mid2BMS keysound name with a note length.

---

<a id="build"></a>

## 构建与发布 · ビルドと発行 · Build and publish

```powershell
dotnet build BmsDiv.slnx -c Release
dotnet publish src/BmsDiv.App -c Release -r win-x64 --self-contained true -o dist/win-x64
dotnet publish src/BmsDiv.Cli -c Release -r win-x64 --self-contained true -o dist/cli-win-x64
```

| 版本 / Edition | 可执行文件 / Executable |
| --- | --- |
| 桌面版 / デスクトップ版 / Desktop | `dist/win-x64/BmsDiv.exe` |
| 命令行版 / CLI 版 / CLI | `dist/cli-win-x64/BmsDiv.Cli.exe` |

<a id="cli"></a>

## 命令行示例 · コマンド例 · CLI examples

在仓库根目录运行以下命令。使用源码时，将 `.\dist\cli-win-x64\BmsDiv.Cli.exe` 换成 `dotnet run --project src/BmsDiv.Cli --`。

リポジトリのルートで実行します。ソースから実行する場合は、実行ファイルを `dotnet run --project src/BmsDiv.Cli --` に置き換えます。

Run these commands from the repository root. To run from source, replace the executable with `dotnet run --project src/BmsDiv.Cli --`.

```powershell
# 读取谱面 / 譜面の読み込み / Inspect a chart
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms"

# 分组 BMS / グループ別 BMS / Grouped BMS
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" groups.json -o bms

# REAPER / REAPER + MIDI
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" groups.json -o rpp
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" groups.json -o rpp --midi

# DAWproject / MIDI
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" -o dawproject --out "path/to/project.dawproject"
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" groups.json -o mid

# 给已有 RPP 补 MIDI 轨 / 既存の RPP に MIDI を追加 / Add MIDI to an existing RPP
.\dist\cli-win-x64\BmsDiv.Cli.exe --rpp2midi "path/to/project.rpp" --out "path/to/project_midi.rpp"

# 语言、帮助和版本 / 言語・ヘルプ・バージョン / Language, help, and version
.\dist\cli-win-x64\BmsDiv.Cli.exe --lang zh --help
.\dist\cli-win-x64\BmsDiv.Cli.exe --version
```

`--lang` / `BMS_DIV_LANG` → `zh` / `ja` / `en`

<a id="midi"></a>

## Mid2BMS 文件名 · ファイル名 · Filenames

```text
<mode>_<Track>_v<Vel>l<Den>[-<Num>]o<Oct><Note>
b_07_v77l16o2ap.wav
```

| 字段 / 項目 / Field | 含义 / 意味 / Meaning |
| --- | --- |
| `mode` | `b` / `r` / `p` |
| `Vel` | 力度 / ベロシティ / MIDI velocity |
| `Den`, `Num` | `4 × Num ÷ Den` 个四分音符 / 四分音符 / quarter notes，`Num` 默认值 / 既定値 / default `1` |
| `Oct`, `Note` | `o5c` = MIDI 60，`p` = 升号 / シャープ / sharp |

## 致谢 · 謝辞 · Acknowledgments

本项目基于 Nu-E01 开发的原版 BMS_div，在 .NET 10 和 WinUI 3 上重构并更新。感谢 Nu-E01 的开发工作。[原项目 Nu-E01/bms_div](https://github.com/Nu-E01/bms_div/)

本プロジェクトは、Nu-E01 が開発したオリジナルの BMS_div をベースに、.NET 10 と WinUI 3 で再実装し、機能を更新したものです。オリジナルを開発した Nu-E01 に感謝します。

This project is a rewrite and update of Nu-E01’s original BMS_div, built with .NET 10 and WinUI 3. Thanks to Nu-E01 for developing the original.

[MIT License](LICENSE)
