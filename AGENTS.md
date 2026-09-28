# AGENTS.md

## Project

**VRCMetrics**

Windows 11 上で VRChat 実行中のシステム・GPU・プロセス・SteamVR メトリクスを収集し、Telegraf 経由で InfluxDB に送信する軽量メトリクス Collector。

主な対象:

- Windows 11
- VRChat
- SteamVR / OpenVR
- NVIDIA GPU
- OpenHardwareMonitor
- Telegraf
- InfluxDB
- Grafana

基本実装言語:

- C#
- .NET 8

---

# Orchestra

このリポジトリでは OMP の Orchestra として以下を使用する。

- **Codex**
- **Claude Code**
- **agy**

各 Agent は独立して作業できるが、同一箇所への無計画な並列変更は禁止する。

基本方針:

> Parallelize investigation. Serialize conflicting implementation.

調査・設計・レビューは並列化してよい。  
同一ファイルまたは同一責務への実装は原則として一つの Agent が担当する。

---

# Agent Roles

## Codex

主担当:

- C# 実装
- Win32 / Windows Performance Counter
- Process monitoring
- Telegraf integration
- Influx Line Protocol
- Unit tests
- build / compile error 修正
- 小〜中規模 refactor

特に以下を優先して担当する。

```text
src/
├─ Collectors/
├─ Models/
├─ Output/
├─ Services/
└─ Utilities/
```

Codex は「動作する実装」を優先する。

実装後は必ず:

```bash
dotnet build
dotnet test
```

を実行すること。

---

## Claude Code

主担当:

- Architecture
- Collector abstraction
- lifecycle / state machine
- SteamVR/OpenVR integration design
- concurrency review
- error handling design
- code review
- cross-component consistency
- documentation

特に以下を重点的に確認する。

- Collector 間の責務分離
- CancellationToken の伝播
- async 処理
- resource disposal
- session lifecycle
- SteamVR attach / detach
- VRChat restart
- output backpressure
- metric naming consistency

Claude Code は、大きな設計変更を実装する前に既存 architecture との整合性を確認すること。

---

## agy

主担当:

- exploratory implementation
- API / library investigation
- alternative implementation
- compatibility investigation
- prototype
- edge-case discovery

特に以下の調査を担当できる。

- Windows Performance Counter
- WMI
- OpenHardwareMonitor
- NVIDIA `nvidia-smi`
- OpenVR
- SteamVR compositor timing
- Windows GPU Engine counters

agy が experimental code を作成する場合、本番コードへ直接混入させず、可能なら以下へ分離する。

```text
tools/
experiments/
docs/research/
```

Prototype を本実装へ昇格する場合は Codex または Claude Code が review する。

---

# Architecture

基本構造は以下とする。

```text
VRCMetrics
│
├─ SystemCollector
│   ├─ CPU
│   ├─ RAM
│   ├─ Commit
│   ├─ Disk
│   └─ Network
│
├─ ProcessCollector
│   └─ VRChat.exe
│       ├─ CPU
│       ├─ RAM
│       ├─ I/O
│       └─ GPU Process Memory
│
├─ NvidiaCollector
│   └─ nvidia-smi
│       ├─ GPU Utilization
│       ├─ VRAM
│       ├─ Temperature
│       ├─ Power
│       ├─ Clock
│       └─ Throttle / Clock Event Reason
│
├─ HardwareCollector
│   └─ OpenHardwareMonitor
│       ├─ Temperature
│       ├─ Clock
│       ├─ Load
│       └─ Fan
│
├─ SteamVRCollector
│   └─ OpenVR
│       ├─ Frametime
│       ├─ FPS
│       ├─ Dropped Frames
│       ├─ Mis-presented Frames
│       └─ Reprojection
│
└─ Output
    └─ stdout
        ↓
      Telegraf execd
        ↓
      InfluxDB
        ↓
      Grafana
```

---

# Data Flow

通常:

```text
Collector
    ↓
Metric Sample
    ↓
Aggregator
    ↓
Influx Line Protocol
    ↓
stdout
    ↓
Telegraf execd
```

