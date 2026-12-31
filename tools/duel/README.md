# Moonlit Duel film tools

Run from the repository root in a Windows Blood build shell with Node.js, FFmpeg and ffprobe on PATH. The script builds an isolated console entry point in `build/direction`. It uses the app's existing Blood composition, Consolas atlas and parallel ASCII renderer. No video reference or audio is required by the renderer.

```powershell
.\build.ps1 -Test
$check = Start-Process .\dist\Nocturne-Blood.exe -ArgumentList '--verify' -Wait -PassThru -WindowStyle Hidden
if ($check.ExitCode) { throw 'Nocturne verification failed' }
.\dist\Nocturne-Blood.exe
```

Open **Originals → page 2 → Moonlit Duel**. At 1.00× the silent wallpaper repeats after one minute. Pointer motion and colour controls stay live. The movie exporter uses a centred pointer, the original palette and a fixed 60 fps.

## Render

```powershell
.\tools\duel\film.ps1 -Start 2490 -Frames 120 -Name counter -Locked -Bare
.\tools\duel\film.ps1 -NoBuild -Start 2524 -Frames 1 -Name step -Markers -Raw
.\tools\duel\film.ps1 -NoBuild -Name blocking -Gray -Locked -Bare -Width 1280 -Height 720
.\tools\duel\film.ps1 -NoBuild -Ending Cinematic -RawFrame 3360
.\tools\duel\film.ps1 -NoBuild -Ending Loop -RawFrame 2524
```

The first sample is zero, the last is 3599. Omit `-NoBuild` after editing source. Add `-Nvenc` on a supported NVIDIA GPU. The default is libx264. `-NoVideo` only writes the trace. `-Gray` is a viewing aid. `-Bare` removes effects, retaining story props. Each MP4 is silent. The trace contains absolute frame indices, one row per frame and a single ID per cue. Joint positions use hundredths of a fighter-space unit, the lamp centre uses hundredths of a scene unit, and light and strength use hundredths. Transform joints into scene space with x × 0.9 and y × 0.9 + 28.5 before camera projection. The paint CSV contains per-frame microseconds, excluding video encoding. The optional raw sample is a tightly packed BGR0 frame.

## Mix and review

Use Python 3.10+ with NumPy. Supply an original 60-second WAV that you have permission to use. The local score, generated mix, QA footage and user media stay out of the repository and the wallpaper package. Run the last two full renders above first. The following commands write both final MP4s into `previews/Nocturne` and keep the five separate audio stems in `build/direction`.

```powershell
python -B tools/duel/mix.py --score .\score.wav
python -B tools/duel/measure.py build/direction/Moonlit-Duel-Cinematic-trace.csv
python -B tools/duel/measure.py build/direction/Moonlit-Duel-Loop-trace.csv
python -B tools/duel/check_mix.py
python -B tools/duel/check_video.py
```

Use `--ending Loop` or `--ending Cinematic` for one mix. Control linear gains independently through `--ambience`, `--movement`, `--weapons`, `--impacts` and `--music`. All Foley is procedurally generated with fixed seeds. A 48 kHz stereo frame contains 800 sample pairs per video frame. The checks decode both AAC tracks, compare contact offsets to the WAVs, inspect every frame timestamp and checksum, check the loop join and compare two uncompressed crops with the encoded video.
