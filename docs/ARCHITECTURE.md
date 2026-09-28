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

既定の起動はシステムトレイ常駐の WinForms アプリ（`OutputType=WinExe`）。

```text
Program.Main
  │
  ├─ (既定) TrayApplicationContext
  │     ├─ NotifyIcon + ContextMenuStrip（Dashboard / Settings / Exit）
  │     ├─ CollectorHost（SystemCollector + LatestSampleStore）を
  │     │  プロセス内で直接起動
  │     ├─ MetricsForm: 1秒ごとに LatestSampleStore.Snapshot() を
  │     │  UIスレッドの Timer でポーリングして表示（cross-thread invoke無し）
  │     └─ SettingsForm: interval / SystemCollector有効無効を編集し
  │        %LOCALAPPDATA%\VRCMetrics\settings.json へ保存。保存時に
  │        CollectorHostを再起動して新設定を反映
  │
  └─ (`--console` 引数時) ヘッドレス console モード
        DebugConsoleSink（stderr）で SystemCollector を実行。
        AttachConsole(ATTACH_PARENT_PROCESS) で起動元シェルの
        コンソールへ出力（WinExeのため既定では非表示）
```

既知の制限:

- Settings画面は collection interval / SystemCollector enabled のみを公開する。
  Telegrafエンドポイントや追加Collectorのトグルは、対応するOutput層/Collectorが
  まだ存在しないため意図的に含めていない（実装しても効果のない設定になるため）。
- Tray iconは stock `SystemIcons.Application` を使用（専用アイコン未作成）。
- Dashboard/Statusは「Collector稼働中 / 停止 / データ未取得」のみを示す。
  VRChat/SteamVRのセッション状態（Idle/Desktop/VR）はProcessCollector/
  SteamVRCollector未実装のため表示しない。

## Failure isolation

一つの Collector が unavailable / faulted でも他 Collector を停止しない。

取得不能値は zero-fill せず missing とする。