Collector は InfluxDB へ直接接続しない。

InfluxDB 接続、retry、buffering、authentication は原則として Telegraf の責務とする。

---

# Runtime State

アプリケーションは最低限以下の状態を認識する。

```text
Idle
│
└─ VRChat.exe detected
       ↓
   VRC Session
       │
       ├─ Desktop
       │
       └─ SteamVR detected
       │       ↓
       │      VR
       │
       └─ VRChat.exe exited
               ↓
              Idle
```

VRChat の再起動時は新規 session とする。

SteamVR の起動・終了は VRChat session 自体を終了させない。

---

# Collection Intervals

原則:

```text
Windows / Process     1000 ms
NVIDIA                1000 ms
OpenHardwareMonitor   1000 ms
SteamVR               frame-level polling
```

SteamVR の raw frame timing は直接すべて InfluxDB に送らない。

原則として 1 秒 window に集約する。

例:

```text
mean
min
max
p95
p99
count
```

---

# Metric Types

基本ルール:

```text
Percentage       double
Milliseconds     double
Temperature      double
MHz              double
Watts            double
Bytes/sec        double
IOPS             double

Bytes            long
Frame count      long
Counter          long
PID              int
RPM              int

State            bool
Identifier       string
```

InfluxDB 上では型を途中で変更しないこと。

---

# Units

保存単位を統一する。

```text
Memory / storage     bytes
Transfer rate        bytes/sec
Time                 milliseconds
Temperature          Celsius
Clock                MHz
Power                watts
Percentage           0-100
```

GiB / MiB への変換は Grafana 側で行う。

---

# Metric Naming

snake_case を使用する。

Good:

```text
cpu_usage_pct
ram_used_bytes
gpu_frametime_ms
gpu_power_w
vram_used_bytes
dropped_frames
```

Bad:

```text
CPUUsage
gpuUsagePercentage
RAM_GB
GPUFrameTimeMilliseconds
```

field 名に measurement 名を重複させない。

Bad:

```text
gpu.gpu_utilization_pct
```

Good:

```text
gpu.utilization_pct
```

---

# Measurements

初期 measurement は以下を基本とする。

```text
system
disk
network
gpu
hardware
vrchat
steamvr
session
```

measurement を過度に細分化しない。

---

# Tags

tag は識別・filter 用に限定する。

例:

```text
host
session_id
mode
gpu
disk
interface
core
sensor
runtime
```

高 cardinality な動的値を無計画に tag にしない。

以下のような値は field とする。

```text
fps
temperature
vram_used
cpu_usage
frametime
```

---

# Session

VRChat 起動時に session ID を生成する。

推奨形式:

```text
YYYYMMDD_HHmmss
```

または UUID。

例:

```text
session_id=20260928_083215
```

最低限記録する session metadata:

```text
session_id
start_time
end_time
mode
vrchat_pid
gpu_name
gpu_driver
```

取得可能なら:

```text
hmd_name
steamvr_refresh_rate
render_width
render_height
```

---

# Windows Metrics

Windows 標準 API / Performance Counter を優先する。

対象:

```text
CPU
RAM
Commit
Pagefile
Disk
Network
VRChat process
GPU Engine
GPU Process Memory
```

プロセス識別には可能な限り PID を使用する。

`VRChat` という Performance Counter instance 名のみを恒久的識別子として扱わない。

---

# NVIDIA Metrics

NVIDIA GPU の収集には `nvidia-smi` の使用を許可する。

最低限:

```text
utilization.gpu
utilization.memory
memory.used
memory.total
temperature.gpu
power.draw
power.limit
clocks.gr
clocks.mem
pstate
```

可能なら clock event / throttle reason も取得する。

`nvidia-smi` が存在しない環境では Collector 全体を失敗させない。

NvidiaCollector のみ Disabled / Unavailable 状態とする。

---

# OpenHardwareMonitor

OpenHardwareMonitor の WMI namespace 使用を許可する。

