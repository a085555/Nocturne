# Nocturne

[![Built with Blood](docs/blood.svg)](blood/)

**[Download Nocturne-Blood.exe](https://github.com/a085555/Nocturne/releases/latest/download/Nocturne-Blood.exe)** · [Release notes](https://github.com/a085555/Nocturne/releases/latest) · [Build from source](#build-from-source)

Nocturne draws 15 animated ASCII wallpapers behind your Windows desktop icons. Guide a blinking eye with the cursor, tilt the rings of a planet or watch lightning ripple across a lake. Choose a palette, change the character size and apply the scene to one monitor or all of them.

**Blood is the default edition.** It runs as a single portable executable on Windows 10 and 11 x64 with Windows Explorer. No installer or .NET runtime is required.

![Nocturne Blood gallery showing Crimson Eye, the scene list and wallpaper controls](docs/studio.png)

## Getting started

1. Save `Nocturne-Blood.exe` in a writable folder and open it.
2. Choose **Originals** or **Anime** and select a scene. Move the cursor over the preview. Press **F11** to view it full screen and **Esc** to return.
3. Choose a display or **All displays**, then select **Apply wallpaper**. Each screen gets its own fitted view.
4. Close the gallery to keep the wallpaper running. Click the eye in the notification area to reopen it, or right-click to change scenes, pause, stop or exit.

The gallery and applied wallpaper have separate settings in `Nocturne-Blood.ini` beside the executable. **Exit** keeps the last wallpaper for your next launch. **Stop wallpaper** clears that choice until you apply a scene again.

**Start with Windows** is off by default. Turn it on to launch at sign-in. If you have an active wallpaper, Nocturne starts in the tray. Turn the switch off before moving the executable, then turn it back on from its new location.

### Updating or switching from classic

- **Already using Blood?** Exit from the tray menu and replace the executable in the same folder. Keep your INI file. If you already have Blood v0.2.3, the change to the default edition requires no reinstall.
- **Using classic C#?** Turn off **Start with Windows** in classic if enabled, then exit it before applying a Blood wallpaper. Blood keeps its own settings. Choose your scene and sign-in preference once in Blood.

## Scenes

| Originals | Interaction |
| --- | --- |
| Crimson Eye | A slit pupil locks onto the cursor, contracts and blinks. |
| Event Horizon | Tilt the glowing streams orbiting a black hole. |
| Revenant | Turn a 3D skull through moving light. |
| Undertow | Guide a pulsing jellyfish as its tentacles drift. |
| Ember Moth | Stir patterned wings and antennae. |
| Cassini | Tilt a ringed planet as three moons orbit. |
| Double Helix | Twist a pair of strands with a traveling pulse. |
| Velvet Bloom | Tilt a rose through successive layers of unfolding petals. |
| Night Storm | Steer rain over a mountain range. Includes animated lightning. |
| Liquid Chrome | Rotate a reflective three-dimensional knot. |

| Anime | Interaction |
| --- | --- |
| Oni Fracture | Draw apart a horned mask in a cloud of embers. |
| Spirit Blade | Guide a swordsman's blade through flowing ribbons of light. |
| Scarlet Moon | Move the view across a rooftop silhouette and a flock of birds. |
| Chakra Pulse | Steer a spiraling ball of energy above an open palm. |
| Sakura Shrine | Change the direction of petals blowing past a shrine. |

Number keys select scenes in the open collection. **0** selects the tenth original. Press **Space** to pause or resume both the gallery and the wallpaper.

## Character detail and displays

At the default **65%** character size, the grid fits 480 columns at 1920 × 1080 and 512 at 2560 × 1440. Move the slider toward **40%** for finer detail or **100%** for larger characters. Fine grids use more CPU. Select **Apply wallpaper** to update the desktop.

Nocturne reads monitor bounds, offsets, scaling and refresh rates. Each render buffer is capped at the pixel count of a 4K screen. **Pause in full screen** suspends wallpaper rendering on the display covered by a full-screen application. Windows Explorer provides the desktop layer, so alternative shells and shell updates can affect compatibility. The executable is unsigned.

## Build from source

The `main` branch builds the native Blood edition by default. Follow the [Windows toolchain instructions](blood/README.md#build), then run this from the repository root in PowerShell.

```powershell
.\build.ps1 -Test
```

This checks the Blood package, runs lint and tests, and produces `dist\Nocturne-Blood.exe`. The existing `build-blood.ps1` entry point also works. The [Blood guide](blood/README.md) covers the renderer, resource packer and verification modes.

## Classic edition

[Download classic v1.1.0](https://github.com/a085555/Nocturne/releases/download/v1.1.0/Nocturne.exe) · [Classic source](https://github.com/a085555/Nocturne/tree/v1.1.0) · [Classic scene video](https://github.com/a085555/Nocturne/releases/download/v1.1.0/Nocturne.mp4)

The C# and WPF sources remain in `src/`. With .NET Framework 4.8 and a recent .NET SDK installed, run `.\build.ps1 -Classic` to build `dist\Nocturne.exe`. Add `-Test` for classic rendering checks. The legacy `-Quick` switch selects the classic compile-only path.

Nocturne is a solo project maintained by [a085555](https://github.com/a085555).
