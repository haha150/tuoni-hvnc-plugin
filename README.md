# HVNC Command Plugin for Tuoni

Hidden VNC (hVNC) command plugin that creates a hidden Windows desktop and streams
the screen back to the operator via dirty-rectangle tile compression. Supports
mouse click/move/drag/scroll, keyboard input, and launching processes on the
hidden desktop.

## Features

- **Hidden Desktop**: Creates an isolated Windows desktop invisible to the target user
- **Dirty-Rect Streaming**: Only changed screen tiles are sent each frame, minimizing bandwidth
- **Deflate Compression**: Tiles are deflate-compressed and base64-encoded for transport
- **Mouse Injection**: Click, double-click, right-click, scroll, drag, and move
- **Keyboard Injection**: Key press/release, character typing, modifier keys (Ctrl/Shift/Alt/Win)
- **Process Launch**: Start any program on the hidden desktop
- **Shell Integration**: Win key opens Start menu, Win+E opens Explorer, Win+R opens Run dialog
- **Menu Support**: Popup menu detection and proper item selection via MN_SELECTITEM
- **Caption Buttons**: DPI-aware close/minimize/maximize button detection

## Supported Platforms

| Platform | Architecture | Status |
| --- | --- | --- |
| Windows | x86 | ✅ Supported |
| Windows | x64 | ✅ Supported |
| Linux | x64 | ❌ Not supported (returns error) |

HVNC requires Windows desktop APIs (`CreateDesktopW`, `PrintWindow`, `EnumDesktopWindows`)
and is fundamentally a Windows-only capability.

## Configuration

The command accepts an optional JSON configuration:

```json
{
  "process": "explorer.exe",
  "tile_size": 64
}
```

| Field | Type | Default | Description |
| --- | --- | --- | --- |
| `process` | string | `explorer.exe` | Process to launch on the hidden desktop |
| `tile_size` | integer | `64` | Pixel dimension of dirty-rect tiles (32–128) |

### Example configurations

| Name | Configuration | Description |
| --- | --- | --- |
| `default` | `{}` | Explorer on hidden desktop with 64px tiles |
| `chrome` | `{"process":"chrome.exe"}` | Chrome browser on hidden desktop |
| `custom-tiles` | `{"process":"explorer.exe","tile_size":48}` | Smaller tiles for lower bandwidth |

## Command Updates (Input Injection)

While the HVNC session is running, send updates to inject input:

### Mouse

```json
{
  "type": "mouse",
  "x": 500,
  "y": 300,
  "button": "left",
  "action": "click"
}
```

| Field | Type | Required | Values |
| --- | --- | --- | --- |
| `type` | string | ✅ | `"mouse"` |
| `x` | integer | ✅ | Screen X coordinate |
| `y` | integer | ✅ | Screen Y coordinate |
| `button` | string | | `left`, `right`, `middle` (default: `left`) |
| `action` | string | | `click`, `move`, `dblclick`, `drag`, `scroll`, `down`, `up` (default: `click`) |
| `scroll_delta` | integer | | Scroll amount (positive=up, default: 0) |
| `sx`, `sy` | integer | | Drag start coordinates |

### Keyboard

```json
{
  "type": "key",
  "vk_code": 13,
  "action": "press"
}
```

| Field | Type | Required | Description |
| --- | --- | --- | --- |
| `type` | string | ✅ | `"key"` |
| `vk_code` | integer | | Windows virtual key code |
| `char` | string | | Unicode character to type |
| `action` | string | | `press`, `down`, `up` (default: `press`) |
| `modifiers` | integer | | Bitmask: 1=Ctrl, 2=Shift, 4=Alt, 8=Win |

### Launch Process

```json
{
  "type": "launch",
  "cmd": "notepad.exe"
}
```

## Output Format

The command streams JSON frames as text results:

### Status message
```json
{"t":"status","msg":"Hidden desktop created: HVNC_12345"}
```

### Screen frames
```json
{
  "t": "full",
  "w": 1920,
  "h": 1080,
  "tiles": [
    {"x": 0, "y": 0, "w": 64, "h": 64, "d": "<base64-deflate-BGRA>"}
  ]
}
```

Frame types: `full` (first frame, resolution change, or periodic 5-second refresh),
`diff` (only changed tiles). Tile data (`d`) is raw BGRA pixels compressed with
raw deflate (no zlib wrapper) and base64-encoded.

## Interactive Viewer

A standalone web-based viewer is included for interacting with the HVNC session:

```sh
python3 viewer/hvnc_viewer.py --tuoni https://your-tuoni:8443 --port 8888
```

The viewer auto-detects an active HVNC command, sets agent sleep to 0, and opens a
canvas UI at `http://localhost:8888` with mouse/keyboard forwarding and app launch.

## Build

Requires a Linux shell (WSL on Windows), GNU Make, and Docker configured for
Linux containers. From this folder, run:

```sh
make build
```

The plugin JAR and supported execution artifacts are written to `build/`.

Install to a running Tuoni server:

```sh
make install
```

This copies the JAR into `PLUGIN_DIR` (default: `/srv/tuoni/plugins/server`)
and runs `tuoni server restart`. Use `PLUGIN_DIR=/path/to/plugins` or
`TUONI=/path/to/tuoni` to override the destination or executable.

## Architecture

```
┌─────────────────────┐     ┌──────────────────────┐
│   Tuoni Server      │     │   Windows Agent       │
│                     │     │                       │
│  HvncCommand.java   │◄────│  exec-unit (C#/C++)   │
│  - parse frames     │     │  - CreateDesktopW     │
│  - encode updates   │     │  - PrintWindow capture│
│  - stream to UI     │     │  - PostMessage inject │
│                     │────►│  - Deflate compress   │
│  (config/updates)   │     │  - Base64 encode      │
└─────────────────────┘     └──────────────────────┘
```

## Project Files

| File | Purpose |
| --- | --- |
| `java-plugin/src/main/java/.../HvncCommandPlugin.java` | Plugin initialization and command template registration |
| `java-plugin/src/main/java/.../HvncCommandTemplate.java` | Name, description, schema, compatibility, validation, and factory |
| `java-plugin/src/main/java/.../HvncCommand.java` | SDK command serialization, streaming result parsing, update encoding, and cleanup hooks |
| `java-plugin/src/main/java/.../HvncConfiguration.java` | Configuration schema, validation, and native payload serialization |
| `java-plugin/src/main/java/.../HvncUpdateConfiguration.java` | Update payload (mouse/key/launch) validation and encoding |
| `java-plugin/src/main/java/.../HvncCommandConfigurationSchema.java` | Operator-facing JSON Schema definition |
| `exec-code/win/Program.cs` | Managed Windows (.NET) HVNC implementation |
| `exec-code/win-native/command-hvnc/Main.cpp` | Native Windows (C++) HVNC implementation |
| `exec-code/linux/command-hvnc/Main.cpp` | Linux stub (returns "Windows only" error) |
| `viewer/hvnc_viewer.py` | Standalone web-based interactive HVNC viewer |

## License

MIT