```text
root/OpenHardwareMonitor
```

利用対象:

```text
Temperature
Clock
Load
Fan
Voltage
```

ただし NVIDIA で取得可能な値を無条件に重複保存しない。

原則:

```text
GPU metrics
    → nvidia-smi preferred

CPU / motherboard sensors
    → OpenHardwareMonitor
```

---

# SteamVR / OpenVR

SteamVR metrics は SteamVR が利用可能な場合のみ収集する。

OpenVR initialization failure はアプリ全体の fatal error としない。

主要 API:

```text
IVRCompositor::GetFrameTiming
IVRCompositor::GetFrameTimings
```

主要データ:

```text
m_nFrameIndex
m_flSystemTimeInSeconds

m_flTotalRenderGpuMs
m_flPreSubmitGpuMs
m_flCompositorRenderGpuMs

m_flNewPosesReadyMs
m_flNewFrameReadyMs
m_flCompositorRenderCpuMs

m_nNumFramePresents
m_nNumMisPresented
m_nNumDroppedFrames

m_nReprojectionFlags
```

GPU frametime:

```text
m_flTotalRenderGpuMs
```

CPU timing の計算は OpenVR / SteamVR の定義と整合させる。

API field の意味を推測で変更しない。

---

# SteamVR Aggregation

SteamVR frame data は 1 秒 window で aggregate する。

最低限:

```text
fps_mean
fps_min

frame_interval_mean_ms
frame_interval_p95_ms
frame_interval_p99_ms
frame_interval_max_ms

cpu_frametime_mean_ms
cpu_frametime_p95_ms
cpu_frametime_p99_ms
cpu_frametime_max_ms

gpu_frametime_mean_ms
gpu_frametime_p95_ms
gpu_frametime_p99_ms
gpu_frametime_max_ms

frame_count
dropped_frames
mispresented_frames
reprojected_frames
```

累積 counter をそのまま「その秒の発生数」として保存しない。

必要なら:

```text
*_total
```

と

```text
*
```

の delta field を明確に分ける。

---

# Error Handling

Collector 単位で fault isolation する。

例:

```text
OpenHardwareMonitor unavailable
```

でも、

```text
Windows metrics
NVIDIA metrics
VRChat metrics
SteamVR metrics
```

は継続する。

一つの Collector failure で process 全体を終了させない。

---

# Logging

ログレベル:

```text
Trace
Debug
Information
Warning
Error
Critical
```

通常運用では以下を Information とする。

```text
Application started
VRChat detected
Session started
SteamVR detected
SteamVR disconnected
Session ended
Collector unavailable
Collector recovered
```

毎秒の metric value を Information log に出さない。

---

# Performance

Collector 自体が VRChat の性能測定へ影響しないことを優先する。

目標:

```text
Low CPU overhead
Low allocation rate
No busy waiting
No unnecessary process spawning
```

特に禁止:

```text
毎秒 PowerShell.exe を起動する
毎frame nvidia-smi を起動する
SteamVR polling で busy loop する
```

`nvidia-smi` は低頻度で利用する。

SteamVR collector は frame index を利用して重複データを処理しない。

---

# Concurrency

Collector は独立して動作可能な構造とする。

推奨:

```text
CancellationToken
PeriodicTimer
Channel<T>
async/await
```

共有 mutable state は最小化する。

lock を使用する場合は scope を小さくする。

---

# Interfaces

Collector abstraction の例:

```csharp
public interface IMetricCollector
{
    string Name { get; }

    Task RunAsync(
        ChannelWriter<MetricSample> writer,
        CancellationToken cancellationToken);
}
```

実装詳細に応じて変更してよいが、Collector と Output の密結合は避ける。

---

# Output

Collector は InfluxDB を直接意識しすぎない。

推奨構造:

```text
Collector
    ↓
MetricSample
    ↓
MetricAggregator
    ↓
LineProtocolFormatter
    ↓
stdout
```

stdout は machine-readable output 専用とする。

通常ログは stderr または logging backend に分離する。

