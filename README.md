# HVNC Command Plugin for Tuoni

Hidden VNC (hVNC) command plugin that creates a hidden Windows desktop and streams
the screen back to the operator via dirty-rectangle tile compression. Supports
mouse click/move/drag/scroll, keyboard input, launching processes on the hidden
desktop, and interactive desktop icon interaction.

![HVNC Demo](docs/hvnc_demo.gif)

## Features

- **Hidden Desktop**: Creates an isolated Windows desktop invisible to the target user
- **Desktop Background**: Captures the real desktop wallpaper and icons as the background layer
- **Taskbar Display**: Captures and renders the real Windows taskbar at the bottom of every frame
- **Desktop Icon Interaction**: Double-click desktop icons to launch apps; single-click to select; queries the real desktop's SysListView32 for accurate icon positions
- **Dirty-Rect Streaming**: Only changed screen tiles are sent each frame, minimizing bandwidth
- **Deflate Compression**: Tiles are deflate-compressed and base64-encoded for transport
- **Mouse Injection**: Click, double-click, right-click, scroll, drag, and move
- **Keyboard Injection**: Key press/release, character typing, modifier keys (Ctrl/Shift/Alt/Win)
- **Process Launch**: Start any program on the hidden desktop
- **Shell Integration**: Win key opens Start menu, Win+E opens Explorer, Win+R opens Run dialog
- **Menu Support**: Popup menu detection and proper item selection via MN_SELECTITEM
- **Caption Buttons**: DPI-aware close/minimize/maximize button detection
- **Interactive Viewer**: Standalone Python web UI with real-time canvas rendering and input forwarding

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
  "path": "notepad.exe"
}
```

### Stop Session

```json
{
  "type": "stop"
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

| Option | Default | Description |
| --- | --- | --- |
| `--tuoni` | `https://localhost:8443` | Tuoni server URL |
| `--user` | `tuoni` | Tuoni username |
| `--pass` | `tuoni123` | Tuoni password |
| `--agent` | auto-detect | Agent GUID (finds first agent with an active HVNC command) |
| `--cmd` | auto-detect | HVNC command ID (finds first ONGOING HVNC command) |
| `--port` | `8888` | Local HTTP port for the viewer UI |

The viewer auto-detects an active HVNC command, sets agent sleep to 0, and opens a
canvas UI at `http://localhost:<port>` with mouse/keyboard forwarding and app launch.

The viewer toolbar provides:
- **Launch App** button — opens a prompt to launch any executable on the hidden desktop
- **Win** button — sends the Windows key to open the Start menu
- **Enter** button — sends the Enter key
- **Stop** button — stops the HVNC session and cleans up the hidden desktop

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

## Known Limitations

### Windows 11 Shell on Hidden Desktops

On Windows 11 (Build 22631+), `CreateDesktopW` hidden desktops do not get a fully
initialized shell. When `explorer.exe` is launched on a hidden desktop, it does
**not** create `Progman`, `Shell_TrayWnd`, or `WorkerW` windows on that desktop.
This is because Windows 11's shell is UWP/XAML-based and tightly coupled to the
primary desktop via COM registration.

**Impact**: The taskbar and desktop icons shown in HVNC are visual captures from
the real desktop (via `PrintWindow`). They are displayed accurately but have
limited interactivity:

| Feature | Status | Notes |
| --- | --- | --- |
| Desktop wallpaper + icons | ✅ Displayed | Captured from real `Progman` window |
| Taskbar | ✅ Displayed | Captured from real `Shell_TrayWnd` |
| Double-click desktop icons | ✅ Works | Queries `SysListView32` for icon position, launches on hidden desktop |
| Single-click desktop icons | ⚠️ Partial | Forwards to real `SysListView32` (selection highlight on real desktop) |
| Right-click desktop context menu | ⚠️ Partial | Forwards to real `SHELLDLL_DefView`; menu appears on real desktop |
| Taskbar interaction | ⚠️ Partial | Clicks forwarded to real `Shell_TrayWnd`; affects real desktop |
| Start menu | ❌ Not available | UWP `StartMenuExperienceHost` doesn't launch on hidden desktops |
| Application menu bars (File/Edit) | ⚠️ Partial | Non-client area clicks need `WM_NCLBUTTONDOWN` handling |
| App windows (Notepad, Edge, cmd, etc.) | ✅ Full | Full interaction — click, type, scroll, drag, resize, close |

### Other Limitations

- **Resolution**: Fixed to the target's primary monitor resolution
- **Multi-monitor**: Only the primary monitor is captured
- **DPI scaling**: Not fully handled for high-DPI displays
- **Alpha channel**: Windows GDI bitmaps have alpha=0; forced to 255 in capture code
- **Frame rate**: Limited by agent callback interval and Tuoni API throughput

## Future Improvements

1. **Full shell on hidden desktop**: Investigate COM registration manipulation or
   `ShellExperienceHost.exe` / `sihost.exe` launching to get a real shell on the
   hidden desktop. This would enable native Start menu, taskbar, and desktop
   right-click functionality.

2. **Application menu bar clicks**: Add `WM_NCLBUTTONDOWN`/`WM_NCLBUTTONUP` handling
   for `HTMENU` hit-test results to enable File/Edit/View menu interaction.

3. **Desktop right-click context menu**: Use `TrackPopupMenu` on the hidden desktop
   thread to show a real shell context menu, or create a custom popup with common
   desktop actions (New Folder, Open Terminal, Refresh, etc.).

4. **Multi-monitor support**: Enumerate monitors with `EnumDisplayMonitors` and
   allow the operator to select which monitor to capture.

5. **Resolution scaling**: Allow the operator to request a specific output resolution,
   with server-side scaling of the captured frames.

6. **Clipboard sync**: Bridge clipboard content between the hidden desktop and the
   operator's machine for copy/paste operations.

7. **File transfer integration**: Drag-and-drop file upload/download between the
   operator viewer and the hidden desktop.

8. **Performance**: JPEG/WebP tile compression for lower bandwidth usage; adaptive
   frame rate based on activity level; partial frame updates instead of full redraws.

9. **Window management toolbar**: Add a viewer-side window list showing all windows
   on the hidden desktop with quick-switch, minimize, and close buttons.

## License

MIT
