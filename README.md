# E-Ink PC Dashboard Daemon

A Windows-based telemetry daemon written in C#/.NET that powers my external e-ink PC dashboard. It gathers hardware metrics, gaming performance, weather and Spotify playback data, then sends the latest aggregate to the display over a custom serial protocol.

I built this project to keep data collection and hardware communication independent of the display itself. The PC does the monitoring, API requests and image processing; the display receives a compact, ready-to-consume representation of the current state.

<p align="center">
  <img width="360" alt="E-ink PC dashboard" src="https://github.com/user-attachments/assets/213a7c69-42a6-47f1-a628-1dca87d67430" />
</p>

## Features

- **Hardware telemetry:** CPU, GPU and RAM names, temperatures and utilisation, where the relevant sensors are available.
- **Game monitoring:** Windows process detection, elapsed play time and rolling minimum, maximum and average FPS.
- **Weather:** IP-based location lookup, temperature, rain probability, UV index and weather/moon-phase icons.
- **Spotify:** Now-playing track or podcast information, OAuth authentication and display-ready monochrome album art.
- **Automatic device discovery:** No hard-coded COM port is required.
- **Custom serial handshake:** Device identification, one acknowledgement per telemetry update, and automatic rediscovery after failed communications.

## Architecture

Each monitor owns a different category of data. The aggregator serialises the latest values under per-source locks and sends them to the dashboard as a single JSON message.

```mermaid
flowchart TD
    subgraph PC["Windows PC — .NET 9 daemon"]
        direction TB
        subgraph Inputs["Independent data sources"]
            direction LR
            HW["CPU / GPU / RAM<br/>LibreHardwareMonitor"]
            GP["Windows process events<br/>PresentMon"]
            WX["IP geolocation<br/>OpenWeather"]
            SP["Spotify Web API"]
            DT["System clock"]
        end
        subgraph MON["Monitoring layer"]
            direction LR
            HM["Hardware monitor"]
            GM["Game monitor"]
            WM["Weather monitor"]
            SM["Spotify monitor<br/>1-bit image conversion"]
        end
        HW --> HM
        GP --> GM
        WX --> WM
        SP --> SM
        HM --> AG["DataAggregator<br/>per-source locks + JSON"]
        GM --> AG
        WM --> AG
        SM --> AG
        DT --> AG
        AG --> SERIAL["SerialCom<br/>device discovery + transport"]
    end
    SERIAL -->|"JSON message"| DEV["E-ink dashboard"]
    DEV -->|"READY / OK"| SERIAL
    SERIAL -->|"OK during discovery"| DEV
```

| Project | Responsibility |
| --- | --- |
| [EInkDashboard.Daemon](EInkDashboard.Daemon/) | Starts monitors, coordinates serial discovery, aggregates data and runs the send/acknowledge loop. |
| [EInkDashboard.Monitoring](EInkDashboard.Monitoring/) | Hardware, game, weather and Spotify monitoring; shared monitor base class and data models. |
| [EInkDashboard.SerialManager](EInkDashboard.SerialManager/) | Serial port open/close, line-based reads and writes, and read timeouts. |
| [EInkDashboard.ApiManagers](EInkDashboard.ApiManagers/) | HTTP clients, API response models, Spotify OAuth and weather requests. |
| [EInkDashboard.SecretsAccess](EInkDashboard.SecretsAccess/) | Loads API credentials from local .NET User Secrets. |
| [EInkDashboard.Config](EInkDashboard.Config/) | Windows Forms scaffold for a future configuration UI. |

### Monitoring and concurrency

| Data source | Collection strategy |
| --- | --- |
| Hardware | A background task samples LibreHardwareMonitor, with a one-second delay between iterations. |
| Games | An initial process scan followed by WMI process start/stop events; PresentMon is launched for the selected game and streams timing samples via stdout. |
| Weather | IP geolocation is resolved once when available; successful weather fetches are timestamped and refreshed after at least 60 minutes. |
| Spotify | A background task queries the currently playing item, with a one-second delay between iterations. |
| Date and time | Clock values are evaluated from the local system time. |