これは `Telegraf execd` との互換性維持のため重要。

---

# Testing

最低限以下をテストする。

```text
metric type conversion
line protocol formatting
escaping
percentile calculation
counter delta
session lifecycle
VRChat restart
SteamVR attach/detach
collector failure isolation
```

Hardware dependency が必要な処理は abstraction を作成して mock 可能にする。

---

# Build

基本:

```bash
dotnet restore
dotnet build
dotnet test
```

変更を完了する前に build を通す。

Warning を無条件に無視しない。

---

# Platform

Target:

```text
Windows 11 x64
```

.NET:

```text
.NET 8
```

Windows 固有コードと platform-independent code は可能な限り分離する。

---

# Dependencies

新規 dependency を追加する場合:

1. 本当に必要か確認
2. maintenance 状況を確認
3. license を確認
4. 標準ライブラリで十分なら追加しない
5. 大規模 framework を単一機能のためだけに追加しない

---

# Agent Coordination

複数 Agent が並列作業する際は、作業開始前に担当範囲を明確化する。

例:

```text
Codex:
  NvidiaCollector implementation

Claude:
  Collector lifecycle review

agy:
  OpenVR timing API investigation
```

同一ファイルを複数 Agent が同時変更することは避ける。

---

# Handoff

Agent が作業を引き継ぐ場合は最低限以下を残す。

```text
Goal
Changed files
Implemented
Not implemented
Known issues
Validation performed
Recommended next step
```

例:

```text
Goal:
Implement NvidiaCollector.

Changed:
src/VRCMetrics/Collectors/NvidiaCollector.cs

Implemented:
- GPU utilization
- VRAM
- temperature
- power
- clocks

Not implemented:
- clock event reasons

Validation:
dotnet build
manual nvidia-smi comparison

Next:
Add parser tests.
```

---

# Review Policy

実装担当とは別の Agent による review を推奨する。

典型:

```text
Codex implementation
    ↓
Claude review
```

または:

```text
agy prototype
    ↓
Codex integration
    ↓
Claude architecture review
```

小さな typo 修正等では必須ではない。

---

# Git

既存の変更を無断で破棄しない。

禁止:

```text
git reset --hard
git checkout -- .
git clean -fd
```

など、他 Agent / user の変更を失う可能性がある操作。

必要な場合は作業対象を限定する。

---

# Branch Policy

`main` は統合済み・動作確認済みの基準ブランチとして扱う。

通常の実装・修正・リファクタ・調査コードは、**最新の `main` から作業単位ごとに短命な branch を切って作業する**。

基本手順:

```bash
git switch main
git pull --ff-only
git switch -c <type>/<topic>
```

branch 名は次の形式を基本とする。

```text
<type>/<topic>
```

`type` は commit type と揃える。

例:

```text
feat/system-collector
feat/nvidia-collector
feat/steamvr-collector
fix/vrchat-pid-refresh
refactor/metric-pipeline
perf/steamvr-aggregation
test/nvidia-parser
docs/metric-reference
build/windows-ci
chore/dev-config
```

`topic` は短く具体的な英語 kebab-case を使用する。

Bad:

```text
feature1
work
temp
codex-test
new-branch
```

## Branch ownership

一つの branch は原則として **一つの Agent / 一つの作業責務** が所有する。

Codex / Claude Code / agy が並列作業する場合、それぞれ別 branch を使用する。

例:

```text
Codex       -> feat/nvidia-collector
Claude Code -> refactor/collector-lifecycle
agy         -> docs/openvr-api-research
```

Agent 名そのものを branch 名へ入れる必要はない。branch 名は「誰が作業したか」ではなく「何を変更するか」を表す。

明示的な handoff を除き、複数 Agent が同じ branch に同時 push しない。

## Starting work

新しい作業を開始する前に remote を更新し、可能な限り最新の `origin/main` を基点に branch を作る。

既存 branch を再利用して無関係な変更を追加しない。

一つの目的が完了した branch は次の目的に使い回さず、新しい branch を作成する。

