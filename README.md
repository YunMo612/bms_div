<p align="center">
  <a href="#zh">简体中文</a> · <a href="#ja">日本語</a> · <a href="#en">English</a> · <a href="#benchmark">性能 / Benchmark</a>
</p>

# BMS_div

[Windows x64 下载 · ダウンロード · Download](https://github.com/YunMo612/bms_div/releases/latest)

<a id="zh"></a>

## 简体中文

### 项目简介

BMS_div 是一款基于 .NET 10 和 WinUI 3 的 Windows 键音整理工具。打开 BMS、BME、BML 或 PMS 谱面后，可以按文件名自动分组，试听键音、调整分组，再导出分组谱面或 DAW 工程。

### 主要功能

- 按文件名自动分组，或通过关键词和多选手动移动键音。支持重命名、合并、解散分组以及撤销和重做。
- 单键音试听在后台缓冲并复用输出设备。点击「预览整谱」可试听包含速度变化和停顿的 BGM 与所有键音，支持暂停、停止和跳转。首次预览并行解码音源，再次打开当前谱面的预览会复用合成结果。
- 同目录的同曲谱面可在难度下拉列表中选择。含 `#RANDOM` 或 `#SETRANDOM` 的谱面可选择「解析差分」或「原样读取」，每个随机区块也可直接点选分支。加载后可通过「切换差分」重新选择，相同 ID 和音频文件的键音会保留分组。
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
- キー音の試聴はバックグラウンドでバッファリングします。「譜面全体を試聴」では BPM 変化と停止を含めて BGM とキー音を再生し、一時停止、停止、シークができます。初回は音源を並列処理し、同じ譜面の再試聴では合成結果を再利用します。
- 同じフォルダー内にある同曲の難易度や、`#RANDOM` の分岐は一覧から選べます。「譜面を切り替え」で読み込み後も変更でき、ID と音声ファイルが同じキー音のグループ分けは引き継がれます。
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
- Keysound previews buffer in the background and reuse the output device. **Preview full chart** plays the BGM and all keysounds with chart tempo changes and stops, with pause, stop, and seek controls. The first preview decodes audio in parallel, and reopening it for the current chart reuses the rendered audio.
- Choose a difficulty for the same song from the folder and pick `#RANDOM` branches from dropdowns. Use **Switch chart variant** after loading to choose again. Keysounds with the same ID and audio file keep their group assignments.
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

<a id="benchmark"></a>

## 性能对比 · 性能比較 · Benchmark

`[Clue]Random / _random_d4.bms`，Windows 11 x64，AMD Ryzen 5 2600。对照组使用仓库中的原版 Python GUI 和 CLI（Python 3.13.15、pygame 2.6.1）。

| 操作 / 操作 / Operation | .NET 1.1.0 | Python |
| --- | ---: | ---: |
| GUI 加载谱面 / 譜面の読み込み / Load chart (3× median) | **0.47 s** | 14.78 s |
| GUI 导出 / 出力 / Export DAWproject (1×) | **1.97 s** | 3.22 s |
| CLI 读取谱面 / 譜面の読み込み / Inspect chart (3× median) | **0.87 s** | 11.79 s |
| CLI 导出 / 出力 / Export DAWproject (3× median) | **2.37 s** | 13.45 s |

两版均原样读取全部分支，导出的工程均含 3,456 个键音片段和 1,145 个音频文件。GUI 计时从文件路径确定后开始，原版会预读所有键音，.NET 版按需加载。CLI 计时包含进程启动和退出。

両版とも全分岐をそのまま読み込み、3,456 個のクリップと 1,145 個の音声ファイルを出力しました。GUI の計測はファイルのパスが決まってから開始します。Python 版はキー音を事前に読み込み、.NET 版は必要に応じて読み込みます。CLI の計測にはプロセスの起動と終了を含みます。

Both versions loaded all branches as written and exported 3,456 clips with 1,145 audio files. GUI timing starts after the file path is selected. Python preloads all keysounds while .NET loads them on demand. CLI timing includes process startup and exit.

.NET 整谱预览另行测量。固定第 28 个随机区块为分支 25，其余区块为分支 1，首次合成 **2 分 15 秒**音频耗时 **9.72 秒**。

.NET の全譜面プレビューは別に計測しました。第 28 区画を分岐 25、それ以外を分岐 1 に固定した場合、2 分 15 秒の音声の初回合成に 9.72 秒かかりました。

Full-chart preview was timed separately in .NET. With block 28 set to branch 25 and every other block set to branch 1, the first render of 2 minutes 15 seconds of audio took 9.72 seconds.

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

# 解析差分 / 分岐を解析 / Resolve chart branches
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" --parse-branches
.\dist\cli-win-x64\BmsDiv.Cli.exe "path/to/chart.bms" --branch 1=2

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

`--branch BLOCK=VALUE` 可重复使用。区块编号从 1 开始，按文件里的 `#RANDOM` 声明顺序排列。解析后，整谱预览和导出都使用选定分支。

`--branch BLOCK=VALUE` は複数回指定できます。区画番号はファイル内の `#RANDOM` の出現順で、1 から始まります。解析した分岐を試聴と出力の両方に使用します。

Repeat `--branch BLOCK=VALUE` to select multiple blocks. Blocks are numbered from 1 in the order of the `#RANDOM` declarations. Preview and export use the resolved branches.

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