The monitors receive their data model, an associated lock and a shared cancellation token through `MonitorBase<T>`. They can update independently of the serial send loop. When producing an outgoing message, `DataAggregator` acquires the four source locks in a fixed order, serialises the aggregate, then releases the locks before writing to serial. This prevents the serial I/O itself from holding those locks while allowing a consistent serialisation of lock-protected fields. The monitors may still represent different sampling times.

Gaming statistics are calculated over the last **180 FPS samples**, rather than an indefinitely growing history. Album artwork selected from Spotify is converted to a **64 × 64, 1-bit bitmap** (512 raw bytes), stripped of bitmap headers, bit-inverted for the display convention and Base64-encoded for inclusion in JSON.

## Serial communication protocol

I designed a lightweight application-level protocol for the link between the daemon and the display. It solves two problems: identifying the correct device when its COM port can change, and pacing subsequent updates using acknowledgements from that device.

The protocol runs over serial at **115,200 baud**, with newline-delimited messages. The daemon uses `SerialPort.WriteLine` and trims incoming lines before checking the control tokens.

### 1. Discovery handshake

The daemon enumerates available serial ports and starts a probe for each. It consumes the probe results as they complete using `Task.WhenAny`, accepting the first device that responds with the expected discovery token.

1. The daemon starts opening a candidate port, waiting up to one second for the open task, and uses a 500 ms read timeout. After the open task completes, it waits two seconds for the connection to settle.
2. It listens for the device's `READY` message within a roughly one-second probe window.
3. When the expected message is received, the daemon sends `OK`, closes the probe connection and returns the discovered port.
4. The aggregator selects that port, increases its read timeout to 2.5 seconds, and reopens it for telemetry.
5. If no probe identifies the dashboard, discovery repeats.

The receiver must support the discovery token and the subsequent close/reopen behaviour; its firmware is not included in this repository.

### 2. Telemetry exchange

Once connected, the daemon repeatedly serialises the latest values and sends one complete JSON object as a line on the serial link. It waits for the display's `OK` response before continuing the normal cycle, then delays for two seconds. If no valid acknowledgement arrives, the failure handling described below applies.

```mermaid
sequenceDiagram
    participant D as PC daemon
    participant E as E-ink dashboard
    Note over D: Enumerate COM ports and probe candidates
    Note over D,E: Open candidate at 115200 baud
    E-->>D: READY
    D->>E: OK
    Note over D,E: Close probe connection and select port
    Note over D: Set read timeout to 2500 ms
    Note over D,E: Reopen selected port
    loop Telemetry cycle
        Note over D: Lock source data and serialise snapshot
        D->>E: JSON + newline
        alt Valid acknowledgement
            E-->>D: OK
            Note over D: Reset missed ACK count
        else Missing or invalid acknowledgement
            Note over D: Increment count and rediscover after 3
        end
        Note over D: Wait 2 seconds after ACK handling
    end
```

| Message | Direction | Meaning |
| --- | --- | --- |
| `READY` | Display → PC | Identifies a candidate as the intended dashboard during discovery. |
| `OK` | PC → Display | Confirms discovery. |
| JSON object | PC → Display | Latest aggregate telemetry snapshot. |
| `OK` | Display → PC | Acknowledges a telemetry message. |

The same `OK` token is interpreted according to the current phase and direction. There is no requirement to remember a specific COM port between runs.

### 3. Failure handling and reconnection

A transient missed acknowledgement does not immediately tear down the connection. The daemon counts consecutive missing or unexpected responses and resets that counter on a valid `OK`.

```mermaid
flowchart TD
    TX["Send current JSON snapshot"] -->|"Write succeeds"| RX["Read acknowledgement"]
    TX -->|"Write exception"| WR["Close, rediscover, reopen"]
    WR --> RX
    RX -->|"OK"| A["Reset missed ACK count"]
    RX -->|"Timeout / unexpected line"| M["Increment missed ACK count"]
    RX -->|"Read exception"| RR["Close, rediscover, reopen"]
    M --> N{"3 misses?"}
    N -->|"No"| W["Wait 2 seconds"]
    N -->|"Yes"| AR["Close, rediscover, reopen"]
    AR --> A
    A --> W
    RR --> W
    W --> TX
```

In the implementation, read or write I/O exceptions trigger immediate port closure, rediscovery and reopening. Three consecutive acknowledgement failures trigger the same recovery path. The miss counter is explicitly reset after that threshold-triggered recovery.