## Synchronizing with main

作業中に `main` が更新された場合は、統合前に差分を確認する。

他 Agent の変更を巻き戻す merge / rebase を行わない。

自分だけが所有する未共有 branch では rebase を使用してよいが、**共有済み branch に対する force push は原則禁止**する。

禁止:

```bash
git push --force
git push -f
```

履歴修正が本当に必要な場合は、他 Agent / user の作業を破壊しないことを確認してから行う。

## Integration

branch 上では、切りの良い変更単位ごとに commit / push する。

```bash
git push -u origin <branch>
```

以降:

```bash
git push
```

統合前に最低限以下を確認する。

```bash
dotnet build
dotnet test
```

該当しない変更では必要な検証だけ実施する。

`main` への統合は branch の変更目的が完了し、レビュー可能な状態になってから行う。

大きな機能、複数ファイルに跨る変更、architecture に影響する変更は Pull Request 経由を優先する。

小さな typo や明確な documentation 修正などを `main` へ直接反映する場合でも、他の進行中作業と競合しないことを確認する。

branch の目的が完了したら不要な branch を長期間残さない。

---

# Commit / Push Policy

作業は、意味のある変更単位が完了した **切りの良いところで commit し、その commit を push する**。

長時間にわたり大量の変更を未 commit / 未 push のまま保持しない。

commit 前には、その変更範囲に応じて可能な限り以下を確認する。

```bash
dotnet build
dotnet test
```

ただし調査専用ファイルや documentation のみの変更など、該当しない検証を無理に実行する必要はない。

## Commit message

Conventional Commits 形式を使用する。

形式:

```text
<type>: <summary>
```

type は英語の小文字、summary は日本語を基本とし、API名・クラス名・技術用語など必要な箇所では英語を混在させてよい。

期待する形:

```text
feat: SteamVR metrics collectorを追加
fix: VRChat再起動時のPID更新を修正
refactor: MetricSample生成処理を整理
perf: GPU counter取得時のallocationを削減
test: counter deltaのテストを追加
docs: メトリクス仕様を更新
build: .NET 8のビルド設定を追加
chore: 開発用設定を整理
```

使用する主な type:

```text
feat
fix
refactor
perf
test
docs
build
chore
```

commit / push の単位は「レビュー可能で、単独でも意味が通る変更」を目安とする。

Good:

```text
feat: NvidiaCollectorを追加
(push)

test: NvidiaCollector parserのテストを追加
(push)
```

Bad:

```text
misc changes
update
wip
fix stuff
```

一つの commit に無関係な変更を混ぜない。

Agent はユーザーから明示的に停止・未 push を指示されていない限り、切りの良い commit を作成したら remote へ push すること。

複数 Agent が同時作業している場合は、push 前に remote の更新を確認し、他 Agent の変更を上書き・巻き戻ししないこと。

---

# Documentation

仕様変更時は必要に応じて以下も更新する。

```text
README.md
docs/
AGENTS.md
sample configuration
metric reference
```

特に metric 名・型・単位を変更した場合はドキュメントも更新する。

---

# Do Not

以下は禁止または原則避ける。

- API の意味を推測して metric を作る
- 同じ field の型を途中で変更する
- bytes と MiB/GiB を混在させる
- ms と seconds を同じ field へ保存する
- high-cardinality value を大量に tag 化する
- SteamVR 未起動を `0 FPS` として記録する
- 取得不能値を `0` で代用する
- Collector failure でアプリ全体を終了する
- stdout に人間向けログを混ぜる
- PowerShell process を定期生成する設計
- unnecessary polling / busy waiting
- hardware 固有値を根拠なく一般化する

取得不能な値は「0」ではなく **missing** として扱う。

---

# Priority

実装判断で迷った場合の優先順位:

1. Measurement correctness
2. Low performance impact
3. Robustness
4. Clear metric semantics
5. Maintainability
6. Feature count

大量の metric を取ることより、意味の正しい metric を安定して取得することを優先する。
