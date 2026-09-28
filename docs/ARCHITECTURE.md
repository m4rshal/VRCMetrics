# Architecture

## Goal

VRCMetrics は VRChat 実行中の性能データを低オーバーヘッドで収集し、Telegraf へ Influx Line Protocol を渡す Windows 11 向け Collector とする。

## Components

```text
SystemCollector
ProcessCollector
NvidiaCollector
HardwareCollector
SteamVRCollector
       │
       ▼
 Channel<MetricSample>
       │
       ▼
 Aggregation / formatting
       │
       ▼
 stdout
       │
       ▼
 Telegraf execd
       │
       ▼
 InfluxDB
```

### SystemCollector

Windows API / Performance Counters を使用する。

対象:

- CPU total / logical processor
- RAM / Commit / Pagefile
- Disk throughput / active time / latency
- Network throughput

実装ソース（一次資料）:

- CPU: Performance Counter `Processor(*)\% Processor Time`（`_Total` + 論理コアごと）
- RAM: `GlobalMemoryStatusEx`（`ullTotalPhys` / `ullAvailPhys` / `dwMemoryLoad`）
- Commit: `GetPerformanceInfo`（`CommitTotal` / `CommitLimit` × `PageSize`）。
  `MEMORYSTATUSEX.ullTotalPageFile/ullAvailPageFile` はプロセス制約下で
  系全体の値より小さくなり得るため使用しない（Microsoft Learn が
  `GetPerformanceInfo` を明示的に推奨）。
- Pagefile: WMI `Win32_PageFileUsage.CurrentUsage`（commit とは別概念。
  disk 上の pagefile 実使用量）
- Disk: Performance Counter `PhysicalDisk(*)\...`
  （`Disk Read/Write Bytes/sec`, `Disk Reads/Writes/sec`,
  `% Disk Time`, `Avg. Disk sec/Read/Write` → ms 換算）
- Network: Performance Counter `Network Interface(*)\...`
  （`Bytes/Packets Received/Sent per sec`）

既知の制限: disk / network のインスタンス一覧は起動時に一度だけ列挙する。
実行中のディスク着脱・NIC 追加は反映されず、Collector 再起動が必要。

### ProcessCollector

`VRChat.exe` を PID で追跡する。

対象:

- CPU
- Working Set / Private Bytes
- Process I/O
- GPU Engine
- GPU Process Memory

### NvidiaCollector

`nvidia-smi` を利用する。

対象:

- GPU utilization
- VRAM
- temperature
- power
- clocks
- P-State
- clock event / throttle reasons

1 秒程度の周期を基本とし、frame 単位でプロセスを起動しない。

### HardwareCollector

OpenHardwareMonitor の WMI namespace `root/OpenHardwareMonitor` を使用する。

主に CPU / motherboard sensor を担当する。NVIDIA で取得できる GPU 値は原則として NvidiaCollector を優先する。

### SteamVRCollector

SteamVR が利用可能な場合のみ OpenVR compositor timing を収集する。

raw frame data は 1 秒 window に集約し、mean / min / max / p95 / p99 / count と counter delta を出力する。

SteamVR が起動していない場合は `0` を出力せず、その measurement 自体を出力しない。

## Runtime state

```text
Idle
  │ VRChat detected
  ▼
VRC Session (Desktop)
  │ SteamVR detected
  ▼
VRC Session (VR)
  │ SteamVR stopped
  └──────────────► Desktop

VRChat exited
  ▼
Idle
```

VRChat の再起動は新しい session とする。

## Output boundary

Collector は InfluxDB に直接接続しない。

- stdout: Influx Line Protocol のみ
- stderr: human-readable log
- retry / buffering / InfluxDB authentication: Telegraf の責務

## GUI

既定の起動はシステムトレイ常駐の WinForms アプリ（`OutputType=WinExe`、
`TargetFramework=net8.0-windows10.0.19041.0`）。

