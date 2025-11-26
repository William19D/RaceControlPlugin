# Race Control Plugin

A comprehensive race control and monitoring plugin for AssettoServer that provides safety car functionality, track limit monitoring, collision detection, and detailed session statistics.

## Features

### 🚨 Safety Car Management
- Toggle safety car status with admin commands
- Automatic broadcast messages to all drivers
- Configurable repeat intervals for safety car warnings
- Session logging of all safety car activations/deactivations

### 📊 Track Limits Monitoring
- Real-time tracking of track limit violations per driver
- Per-lap tracking of cuts/violations
- Automatic warnings when threshold is exceeded
- Broadcast alerts for drivers with excessive violations
- Detailed logging of all track limit incidents

### 💥 Collision Detection
- Automatic detection and logging of car-to-car collisions
- Configurable minimum speed threshold for collision registration
- Records collision speed, location, and lap numbers
- Prevents duplicate collision reports
- Live broadcast notifications of collisions
- Comprehensive collision history and statistics

### 📈 Driver Statistics
- Individual driver stats (track limits, collisions, laps)
- Session-wide statistics overview
- Connection duration tracking
- Steam ID tracking for identification
- Per-lap breakdown of track limit violations

### 📝 Logging
- Persistent log file for all race control events
- Automatic session initialization with server/track info
- Collision records with timestamps and locations
- Track limit violations log
- Driver session summaries on disconnect

## Installation

1. Build the plugin:
   ```bash
   dotnet build -c Release
   ```

2. Copy the built DLL from `bin/Release/net8.0/` to your AssettoServer plugins folder

3. Configure the plugin in your `extra_cfg.yml` file (see Configuration section)

4. Restart AssettoServer

## Configuration

Add the following section to your `extra_cfg.yml`:

```yaml
---
!RaceControlConfiguration
# Safety Car messages
SafetyCarMessage: "🚨🚨🚨 SAFETY CAR DEPLOYED 🚨🚨🚨"
SafetyCarEndMessage: "✅ SAFETY CAR IN - GREEN FLAG ✅"

# Repeat safety car message every N seconds (0 = no repeat)
SafetyCarRepeatIntervalSeconds: 10

# Track limits warning threshold
TrackLimitWarningThreshold: 3

# Collision detection settings
EnableCollisionLog: true
MinCollisionSpeedKph: 20

# Log file path
LogFilePath: "race_control_log.txt"
```

### Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `SafetyCarMessage` | string | "🚨🚨🚨 SAFETY CAR DEPLOYED 🚨🚨🚨" | Message displayed when safety car is activated |
| `SafetyCarEndMessage` | string | "✅ SAFETY CAR IN - GREEN FLAG ✅" | Message displayed when safety car is deactivated |
| `SafetyCarRepeatIntervalSeconds` | int | 10 | Interval to repeat safety car message (0 = no repeat) |
| `TrackLimitWarningThreshold` | int | 3 | Number of track limits before broadcast warning |
| `EnableCollisionLog` | bool | true | Enable collision detection and logging |
| `MinCollisionSpeedKph` | float | 20 | Minimum speed (km/h) to register a collision |
| `LogFilePath` | string | "race_control_log.txt" | Path to the race control log file |

## Commands

### Player Commands

| Command | Aliases | Description |
|---------|---------|-------------|
| `/stats` | `/mystats` | View your own statistics (track limits, collisions, lap) |
| `/scstatus` | `/status` | Check current safety car status |
| `/rchelp` | `/racecontrol` | Display plugin help and available commands |

### Admin Commands

| Command | Aliases | Description |
|---------|---------|-------------|
| `/sc` | `/safetycar` | Toggle safety car on/off |
| `/allstats` | `/tracklimits`, `/tl` | View all driver statistics |
| `/collisions` | `/crashes` | View collision summary |

## Usage Examples

### Basic Player Usage
```
/stats
📊 Statistics for PlayerName:
• Total Track Limits: 2
• Collisions: 0
• Current Lap: 5
• Per lap: V2=1 V4=1
```

```
/scstatus
🚨 Safety Car ACTIVE - Maintain positions
```

### Admin Usage
```
/sc
Safety Car 🚨 ACTIVATED

/allstats
📊 SESSION STATISTICS:
━━━━━━━━━━━━━━━━━━━━━━━━
• Driver1: 5 TL, 2 COL
• Driver2: 2 TL, 0 COL
━━━━━━━━━━━━━━━━━━━━━━━━
Total collisions: 3

/collisions
💥 COLLISIONS (3 total):
• Driver1 vs Driver2 @ 85 km/h
• Driver3 vs Driver4 @ 120 km/h
• Driver1 vs Driver3 @ 45 km/h
```

## Log File Format

The plugin generates a detailed log file with the following information:

```
=== Race Control Log - Session started: 2025-11-25 14:30:00 ===
Server: My Racing Server
Track: spa
============================================

[2025-11-25 14:32:15] TRACK LIMIT | Driver1 | Lap 2 | Violations in lap: 1 | Total: 1
[2025-11-25 14:35:42] COLLISION | Driver1 (Lap 3) vs Driver2 (Lap 3) | Speed: 85 km/h | Position: (245, 12, -1024)
[2025-11-25 14:40:00] SAFETY CAR | ACTIVATED by AdminName
[2025-11-25 14:45:30] SAFETY CAR | DEACTIVATED by AdminName
[2025-11-25 15:00:00] DRIVER SUMMARY | Driver1 (Steam: 76561198012345678) | Session time: 28 min | Track Limits: 5 | Collisions: 2
```

## Technical Details

### Requirements
- AssettoServer
- .NET 8.0 or higher

### Dependencies
- AssettoServer.Server
- AssettoServer.Shared
- Autofac (dependency injection)
- Serilog (logging)

### Architecture
- **RaceControlPlugin.cs**: Plugin entry point and Autofac registration
- **RaceControlService.cs**: Main background service handling events and logic
- **RaceControlModule.cs**: Chat command handlers using Qmmands
- **RaceControlConfiguration.cs**: Configuration model
- **Models.cs**: Data models for collisions, violations, and statistics

## Events Tracked
- Client connect/disconnect
- Lap completion
- Collisions between cars
- Track limit violations (cuts)

## Thread Safety
- Uses `ConcurrentDictionary` for driver statistics
- Lock-based synchronization for file logging
- Background service with cancellation token support

## Contributing
Feel free to submit issues and pull requests to improve the plugin.

## License
This plugin is provided as-is for use with AssettoServer.

## Author
Developed for enhanced race control and monitoring in Assetto Corsa Competizione servers.