This is a **latest-state telemetry protocol**, not a guaranteed-delivery message queue. A failed snapshot is not explicitly retransmitted; a subsequent cycle sends freshly aggregated data. There are no message IDs, checksums or duplicate detection, and acknowledgement timeouts are not evidence that the receiver never processed the message. After a write failure, the loop still proceeds to the acknowledgement step following reconnection; it does not resend the failed payload first.

The principal implementation is in [DataAggregator.cs](EInkDashboard.Daemon/Aggregator/DataAggregator.cs) and [SerialCom.cs](EInkDashboard.SerialManager/SerialCom.cs).

## Payload format

The wire payload is a compact JSON object with five top-level data groups, using the names defined by the serialisation attributes on the data models. Most readings are strings already formatted for display, with `"--"` used for unavailable values.

Illustrative payload (shown pretty-printed here; sent as a single line):

```json
{
  "dateTimeData": {
    "timeHH": "14",
    "timeMM": "32",
    "date": "29 December 2026"
  },
  "weatherData": {
    "location": "London",
    "temp": "12",
    "rainProb": "35",
    "uvi": "2",
    "icon": "cloudy"
  },
  "systemData": {
    "cpu": { "name": "CPU", "temp": "52", "usage": "24" },
    "gpu": { "name": "GPU", "temp": "61", "usage": "48" },
    "ram": { "name": "Memory", "temp": "--", "usage": "65" }
  },
  "gameData": {
    "name": "--",
    "timeElapsed": "--",
    "fpsAvg": "--",
    "fpsMax": "--",
    "fpsMin": "--"
  },
  "spotifyData": {
    "name": "--",
    "artists": "--",
    "image": "--"
  }
}
```

## Getting started

### Requirements

- 64-bit Windows and the .NET 9 SDK.
- A connected serial display/controller that implements the handshake described above.
- Spotify application credentials, an IPGeolocation API key, and an OpenWeather One Call API key.
- Permission to access the relevant hardware sensors and Windows process telemetry. Some metrics may require elevated permissions.

The solution includes PresentMon 2.3.1 (x64) for collecting game performance data and copies its executable to the daemon's build output.

### Configure secrets

From the repository root, set credentials on the **SecretsAccess** project, not the daemon project. This is the assembly from which `Secrets.cs` loads User Secrets.

```powershell
dotnet user-secrets set "Spotify:ClientId" "YOUR_CLIENT_ID" --project .\EInkDashboard.SecretsAccess
dotnet user-secrets set "Spotify:ClientSecret" "YOUR_CLIENT_SECRET" --project .\EInkDashboard.SecretsAccess
dotnet user-secrets set "IpGeolocation:ApiKey" "YOUR_IP_GEOLOCATION_KEY" --project .\EInkDashboard.SecretsAccess
dotnet user-secrets set "OpenWeather:OneCallApiKey" "YOUR_OPENWEATHER_KEY" --project .\EInkDashboard.SecretsAccess
```

For Spotify, configure the redirect URI used by the source code, `http://127.0.0.1:8888/callback`, in your Spotify application. The first authorisation opens a browser for consent; access and refresh tokens are kept in memory. The daemon requests playback-related scopes and validates the returned OAuth state.

### Build and run

```powershell
dotnet restore EInkDashboardDaemon.sln
dotnet build EInkDashboardDaemon.sln
Set-Location EInkDashboard.Daemon
dotnet run
```

The daemon starts its monitors, searches for the dashboard and begins sending telemetry after discovery. Press Esc in the console to exit the main loop.

The game monitor currently uses a source-defined list of executable paths in [GameDataMonitor.cs](EInkDashboard.Monitoring/GameDataMonitoring/GameDataMonitor.cs); adapt these to the games installed on your machine.

## Current scope and next steps

This is a personal dashboard project. The PC-side daemon is implemented here; the display firmware is outside the repository. The configuration UI remains a scaffold. Potential improvements include cancellation-safe serial probing and graceful shutdown, backoff for idle weather polling and unavailable devices, locking all Spotify data mutations (including artwork), per-request HTTP authentication headers, external game configuration, and automated protocol tests using a simulated serial device.