```text
Program.Main
  │
  ├─ (既定) TrayApplicationContext
  │     ├─ NotifyIcon + ContextMenuStrip（Dashboard / Settings / Exit）
  │     ├─ CollectorHost（SystemCollector + LatestSampleStore）を
  │     │  プロセス内で直接起動
  │     ├─ MetricsForm: 1秒ごとに LatestSampleStore.Snapshot() を
  │     │  UIスレッドの Timer でポーリングして表示（cross-thread invoke無し）
  │     └─ SettingsForm: interval / SystemCollector有効無効 / Telegraf出力先
  │        (Influx URL・Token・Organization・Bucket) を編集し
  │        %LOCALAPPDATA%\VRCMetrics\settings.json へ保存。保存時に
  │        CollectorHostを再起動し、telegraf.conf を再生成する
  │
  └─ (`--console` 引数時) ヘッドレス console モード
        DebugConsoleSink（stderr）で SystemCollector を実行。
        AttachConsole(ATTACH_PARENT_PROCESS) で起動元シェルの
        コンソールへ出力（WinExeのため既定では非表示）
```

### 見た目のモダナイズ（`Gui/Theming/`）

WinForms のまま、すべて公式ドキュメントのあるAPIのみで実装する
（未文書化の `SetPreferredAppMode`/`DarkMode_Explorer` 等は使用しない）。

- タイトルバー: `DwmSetWindowAttribute(DWMWA_USE_IMMERSIVE_DARK_MODE)`
  （公式Win32 API）でシステムのライト/ダークテーマに追従。テーマ判定は
  `Windows.UI.ViewManagement.UISettings.GetColorValue(Background)` の輝度
  （WinRT公式API、TFMの`-windows10.0.19041.0`で直接利用）
- アクセントカラー: 同じく `UISettings.GetColorValue(Accent)` から取得し、
  ContextMenuStripの`ProfessionalColorTable`とTray iconに反映
- Tray icon: 専用アセット無しで起動時にGDI+で描画する
  アクセントカラー角丸モノグラム（`TrayIconFactory`）
- Dashboard の DataGridView: フラットボーダー・ヘッダ装飾無効化・
  交互行色。ログ ListBox は `SetWindowTheme(hwnd, "Explorer", null)`
  （公式Win32 API）でモダンな選択ハイライトを適用
- コントロール個別のダーク再配色（ボタン等）は、それを行うには
  未文書化APIが必要になるため対象外

### Telegraf設定生成（`Gui/Telegraf/TelegrafConfigGenerator`）

VRCMetrics は InfluxDB に直接接続しない（Output boundary参照）。
Settings画面のInflux URL/Token/Organization/Bucketは、リポジトリの
`config/telegraf.example.conf` をembedded resourceとして埋め込んだテンプレートに
対して `${INFLUX_URL}` 等のプレースホルダを置換し、
`%LOCALAPPDATA%\VRCMetrics\telegraf.conf` として書き出すだけに使う。

置換値はTOML basic string（ダブルクォート文字列）内に挿入するため、
`\` と `"` をエスケープしてから埋め込む（`EscapeTomlString`）。
Windowsパスのバックスラッシュをエスケープしないと `\U` 等が不正な
TOML unicodeエスケープと解釈され、Telegrafがconfigをparseできなくなる。

既知の制限: 生成される `[[inputs.execd]]` の command はこのexe自身を指すが、
VRCMetricsはまだstdoutへInflux Line Protocolを出力しない（`--console`モードは
stderrへhuman-readable textを出すのみ）。Output層（stdout line protocol
formatter）実装後にこの経路は完成する。`[[outputs.influxdb_v2]]` 側の値は
今の実装でもそのまま有効。

既知の制限（GUI全般）:

- SettingsのCollector欄はcollection interval / SystemCollector enabledのみ。
  追加Collectorのトグルは対応するCollectorが存在しないため含めていない。
- Dashboard/Statusは「Collector稼働中 / 停止 / データ未取得」のみを示す。
  VRChat/SteamVRのセッション状態（Idle/Desktop/VR）はProcessCollector/
  SteamVRCollector未実装のため表示しない。

## Failure isolation

一つの Collector が unavailable / faulted でも他 Collector を停止しない。

取得不能値は zero-fill せず missing とする。
