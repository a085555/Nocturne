# Nocturne for Windows x64

Blood is the default edition of Nocturne. [Download the Windows executable](https://github.com/a085555/Nocturne/releases/latest/download/Nocturne-Blood.exe). It includes 26 public scenes, a live gallery, a local ASCII creator, custom colours, cursor interaction, per-display fitting, full-screen preview and a tray menu. The renderer, Windows integration, UI and resource packer are Blood code. The skull geometry and icon are prebuilt artwork shared with the classic app.

## Run

Keep `Nocturne-Blood.exe` in a writable directory. Open it, choose a scene and monitor, then click **Apply wallpaper**. Exit any other wallpaper host before applying. Windows Explorer must be running. The app creates a child window behind the icons on each chosen display and limits each render buffer to the pixel count of a 4K display.

- Use **F11** for a full-screen preview, **Esc** to return and **Space** to pause or resume. Arrow keys cycle through scenes. Number keys select a card on the current page.
- Close the gallery while a wallpaper is applied to keep it running. Click the eye in the notification area to reopen it. Right-click for scene selection, pause, stop and exit.
- **Exit** preserves the last applied wallpaper. **Stop wallpaper** prevents it from returning next time. Preview and applied settings are stored separately in `Nocturne-Blood.profile.ini` beside the executable. The classic app keeps its own settings.
- **Start with Windows** is optional. It registers the current executable with the current user's Run key as `Nocturne Blood` and passes `--sign-in`. Turn it off before moving the file. With a saved wallpaper the app starts in the tray, otherwise the gallery opens.

## Workspace

The toolbar and library sit around a live preview that follows the canvas aspect ratio. Drag window edges to resize or double-click the toolbar to maximise. Choose a target display and open **Canvas** in the right inspector for automatic sizing, fixed resolutions, aspect locking and orientation. The setting applies to built-in scenes as well as imported media. Existing INI files remain compatible.

Use **Tab** and **Shift+Tab** to move focus, **Enter** to activate a control and **Esc** to dismiss an editor. Press an arrow key to adjust a focused slider, or select its number field to type a value. The preview controls appear on hover or focus. Scene switches and interface animation follow the Windows reduced-motion setting.

Layout, input and focus share the same logical rectangles. Text and vector controls render into a physical-pixel backing surface. The preview has a separate native-pixel surface. It blends scenes for 212 ms, scales to fit without stretching, and leaves overlays out of the desktop and PNG exports. Paused frames and held GIF frames can reuse cached artwork during UI updates.

## Create and My Creations

See the [creator guide](../README.md#make-a-wallpaper) for controls. Source paths and RGB thumbnails are stored with the local settings. Keep the source files and INI private. Each creation records its own colour, framing, motion, canvas size and character settings.

- New imports start in **Depth**. The renderer estimates relative distance from the current frame, smooths a small grid and projects it with cursor-driven lighting and parallax. The picker and Compare use the same projection. No depth files or extra models are needed.
- **React to cursor** steers Depth, Pan, Zoom and Ripple. Switching it off keeps automatic animation running. Older creations retain their motion selections.
- The loader handles file dialogs and conversion on a worker. The renderer shares decoded frames across views and reuses unchanged frames in Still and Play GIF. GIF playback looks up cumulative delays, preserving the timing of variable-rate clips.
- Removal opens inside the gallery with Cancel focused. The confirmation identifies the recipe by thumbnail, name and number. The preview holds still while any active desktop wallpaper keeps playing.
- Static images are sampled at up to 1152 × 720. GIF frames are sampled at up to 640 × 400 and downscaled to fit a 64 MiB decoded cache per source. Independent displays retain their own sources alongside the current preview. Duplicate display assignments can share a resident timeline.
- [Motion Studio](../README.md#motion-studio) saves a normalized 128 × 128 brush mask, effects and a printable character ramp per creation. The preview and wallpaper share a resident creation's mask. The optional audio meter reads the current render endpoint on a separate worker.
- MP4 and WebM import uses an optional local FFmpeg executable. Video and imported packages store normalized artwork in a new `.nframes` file beside the app under **Nocturne Assets**. The local profile references that file. Backups include it.
- The file limit is 64 MiB. Photos may be up to 16,384 pixels per side and 50,331,648 pixels total. GIFs may be up to 4096 pixels per side and 2048 frames, with a combined frame-patch budget of 268,435,456 pixels.
- The preview uses the selected monitor or primary display for Auto. Each live display uses its own dimensions. A manual resolution stays fixed and is fitted inside mismatched screens. PNG export renders the selected moment without the gallery controls.

## Animation detail in 0.2.3

Version 0.2.3 added finer ASCII outlines and new motion to the first 15 scenes. At 65% character size the full-screen grid fits 480 columns at 1920 × 1080 and 512 at 2560 × 1440 before adaptive adjustments. The gallery uses a preview budget of 1.44 million pixels, equivalent to 1600 × 900 at 16:9. Use **F11** to judge the character detail on your display.

Try moving across **Oni Fracture** to separate the mask and set the shards tumbling. Watch **Crimson Eye** for iris movement and reflections along the eyelid. **Night Storm** reflects lightning in the lake, **Sakura Shrine** adds swinging lanterns, and **Liquid Chrome** computes reflections on the visible surface of the knot.

## Mouse interaction in 0.2.2

The gallery wakes on input while paused. Hover transitions invalidate the affected toolbar, library or inspector region. Cursor motion eases back to neutral past the preview edges, and the animated scenes smooth sudden pointer movement before using it to drive effects. The four scenes with drifting embers group them by opacity to reduce drawing work without changing the character grid or particle count.

## Build

Use [Blood 0.0.28 for Windows x64](https://github.com/anomalyco/blood/releases/tag/v0.0.28) with LLVM, the Microsoft x64 C++ libraries and the Windows SDK. See the [Windows toolchain guide](https://github.com/anomalyco/blood/blob/dev/docs/windows-bootstrap.md). From a developer PowerShell prompt with Blood on PATH, run this from the repository root.

```powershell
.\build.ps1 -Test
```

The output is `dist\Nocturne-Blood.exe`. The build script compiles the Blood packer and native app, then embeds the icon and model. The Microsoft runtime is linked statically. The app uses Windows GDI+ and Win32. No .NET, compiler, font packages or network connection are needed at run time on a standard Windows 10 or 11 x64 desktop.

The optional `-Clip` parameter uses FFmpeg at build time to read a local clip. The packer takes the first 94 silent frames at 30 fps, separates luminance from red detail and embeds the compressed result in a separate Personal executable. The additional scene is tuned for a specific eye animation. Keep the source clip, local frame data and Personal build private.

## Public release signatures

Ordinary source builds stay unsigned and do not auto-update. The maintainer runs `tools/Sign-Release.ps1` on the freshly packaged public build, then tests those exact bytes. This requires the existing non-exportable Windows user key for the public key pinned in `trust.blood`. Losing the key requires a manual distribution of a new trust root.

The PE overlay contains the 16-byte ASCII marker `Nocturne:Blood:1`, a 32-byte space-padded release tag and a 64-byte ECDSA P-256 signature (P1363) over the SHA-256 hash of everything before the signature. The app checks the GitHub asset digest over the entire EXE separately. This provides app-level verification. The EXE has no Authenticode certificate.

Signed builds use WinHTTP and GitHub Releases. The application and wallpaper work offline. See [updates and recovery](../README.md#updates-and-recovery) for settings and local files.

## Verification

Run these modes from a scratch folder using `Start-Process -Wait -PassThru` and check the exit code. The modes write their output to the working directory.

| Mode | What it checks |
| --- | --- |
| `--verify` | Parallel and serial image agreement, Moonlit Duel pixel comparisons one minute apart, preview scaling at three sizes, motion, non-empty output, screen proportions and detail limits. Writes `screen-checks.txt`. |
| `--smoke` | Checks native input, toolbar, gallery, inspector, keyboard traversal, monitor selection and the creator. Writes `smoke.txt`, a 1232 × 844 `studio.bgra` and five offscreen workspace captures at 100%, 125%, 150%, 175% and 200%. Physical sizes are in the log. |
| `--smoke "image-or-animation"` | Adds a local fixture, checks iris isolation, playback, cursor response at a fixed timestamp and saved recipes. Captures the editor and removal prompt, PNG exports, animation samples and render timings. Use an empty scratch folder. |
| `--outputs` | Measures a moving cursor across three simultaneous render jobs, including preview resampling. Writes `outputs.csv`. |
| `--settings-test` | Samples the performance panel and checks GitHub release metadata through the worker without installing or changing a user profile. |
| `--verify-signature` | Checks the running public build against its embedded version and key. Returns 9 for an invalid signature. |
| `--check-github` | Checks stable and preview metadata and validates the current stable asset in memory. Writes `release-check.txt`. |
| `--profile-test "image-or-animation"` | Exercises migration, a full local backup, source decoding, updater cleanup, archived profile restore, undo and incomplete backup handling in a new scratch directory. |
| `--shell-test` | Adds a short-lived one-pixel window on each display and checks the notification icon. Leaves sign-in unchanged. |
| `--benchmark` or `--4k` | Scene render times at 1080p or 4K with 65% character size, three warm-up frames and 40 measured frames per scene. |
| `--capture` | Raw 1600 × 900 BGRA reference frames. The Personal edition also captures the private scene. |
| `--gallery-test` | Six seconds of live gallery updates with no applied wallpaper. An optional image path exercises the background importer. |

### Frame pacing

Generated wallpapers default to a shared 60 Hz presentation clock. Settings can override the frame rate. Each output draws complete bands of character rows in parallel. The bands share the source, glyphs and lighting while writing directly to separate parts of the output buffer. Panorama mode renders a single native virtual canvas and copies each screen's rectangle.

The GIF timeline uses the centre of each presentation interval. This accounts for the alternating 10 and 20 ms delays common in 60 fps GIFs. **Play GIF** reuses held frames, while the other motion effects keep animating between them. At 1× speed, playback follows the original loop duration. The smoke test compares parallel and serial pixels across different aspect ratios, colours, styles and motion effects.

Built-in scenes retain adaptive detail and refresh-based pacing. For example, a 165 Hz screen alone targets 55 fps and a 165 Hz plus 60 Hz pair targets 60 fps. The actual rate depends on hardware and system load. Running another wallpaper host on the same monitors can cause uneven motion.
