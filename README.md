<p align="center">
  <a href="#zh">简体中文</a> · <a href="#ja">日本語</a> · <a href="#en">English</a>
</p>

# BMS_div

<a id="zh"></a>

## 简体中文

BMS_div 是一个使用 .NET 10 和 WinUI 3 的 Windows 桌面工具，用于整理 BMS、BME、BML 和 PMS 谱面的键音。打开谱面后，程序按文件名自动分组。可以搜索未分组键音，预览音频，并手动移动、重命名、合并或解散分组。分组 JSON 兼容原 Python 版。

- **分组 BMS** 写在源谱面旁边，沿用源文件编码和素材路径。
- **REAPER** 保留各组和键音时间轴，可附带 MIDI 轨。
- **DAWproject** 将分组、时间轴和可读取的音频打包到同一个文件。
- **MIDI** 输出 SMF Type 1。可还原带时值的 Mid2BMS 文件名（例如 b_07_v77l16o2ap.wav），并跳过缺少时值的 one-shot。

双击发布目录中的 BmsDiv.exe 启动。Windows x64 自包含版适用于 Windows 10 2004（19041）及更新版本，分发时请保留同目录的运行时文件。使用源码构建时需要 .NET 10 SDK，可打开 BmsDiv.slnx 或执行下方命令。

| 操作 | 快捷键 |
| --- | --- |
| 打开谱面 | Ctrl+O，或拖放文件 |
| 将搜索匹配项分组 | 搜索框中按 Enter |
| 撤销／重做分组 | Ctrl+Z／Ctrl+Y |
| 重命名／解散当前分组 | F2／Delete |
| 预览音频 | 左键点击键音 |
| 将文件名填入搜索框 | 中键点击键音，再按 Backspace 可逐段删除后缀 |

界面可在简体中文、日本語和 English 间切换。命令行用法见 [Build and CLI](#build-cli)。

<a id="ja"></a>

## 日本語

BMS_div は .NET 10 と WinUI 3 を使った Windows 用のキー音整理ツールです。BMS・BME・BML・PMS 譜面を開くと、キー音のファイル名を使って自動でグループ分けできます。検索、試聴、移動、名前変更、統合、解除にも対応し、旧 Python 版のグループ設定 JSON を読み込めます。

グループ別 BMS、REAPER、音声を含む DAWproject、SMF Type 1 の MIDI を出力できます。MIDI には音価を含む Mid2BMS 形式のキー音名（例 b_07_v77l16o2ap.wav）が必要です。

発行フォルダーの BmsDiv.exe を実行します。Windows 10 2004（19041）以降の x64 を対象としています。Enter で検索結果をグループ化、Ctrl+Z／Ctrl+Y で取り消し／やり直し、F2／Delete でグループ名の変更／解除ができます。左クリックで試聴、中クリックでファイル名を検索欄へ入力します。ビルドと CLI の例は [Build and CLI](#build-cli) にあります。

<a id="en"></a>

## English

BMS_div is a .NET 10 desktop tool with a native WinUI 3 interface for organizing keysounds in BMS, BME, BML, and PMS charts. It groups keysounds by filename and supports search, audio preview, moving sounds between groups, and renaming, merging, or disbanding groups. It reads grouping JSON from the Python release.

The app exports split BMS charts, REAPER projects, DAWproject archives with embedded audio, and type-1 MIDI. MIDI requires Mid2BMS keysound names with a note length (for example, b_07_v77l16o2ap.wav).

Run BmsDiv.exe from the publish directory on Windows 10 2004 (19041) or later, x64. Keep the runtime files in the same directory when distributing the self-contained build. Use Enter in the search box to group matches, Ctrl+Z or Ctrl+Y to undo or redo, F2 to rename a group, and Delete in the group list to disband it. Click a keysound to preview it or middle-click to copy its name into search.

<a id="build-cli"></a>

## Build and CLI

~~~powershell
dotnet build BmsDiv.slnx -c Release
dotnet run --project src/BmsDiv.App -c Release
dotnet publish src/BmsDiv.App -c Release -r win-x64 --self-contained true -o dist/win-x64
dotnet publish src/BmsDiv.Cli -c Release -r win-x64 --self-contained true -o dist/cli-win-x64
~~~

The CLI uses the same C# parser and exporters. Replace the prefix with BmsDiv.Cli.exe when using a published CLI.

~~~powershell
dotnet run --project src/BmsDiv.Cli -- path/to/chart.bms
dotnet run --project src/BmsDiv.Cli -- path/to/chart.bms groups.json -o bms
dotnet run --project src/BmsDiv.Cli -- path/to/chart.bms groups.json -o rpp --midi
dotnet run --project src/BmsDiv.Cli -- path/to/chart.bms -o dawproject --out path/to/project.dawproject
dotnet run --project src/BmsDiv.Cli -- path/to/chart.bms groups.json -o mid
dotnet run --project src/BmsDiv.Cli -- --rpp2midi path/to/project.rpp --out path/to/project_midi.rpp
dotnet run --project src/BmsDiv.Cli -- --lang zh --help
~~~

A relative groups.json path is resolved from the chart directory. By default, exports are written beside their input file. Use --lang zh, --lang ja, --lang en, or the BMS_DIV_LANG environment variable to select the CLI language.
