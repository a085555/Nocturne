# Nocturne for Windows x64

Blood is the default edition of Nocturne. [Download the Windows executable](https://github.com/a085555/Nocturne/releases/latest/download/Nocturne-Blood.exe). It contains the 15 public scenes, a live gallery, seven palettes, cursor interaction, per-display fitting, full-screen preview and a tray menu. The renderer, Windows integration, UI and resource packer are Blood code. The skull geometry and icon are prebuilt artwork shared with the classic app.

## Run

Keep `Nocturne-Blood.exe` in a writable directory. Open it, choose a scene and monitor, then click **Apply wallpaper**. Exit any other wallpaper host before applying. Windows Explorer must be running. The app creates a child window behind the icons on each chosen display and limits each render buffer to the pixel count of a 4K display.

- Use **F11** for a full-screen preview, **Esc** to return and **Space** to pause or resume. Arrow keys cycle through scenes. Number keys select a card on the current page.
- Close the gallery while a wallpaper is applied to keep it running. Click the eye in the notification area to reopen it. Right-click for scene selection, pause, stop and exit.
- **Exit** preserves the last applied wallpaper. **Stop wallpaper** prevents it from returning next time. Preview and applied settings are stored separately in `Nocturne-Blood.ini` beside the executable. The classic app keeps its own settings.
- **Start with Windows** is optional. It registers the current executable with the current user's Run key as `Nocturne Blood` and passes `--sign-in`. Turn it off before moving the file. With a saved wallpaper the app starts in the tray, otherwise the gallery opens.

## Animation detail in 0.2.3

The 15 public scenes have finer ASCII outlines and new motion. At 65% character size the full-screen grid fits 480 columns at 1920 × 1080 and 512 at 2560 × 1440. The height stays the same. The gallery scales its own 1600 × 900 preview to the window. Use **F11** to judge the character detail on your display.

Try moving across **Oni Fracture** to separate the mask and set the shards tumbling. Watch **Crimson Eye** for iris movement and reflections along the eyelid. **Night Storm** reflects lightning in the lake, **Sakura Shrine** adds swinging lanterns, and **Liquid Chrome** computes reflections on the visible surface of the knot.

## Mouse interaction in 0.2.2

Moving across the gallery redraws just the affected cards or Apply button. Dragging a slider refreshes the slider area and preview. The gallery wakes on input while paused. Cursor motion eases back to neutral past the preview edges, and the animated scenes smooth sudden pointer movement before using it to drive effects. The four scenes with drifting embers group them by opacity to reduce drawing work without changing the character grid or particle count.

## Build

Use [Blood 0.0.28 for Windows x64](https://github.com/anomalyco/blood/releases/tag/v0.0.28) with LLVM, the Microsoft x64 C++ libraries and the Windows SDK. See the [Windows toolchain guide](https://github.com/anomalyco/blood/blob/dev/docs/windows-bootstrap.md). From a developer PowerShell prompt with Blood on PATH, run this from the repository root.

```powershell
.\build.ps1 -Test
```

The output is `dist\Nocturne-Blood.exe`. The build script compiles the Blood packer and native app, then embeds the icon and model. The Microsoft runtime is linked statically. The app uses Windows GDI+ and Win32. No .NET, compiler, font packages or network connection are needed at run time on a standard Windows 10 or 11 x64 desktop.

The optional `-Clip` parameter uses FFmpeg at build time to read a local clip. The packer takes the first 94 silent frames at 30 fps, separates luminance from red detail and embeds the compressed result in a separate Personal executable. The additional scene is tuned for a specific eye animation. Keep the source clip, local frame data and Personal build private.

## Verification

Run these modes from a scratch folder using `Start-Process -Wait -PassThru` and check the exit code. The modes write their output to the working directory.

| Mode | What it checks |
| --- | --- |
| `--verify` | Parallel and serial image agreement, preview scaling at three sizes, motion, non-empty output, screen proportions and detail limits. Writes `screen-checks.txt`. |
| `--smoke` | Window, gallery, mouse and keyboard messages, display list. Writes `smoke.txt` and a 1120 × 818 BGRA image. |
| `--shell-test` | Adds a short-lived one-pixel window on each display and checks the notification icon. Leaves sign-in unchanged. |
| `--benchmark` or `--4k` | Scene render times at 1080p or 4K with 65% character size, three warm-up frames and 40 measured frames per scene. |
| `--capture` | Raw 1600 × 900 BGRA reference frames. The Personal edition also captures the private scene. |
| `--gallery-test` | Six seconds of live gallery updates with default settings and no applied wallpaper. |

The gallery and each display render into separate buffers in parallel. The main thread presents completed frames on a timer. The target cadence is close to 60 frames per second and uses a whole number of refreshes per frame on the slowest selected screen. For example, a 165 Hz display alone targets 55 FPS and a 165 Hz plus 60 Hz pair targets 60 FPS. Fine grids and demanding scenes can still miss that target. Running a second wallpaper host on the same monitors can cause uneven motion. Explorer's wallpaper host can vary between Windows releases. Use the classic version if a system does not expose a suitable background layer.
