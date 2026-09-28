# VRCMetrics

Windows 11 上で VRChat 実行中のシステム・GPU・プロセス・SteamVR メトリクスを収集する軽量 Collector です。

収集データは Influx Line Protocol で stdout に出力し、Telegraf `execd` 経由で InfluxDB に送信して Grafana で可視化する構成を基本とします。

## Target

- Windows 11 x64
- .NET 8
- VRChat
- SteamVR / OpenVR（VR時のみ）
- NVIDIA GPU / `nvidia-smi`
- OpenHardwareMonitor / WMI
- Telegraf
- InfluxDB
- Grafana

## Data flow

```text
Windows Performance Counters
VRChat Process
nvidia-smi
OpenHardwareMonitor
SteamVR / OpenVR
        │
        ▼
    VRCMetrics
        │
        │ Influx Line Protocol
        ▼
   Telegraf execd
        │
        ▼
     InfluxDB
        │
        ▼
      Grafana
```

## Repository layout

```text
.
├─ AGENTS.md
├─ README.md
├─ VRCMetrics.sln
├─ config/
│  └─ telegraf.example.conf
├─ docs/
│  ├─ ARCHITECTURE.md
│  └─ METRICS.md
├─ src/
│  └─ VRCMetrics/
│     ├─ Collectors/
│     ├─ Gui/
│     ├─ Interop/
│     ├─ Models/
│     ├─ Output/
│     ├─ Services/
│     ├─ Program.cs
│     └─ VRCMetrics.csproj
└─ tests/
   └─ VRCMetrics.Tests/
```

## Build

```powershell
dotnet restore
dotnet build
dotnet test
```

## Run

既定（引数無し）ではシステムトレイ常駐GUIとして起動します。

```powershell
dotnet run --project src/VRCMetrics/VRCMetrics.csproj
```

- タスクトレイアイコンの右クリックメニュー: Dashboard（現在値のライブ表示）/
  Settings（収集間隔・SystemCollector有効無効・Telegraf/InfluxDB出力先の編集）/ Exit
- 設定は `%LOCALAPPDATA%\VRCMetrics\settings.json` に保存
- SettingsのInflux URL/Token/Organization/Bucketを保存すると
  `%LOCALAPPDATA%\VRCMetrics\telegraf.conf` を生成します。VRCMetrics自身は
  InfluxDBへ直接接続しません（Telegrafが読む設定ファイルを生成するだけ）

コンソールでの動作確認・自動化用に `--console` オプションでヘッドレス実行できます
（stderrへ1行1サンプルのdebug出力。本番のInflux Line Protocol/stdout出力ではない）。

```powershell
dotnet run --project src/VRCMetrics/VRCMetrics.csproj -- --console
```

## Runtime policy

- Windows / VRChat / NVIDIA / OpenHardwareMonitor は原則 1 秒周期。
- SteamVR frame timing は高頻度で回収し、1 秒 window に集約して出力。
- 取得不能値を `0` で代用しない。
- stdout は Telegraf 向け machine-readable output 専用。
- 通常ログは stderr に分離。

詳細は `AGENTS.md` と `docs/` を参照してください。
