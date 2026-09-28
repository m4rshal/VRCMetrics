# Metrics

初期スキーマ。実装時に API の意味を確認したうえで追加・変更する。

## Type policy

| Value | Type | Unit |
|---|---|---|
| percentage | double | 0-100 |
| frametime / latency | double | ms |
| temperature | double | Celsius |
| clock | double | MHz |
| power | double | W |
| transfer rate | double | bytes/sec |
| IOPS | double | ops/sec |
| memory / storage size | long | bytes |
| count / frames | long | count |
| PID | int | integer |
| RPM | int | rpm |
| state | bool | true/false |
| identifier / mode | string/tag | text |

容量は bytes、時間は ms で保存し、MiB / GiB 等への表示変換は Grafana 側で行う。

## Measurements

### system

- `cpu_usage_pct: double`
- `ram_used_bytes: long`
- `ram_available_bytes: long`
- `ram_total_bytes: long`
- `ram_usage_pct: double`
- `commit_used_bytes: long`
- `commit_limit_bytes: long`
- `pagefile_used_bytes: long`

logical CPU は `core` tag で識別する。

### disk

- `read_bytes_sec: double`
- `write_bytes_sec: double`
- `read_iops: double`
- `write_iops: double`
- `active_pct: double`
- `read_latency_ms: double`
- `write_latency_ms: double`

### network

- `rx_bytes_sec: double`
- `tx_bytes_sec: double`
- `rx_packets_sec: double`
- `tx_packets_sec: double`

### gpu

- `utilization_pct: double`
- `memory_utilization_pct: double`
- `vram_used_bytes: long`
- `vram_total_bytes: long`
- `temperature_c: double`
- `core_clock_mhz: double`
- `memory_clock_mhz: double`
- `power_w: double`
- `power_limit_w: double`
- `fan_pct: double`
- throttle / clock event reason は boolean field 群を優先する。

### hardware

sensor は `sensor` tag で識別する。

例:

- `temperature_c: double`
- `clock_mhz: double`
- `load_pct: double`
- `fan_rpm: int`
- `voltage_v: double`

### vrchat

- `cpu_usage_pct: double`
- `working_set_bytes: long`
- `private_bytes: long`
- `read_bytes_sec: double`
- `write_bytes_sec: double`
- `gpu_3d_pct: double`
- `dedicated_vram_bytes: long`
- `shared_vram_bytes: long`
- `thread_count: long`
- `handle_count: long`

### steamvr

1 秒 window 集約値:

- `fps_mean: double`
- `fps_min: double`
- `frame_interval_mean_ms: double`
- `frame_interval_p95_ms: double`
- `frame_interval_p99_ms: double`
- `frame_interval_max_ms: double`
- `cpu_frametime_mean_ms: double`
- `cpu_frametime_p95_ms: double`
- `cpu_frametime_p99_ms: double`
- `cpu_frametime_max_ms: double`
- `gpu_frametime_mean_ms: double`
- `gpu_frametime_p95_ms: double`
- `gpu_frametime_p99_ms: double`
- `gpu_frametime_max_ms: double`
- `frame_count: long`
- `dropped_frames: long`
- `mispresented_frames: long`
- `reprojected_frames: long`

累積 counter を保存する場合は `*_total`、window 内 delta は suffix なしとする。

## Common tags

- `host`
- `session_id`
- `mode` = `desktop|vr`
- `gpu`
- `disk`
- `interface`
- `core`
- `sensor`
- `runtime`

高 cardinality の動的値を無計画に tag 化しない。
