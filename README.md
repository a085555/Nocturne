# Nocturne

**Blood preview branch** · [Build the native Windows edition](blood/README.md) · [Classic source](https://github.com/a085555/Nocturne/tree/main)

The native edition in `blood/` includes the same 15 scenes, interactive gallery and per-display wallpaper controls. Use `.\build-blood.ps1 -Test` for the native build. It saves its own settings. The stable downloads and .NET Framework instructions below are for the classic C# edition.

Nocturne draws animated ASCII wallpapers behind the Windows desktop icons. Choose from 15 scenes, move the cursor to interact, and tune the character size, palette and speed. The animations run locally in a single portable executable.

**[Download Nocturne.exe](https://github.com/a085555/Nocturne/releases/latest/download/Nocturne.exe)** · [Watch all 15 scenes](https://github.com/a085555/Nocturne/releases/latest/download/Nocturne.mp4)

![Nocturne scene picker with a live preview of Crimson Eye](docs/studio.png)

## Getting started

1. Save `Nocturne.exe` in a folder you can write to. Open it on a Windows 10 or 11 PC with .NET Framework 4.8 and Windows Explorer.
2. Choose **Originals** or **Anime**, select a scene and move the cursor over the preview. Press **F11** for a full-screen preview and **Esc** to return.
3. Pick a monitor or **All displays**, then select **Apply wallpaper**. All displays shows the same scene fitted independently to each screen.
4. Close the gallery to keep the wallpaper running in the notification area. Click the eye icon to reopen the gallery, or right-click it to change scenes, pause or exit.

Nocturne saves the selected preview, the last applied wallpaper and its settings in an INI file beside the executable. **Exit Nocturne** reveals your Windows background until the next launch. **Stop wallpaper** keeps the wallpaper off on future launches until you choose Apply again.

### Start with Windows

Use the **Start with Windows** switch at the top of the gallery to launch at sign-in. It is off by default. An active wallpaper resumes in the tray. If there is no active wallpaper, the gallery opens on the saved selection. Opening the executable yourself brings up the gallery.

The switch adds or removes a shortcut in the current user's Startup folder. Turn it off before moving or deleting the executable. To reset all preferences, exit and remove the INI file beside the executable.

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

Number keys select scenes in the open collection. **0** selects the tenth original. The pause button affects both the gallery and the running wallpaper. **Pause in full screen** suspends wallpaper rendering on the screen covered by a full-screen foreground window.

## Character detail

The default **65%** character size fits about 2.5 times as many ASCII cells as the original 100% setting on a 1080p screen. The artwork stays the same size. Move **Character size** toward **40%** for the finest grid or back to **100%** for larger letters, then select **Apply wallpaper**. Smaller characters can use more CPU. Nocturne rounds to whole pixels, so some nearby slider positions share a size.

Existing installations keep their saved values. Choose **65%** manually to try the new default without changing your other settings.

![Crimson Eye at 100% and 65% character size, shown at the same scale](docs/detail.png)

## Display support

Nocturne reads display bounds and DPI, accounts for offsets between monitors, and checks for display changes. On a single selected display, disconnecting it stops the wallpaper. With all displays selected the app rebuilds the surfaces for the remaining screens. Above 8,294,400 pixels per display, it scales an aspect-matched buffer to bound memory consumption.

The desktop layer uses an [undocumented Windows Explorer mechanism](https://github.com/lively-community/lively/issues/2074) with separate handling for the newer layered desktop and the older WorkerW layout. Shell updates and alternative desktop shells can affect compatibility. If the layer is unavailable, the gallery still works. The executable is unsigned.

## Build from source

Run PowerShell in this directory on 64-bit Windows with .NET Framework 4.8 and a recent .NET SDK. The SDK provides the C# compiler. The app targets the Windows .NET Framework and uses WPF, Win32 and GDI+. No NuGet packages are required.

```powershell
.\build.ps1
.\build.ps1 -Test
```

The first command produces `dist\Nocturne.exe`. The second also checks the gallery, settings, and scene rendering at 15 display sizes. Generated art and test output stay in ignored folders.

Optional manual checks after a test build are `build\Proof.exe --desktop` for a brief live placement test and `build\Proof.exe --exercise` for the gallery and wallpaper lifecycle. Both briefly change what you see on the desktop. Use `build\Proof.exe --frames` with FFmpeg on PATH to export the silent scene reel.

An optional `-Clip` build accepts a local 498 × 210 clip for a personal edition. It uses FFmpeg during the build to extract a short monochrome sequence with a movable red channel. This effect is tuned for footage with a brief reveal and a steady closing shot. The clip, intermediate frames, and personal executable are local build artifacts. The standard build excludes them.

## Project layout

* `src/Studio.xaml` and `src/App.cs` define the gallery, settings, preview, and tray controls.
* `src/Desktop.cs` handles monitor discovery, desktop surfaces, and presentation.
* `src/Ink.cs` renders ASCII glyphs. The other scene files provide geometry, motion and shading.
* `tools/Sculpt.cs` generates the skull surface and application icon at build time.
* `tools/Proof.cs` contains the rendering and integration checks.

This is a solo project maintained by [a085555](https://github.com/a085555). Pull requests are disabled.
