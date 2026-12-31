# Nocturne

[![Built with Blood](docs/blood.svg)](blood/)

**[Download Nocturne-Blood.exe](https://github.com/a085555/Nocturne/releases/latest/download/Nocturne-Blood.exe)** · [Release notes](https://github.com/a085555/Nocturne/releases/latest) · [Build from source](#build-from-source)

Nocturne draws animated ASCII wallpapers behind your Windows desktop icons. Explore **16 Originals and 10 Anime scenes**, or turn a local photo, GIF or short video into a wallpaper. Watch two ninjas duel on a moonlit bridge, guide a blinking eye with your cursor or race down a neon highway.

**Blood is the default edition.** It runs as a single portable executable on Windows 10 and 11 x64 with Windows Explorer. No installer or .NET runtime is required.

![Nocturne Blood gallery showing Crimson Eye, the scene list and wallpaper controls](docs/studio.png)

## Getting started

1. Save `Nocturne-Blood.exe` in a writable folder and open it.
2. Choose **Originals** or **Anime** and select a scene. Move the cursor over the preview. Press **F11** to view it full screen and **Esc** to return.
3. Choose a display or **All displays**, then select **Apply wallpaper**. Each screen gets its own fitted view.
4. Close the gallery to keep the wallpaper running. Click the eye in the notification area to reopen it, or right-click to change scenes, pause, stop or exit.

The gallery and applied wallpaper have separate settings in `Nocturne-Blood.profile.ini` beside the executable. **Exit** keeps the last wallpaper for your next launch. **Stop wallpaper** clears that choice until you apply a scene again.

### Moonlit Duel

Open **Originals → page 2 → Moonlit Duel**. The two fighters trade sides during a minute of swordplay at **1.00×** speed. Watch Red deflect the throwing star into the lantern bracket and lift a boot clear of Cyan’s counter. After the clash against the moon, the fighters land separately and return to guard as the lantern settles.

Move the pointer to shift the view and stir the petals. In the colour picker, choose **Ice** to tint the blue fighter’s highlights. Choose **All** to recolour the full scene. The silent wallpaper runs locally and needs no video files. The [offline renderer](tools/duel/) also supports a separate cinematic ending and optional stereo sound.

### Workspace controls

Drag the toolbar to move the window, double-click it to maximise or restore, and drag an edge to resize. The preview keeps the proportions of your selected canvas. Hover over the artwork or press **Tab** to reveal playback and fullscreen controls. Hover over a tool for a hint in the toolbar.

Use **Tab** and **Shift+Tab** to move between controls, **Enter** to activate a command and **Esc** to dismiss a menu. Arrow keys adjust a focused slider. Hold **Shift** for larger steps. Select a number to type a character size or motion speed. For example, `1.25` and `125` both set playback to 1.25×. Interface transitions follow the Windows animation preference.

**Start with Windows** is off by default. Turn it on to launch at sign-in. If you have an active wallpaper, Nocturne starts in the tray. Turn the switch off before moving the executable, then turn it back on from its new location.

### Updating or switching from classic

- **Moving from 0.4.2 or earlier?** Exit from the tray menu and replace the EXE in the same folder. Keep the old INI. On first launch Blood imports the matching INI or the most recently modified standard or numbered Blood INI in that folder. The old file stays in place. Future downloads in the same folder share one profile.
- **Using classic C#?** Turn off **Start with Windows** in classic if enabled, then exit it before applying a Blood wallpaper. Blood keeps its own settings. Choose your scene and sign-in preference once in Blood.

### Updates and recovery

Open **Settings → Updates** to check GitHub Releases, read the release notes or restart with a verified download. The public build checks at launch and every six hours, and downloads new releases in the background. You can turn those options off. Beta releases and installation while hidden are opt-in. An offline check leaves the wallpaper running. No artwork or profile data goes to GitHub.

The app checks the SHA-256 digest and a Nocturne release signature. Windows may still show a SmartScreen prompt. The first signed version is 0.4.3. After an in-app update, **Roll back** switches to the previous signed build if you kept it. Keep a separate copy of an older unsigned build if you want to return to it manually.

After you confirm **Restart & install**, Nocturne reopens **Settings → Updates** and shows the running version. If an update runs while the studio is hidden, open it from the tray to see the result. Starting with Blood 0.5.1, Nocturne cleans up completed installer files automatically. It stores the pre-update profile and, if **Keep the previous version** is enabled, one signed rollback copy in `Nocturne Backups\Updates` beside the app. A newer pending download stays in place.

Use **Settings → Backups → Back up now** to copy the profile and its source files to **Nocturne Backups** beside the EXE. Keep that folder private. Restoring the latest complete snapshot uses its copies of the artwork. **Undo restore** returns to the previous profile. Updates also save a separate pre-install profile with references to your existing sources. These snapshots use local paths. Keep the folder in place and leave space for each copy.

**Settings → Performance** shows render-loop frames per second, work per frame, process CPU use, working memory and each display’s refresh rate. The frame rate measures the app’s render loop, so it can differ from individual screen refresh rates.

## Make a wallpaper

1. Open **Create** and select [**Canvas**](docs/canvas.png) under **Display**. Automatic sizing follows the selected monitor. With **All displays**, the preview and PNG export use the primary display, and the live wallpaper fits each screen. Choose a monitor size, a preset or custom dimensions. The lock links width and height and the swap button switches orientation. Select **Use size** to confirm.
2. Choose a local PNG, JPEG or GIF up to 64 MiB. Adjust brightness, contrast and character size. **Compare** shows the source at the current framing.
3. Open **Crop & type** for Fit, Fill, zoom and five character styles. Drag the preview to reposition your subject. **Centre** restores the original position and zoom.
4. New imports start in **Depth**. Move the mouse over the preview to shift perspective and guide the light across your artwork. To use it on an existing wallpaper, open it from **My Creations** and select **Depth** under **Motion**.
5. Choose **Apply wallpaper** for live motion or **Export PNG** to save a single image at the selected resolution.

**React to cursor** controls how your mouse guides each effect. Turn it off for automatic motion. **Motion speed** adjusts playback.

| Motion | What happens |
| --- | --- |
| Depth | The image's colours, edges and transparency suggest which parts are closer. Those areas move farther and catch the light. High-contrast subjects work best. |
| Pan | The view glides across the image and follows your movement. |
| Zoom | The view slowly zooms in and out around your point of focus. |
| Ripple | Moving the cursor creates a local disturbance in the waves. |
| Play GIF | The GIF plays with its own frame delays and no added motion. |
| Still | The image stays fixed. Drag **Still frame** to freeze a particular GIF frame. |

Generated wallpapers target **60 fps** across displays. Nocturne keeps your chosen character size and canvas detail under load. **Play GIF** respects the file's own timing, so a 24 fps GIF still has 24 distinct source frames per second at 1× speed. Choose **Depth**, **Pan**, **Zoom** or **Ripple** for smooth motion between those frames.

**My Creations** saves edits automatically. Choose **Duplicate** before trying a variation. Each creation remembers its source and adjustments. Select × to review the thumbnail and filename, then **Remove** to delete that entry. **Cancel** or **Esc** keeps it. The original file stays on disk.

Images are processed locally. Keep the source files, the **Nocturne Assets** folder and your profile together. The INI stores paths, thumbnails, settings and brush strokes. Keep it private.

### Motion Studio

![Motion Studio editing a ship at sunset](docs/motion-studio.png)

Open a creation and choose **Studio** beside **Export PNG**. To experiment without changing a live paint mask, start with **Duplicate**. Use **Undo** and **Redo** for up to 24 studio edits. Saving the creation preserves its effects and brushwork.

- **Motion** adds a camera path, depth of field, cursor attraction, scatter, swirl and click ripples.
- **Sky** adds embers, snow, rain, petals, lightning or smoke. Raise **Audio response** to follow the Windows output meter. It reads a volume level locally and respects mute. No microphone or recording is involved.
- **Type** accepts up to 16 printable ASCII characters ordered from light to dense. Try a preset or add morphing and glitch.
- **Paint** works on the original image. Paint motion, near and far depth, front and back layers, locked areas, transparency or a cursor-following pupil. Turn off **Paint view** to see the result. Automatic background removal works best with a distinct subject against a simple background.

### Import video and share a wallpaper

Use **Import** with an MP4 or WebM to make a silent loop. Video import needs FFmpeg on your Windows PATH. Nocturne uses up to the first six seconds at 24 fps, fitting frames inside 448 × 256. Playback uses its own local cache and preserves source timing. The display refresh setting does not create extra source frames.

Choose **Export .nocturne** or **Export file** in a narrow window. A package contains the recipe and, for a creation, a copy of the decoded artwork, timing and brush mask. Anyone with the file can access that artwork. It excludes local paths, display assignments and account settings. Open it with **Import** on another PC. Choose a new filename for each export.

### Displays, playlists and desktop widgets

Open **Settings → Playback**. Select **Per display**, choose a screen and assign the current preview. Repeat with a different creation on the other screen. **Panorama** renders one image across the entire Windows display layout, including offsets. The total canvas is limited to 33,554,432 pixels.

Use **Playlist** to rotate built-in scenes in order or shuffle them. **Schedule** changes them at local times each day. Applying a new scene manually stops rotation and keeps the list. **Pause while gaming** relies on Windows reporting a fullscreen game. Frame rates from 15 to 240 fps are targets. Choose **Auto** to let Nocturne manage pacing.

Open **Settings → Desktop** to add an ASCII clock, date and performance readout. Choose a corner, accent colour and time format. These layers stay off exported artwork.

![Creating an ASCII wallpaper from a local image](docs/create.png)

## Colour controls

Under **Appearance**, select the **+** at the end of the swatches, or the pencil on your custom colour. Drag on the colour field and hue strip, enter HEX or RGB values, or paste a six-digit hex colour with **Ctrl+V**. Save up to six favourites. **Done** returns to the inspector.

On Crimson Eye, [**Iris**](docs/eye-accent.png) changes the moving iris while preserving the pupil, reflections, whites and surrounding effects. **All** tints the scene, and **Rest** targets its surroundings. Other built-in scenes use accents tied to their geometry or colours.

For imported artwork, **Sample colour** lets you click a colour in the preview and recolour similar tones. **Auto accent** estimates the foreground from the image edges. Similar colours in separate objects can be selected together.

## Scenes

[Preview all ten new scenes](docs/scenes-030.jpg)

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
| Koi Tide | Guide a pair of koi through ripples and trailing fins. |
| Astrarium | Tilt the orbiting moons of a gilded astronomical clock. |
| Neon Run | Steer a neon highway through a layered city skyline. |
| Solar Forge | Turn a turbulent star beneath arching flares. |
| Boreal Stag | Meet the gaze of an antlered forest spirit under an aurora. |

| Anime | Interaction |
| --- | --- |
| Oni Fracture | Draw apart a horned mask in a cloud of embers. |
| Spirit Blade | Guide a swordsman's blade through flowing ribbons of light. |
| Scarlet Moon | Move the view across a rooftop silhouette and a flock of birds. |
| Chakra Pulse | Steer a spiraling ball of energy above an open palm. |
| Sakura Shrine | Change the direction of petals blowing past a shrine. |
| Jade Shinobi | Shift a masked shinobi's gaze under a woven hat and driving rain. |
| Corsair Dawn | Follow a pirate ship through waves and billowing sails. |
| Kraken Gold | Stir a tentacled guardian above a glowing chest. |
| Aether Wing | Bank the wings of a flying mecha and light its thrusters. |
| Sky Dragon | Guide a cloud dragon through the stars in pursuit of a pearl. |

Use the page arrows for the remaining Originals. Number keys select scenes on the current page, with **0** selecting card ten. **Left** and **Right** step through the built-in scenes. **Space** pauses or resumes both the preview and the wallpaper.

## Character detail and displays

At the default **65%** character size, the grid fits 480 columns at 1920 × 1080 and 512 at 2560 × 1440. Move the slider toward **40%** for finer detail or **100%** for larger characters. Fine grids use more CPU. Select **Apply wallpaper** to update the desktop.

Nocturne reads monitor bounds, offsets, scaling and refresh rates. A custom canvas can be 128–8192 pixels per side, up to 33,554,432 pixels total. A fixed canvas retains its proportions on other displays. PNG exports use the selected dimensions. Live rendering is capped at 4K pixel count and can reduce working resolution, grid density or frame rate under sustained load. **Pause in fullscreen** suspends wallpaper rendering on a covered display. Windows Explorer provides the desktop layer, so alternative shells and shell updates can affect compatibility. The public EXE carries an app-level signature. It has no Authenticode certificate.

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
