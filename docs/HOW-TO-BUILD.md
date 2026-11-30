<p align="center"><img src="img/logo.png" width="90" alt="Universe" title="Universe"></p>

<p align="center">
  <a href="../README.md" title="What Universe is, and how to fly it">Universe</a>
  &nbsp;·&nbsp;
  <a href="COMPARED.md" title="Size, scope and performance against the other universe programs">Against the field</a>
  &nbsp;·&nbsp;
  <a href="GUIDE.md" title="Add kinds of worlds, stars and galaxies, change the laws of physics, write tours">Build your own universe</a>
  &nbsp;·&nbsp;
  <a href="HOW-TO-BUILD.md" title="Build it, make the installer, find your way round the code">Technical guide</a>
  &nbsp;·&nbsp;
  <a href="LINUX.md" title="Universe on Linux, through Wine: one script">On Linux</a>
  &nbsp;·&nbsp;
  <a href="../CREDITS.md" title="Who made it, and the science it is made from">Credits</a>
</p>

# Build your own (technical)

> Universe is plain **C# 5 on Direct3D 12**, built by the C# compiler that ships with Windows. No packages, no outside libraries, no stored art: everything on screen is made at run time from a seed and the templates in `content/`.

For adding kinds of worlds, stars and galaxies without touching code, start with **Build your own universe** (`docs/GUIDE.md`). This page is for building, shipping and changing the code.

---

## Everything above the compiler is ours

What is scratch-made and what comes from Windows, layer by layer. Nothing is downloaded and nothing is installed: no packages, no engine, no libraries, no stored art.

| Layer | Ours | From Windows |
|---|---|---|
| **Toolchain** | `build.cmd` and `release.cmd`; every warning an error | `csc.exe`, the C# 5 compiler inside the .NET Framework that ships with Windows |
| **The window** | `Win32.cs` (our own declarations), `Window` (the window and the menus), `Input` (keys and mouse), `Launcher` (the landing page), `DocViewer` (Markdown rendered to rich text, tables and links included), `Settings`, `Watchdog`, `Stats` | `user32`, `gdi32`, `kernel32`, `psapi`, the RichEdit control |
| **Graphics** | `D3D12.cs` and `Com.cs` (Direct3D 12 and DXGI called through their COM method tables by hand), `Gpu` (device, swap chain, fences, a frame in flight, timestamps, the DRED crash record in `GpuLog`), `Pipeline` and `MeshPipeline` (root signatures, pipeline states, the HLSL shaders compiled as the program starts), `Draw`, `UploadBuffer` | `d3d12.dll`, `dxgi.dll`, `d3dcompiler_47.dll` |
| **The screen's own things** | `Ui2D` (the 2D layer, drawn after the picture is brought to the screen: our own font, every letter drawn by hand as strokes and baked to a distance atlas, smooth at any size, light, regular and bold, kerned, `Measure` exact (`UiFont`); our own icons the same way (`Icon`); rounded rectangles filled and outlined, gradients, soft glows and drop shadows, lines, circles, rings and arcs; frosted glass over the picture behind; our own images; clipping and transparency), `Ease` (curves for movement and fades, and easing toward a target at the same feel at any frame rate), `Widgets` (the widget tree: anchors, sizes, visibility, fading, hit-testing; text, image and panel widgets; the mouse taken by the widgets first, with capture, focus, drag and drop; keys to the widget with the focus), `Input.Actions` (each thing the player does by name, on keys the player may change, saved as plain text) | nothing |
| **Maths** | `MathCore`, `Wavelet97` (CDF 9/7), `Waveform`, `ModeE`, `Physics` | nothing |
| **Content** | The content format and `Content.cs`, its reader; 30 template files | nothing |
| **Generators** | `GalaxyGen`, `StarGen`, `SpaceGen`, `PlanetGen`, `PlanetTerrain`, `BodyGen`, `GrainField`, `ElementGen`, `IconFont` (the blocky letters on screen) | nothing |
| **Simulation** | `PlanetCore`, `PlanetPlates`, `PlanetSurface`, `PlanetAir`, `PlanetWeather`, `PlanetImpacts` | nothing |
| **Views** | `UniverseView` (the camera, the zoom, picking, the cards, time, the tour), `MatterView`, `ScaleHud`, `PreviewText` | nothing |
| **Captures** | `PngWriter` (chunks, filters, checksums), `GifWriter` (palette and LZW), the front man: the frames as drawn, coded on the graphics card inside each frame (`CardVp9`, `CardTrack`: only the decisions and coefficients come back) and written into the stream by our own VP9 writer (`Vp9Writer`, which also codes on the processor when the card's path cannot start: each block's motion worked out from the camera's own equations and refined, coded as the specification codes it, each block's transform its own size from 4 x 4 to 32 x 32, its loop filter as the decoder runs it, tile columns on several cores; `Vp9Track`: runs of 60 frames, none let go, each held to its share of 850 MB for ten minutes) into our own WebM layout (`WebmFile`), the universe's own equations attached inside (`UniverseClipWriter`: the seed, the camera's track, the scene), the game's clock fixed at thirty a second while it films; the .cdf97w: `CardClip` works each frame out on the graphics card inside the frame itself (the finished picture split into Y, Cb and Cr and padded to 64, the dyadic CDF 9/7 with each level splitting only the low corner, 6 levels, and every term quantised by its plane's step weighted for its subband, all in the frame's own command list; only the terms come back, a frame later, read on the packer's thread), `Cdf97wWriter` keeps every 30th frame whole and the rest as the change from the last (the processor's `Wavelet97` when there is no card), `WaveletCoder` packs them (an adaptive range coder learning each term's odds by its subband and its neighbours, 16 strips of each plane at once), and `ClipPlayer` adds the changes back and rebuilds the pictures. The file is its header, a metadata block carrying the full waveforms-to-pixels equations (layout, lifting, steps and weights, colour, frames, packing) with the program, date, seed and tour, then the frames; steps half above 1920 wide, so a 4K picture keeps its single-pixel stars. Older filmed tours left a `.cdf97u` beside them (its seed and tour); those still play | the framework's Deflate inside a PNG |
| **Shipping** | `Setup.cs` (the installer wizard, carrying the payload inside itself), `MakeIcons` (the icons drawn by code) | Windows Forms for the wizard's controls |

About 23,000 lines of C# and shader code in 115 files, and about 12,000 lines of templates in 30.

---

## What you need

| | |
|---|---|
| **Windows 10 or 11**, 64-bit | To build it, and its home to run in. On Linux it runs through Wine (Direct3D 12 on Vulkan) with the script in the zip: [On Linux](LINUX.md). A native Linux build (Vulkan, X11 and Wayland, a Linux C# runtime) is on the roadmap |
| **A Direct3D 12 graphics card** | The program picks the strongest one in the computer |
| **Nothing to install** | The compiler is `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, part of Windows |

---

## Build it

```
build.cmd                 builds build\Universe.exe
build.cmd NAME            builds build\NAME\Universe.exe, a separate copy
```

Every warning is an error (`/warnaserror+`), so a build that finishes is clean.

### Start-up options

| Option | What it does |
|---|---|
| *(none)* | Opens on the landing page: the seed, Begin, the tour, the settings, the guide |
| `--seed N` or `--seed words` | Opens the universe of that seed again: a number, or any letters and words (`--seed "blue dawn"`), the same universe every time on every machine |
| `--tour grand-tour` | Flies the guided tour (any tour in `content/tours/`) |
| `--record clip.cdf97w` | With `--tour`, films the whole tour as a `.cdf97w.webm` |
| `--shots S` | Saves a PNG of the view every S seconds |
| `--native` | Opens at your screen's full resolution (every timed check, `--smoke`, `--shot` and `--shots`, opens so already) |
| `--small` | A timed check in a small window out of the way, instead of full size |
| `--clip-frames <clip> <folder> [seconds]` | Pictures from a recorded clip, no window: one PNG every so many seconds (30 if not said) of a .cdf97w or .cdf97w.webm, then it exits; a clip of the universe itself is read from its VP9 track, every frame in order (key frames and the change frames between), by our own VP9 reading (`src/render/Vp9Read.cs`) |
| `--ui-test` | Shows a line of live text and an image in the widgets (draggable), and puts the 2D layer in screenshots: a check of the widgets |
| `--world --ground` | A test flight down to a world's ground (content/tours/ground.unt): a galaxy, a star, its first rocky world with seas and land, a spot of dry land, down to about 300 m over it and held there (arrives in about 80 s); with `--shot` and `--smoke` for pictures, `--seed` for the same world each run |

The program also keeps `build\last-run.log` beside the exe: each line of the run with its time, and how the run ended (closed, the start page's Quit, the watchdog's safety exit, a crash). The run before is kept as `build\previous-run.log`, so a run that closed on its own can still be read after the next start. The watchdog's safety exits are also listed in `build\watchdog.log`.

The program keeps a short log of its zoom and of the tour's stops and picks at `%TEMP%\universe_zoom.log` (at most 4 MB, then started afresh): what each stop began at, what each pick found or why it found nothing. Beside the program, `build\last-run.log` keeps the run's seed, how it closed and, if it crashed, where.

Screenshots (**F12**) and clips (**F9**) go in `captures` beside the program.

---

## Make the installer and the zip

```
release.cmd
```

This builds the release copy and packs it, the `content` folder and the documents into our own installer (`installer\Setup.cs`, no outside installer tools). It writes:

| File | What it is |
|---|---|
| `release\Universe-Setup-<version>.exe` | Installs to your Programs folder, with Start menu and desktop shortcuts, an Apps list entry and an uninstaller. Over an earlier copy it offers to delete what that copy left behind, each on its own: its clips, its screenshots, its settings |
| `release\Universe-<version>-windows.zip` | The same files, to unzip and run |

Change the version at the top of `release.cmd`.

---

## Where things are

| Folder | What it holds |
|---|---|
| `content/*.unt` | **The templates** the universe grows from: the universe itself (`universe.unt`), galaxies, stars, each kind of world and where it forms (`terrain.unt`), zones such as the liquid-water zone and the frost line, the 118 elements, minerals and ground mixes, physics laws and gases, tours (`tours/`) |
| `src/core` | Maths: vectors, matrices, random numbers, the CDF 9/7 wavelet (`Wavelet97`), mode-E (`ModeE`), and the waveform that gives every surface its detail (`Waveform`); reading content (`Content`) |
| `src/gen` | The making: galaxies (`GalaxyGen`), star systems and which kind of world forms where (`SpaceGen`), a world's ground and its own traits from its template (`PlanetTerrain`), bodies in space (`BodyGen`), grains (`GrainField`) |
| `src/shell` | The universe view (`UniverseView`: camera, zoom, picking, info cards, time, days, the tour; in Universe its own HUD, `UniverseView.Hud`, on the panels of `src/platform/HudPanel.cs`), the scale and cards on screen (`ScaleHud`), the matter below the ground (`MatterView`), the Help menu's documents (`PreviewText`) |
| `src/render` | Direct3D 12: the device, picking the graphics card, timing its work, the point and mesh pipelines and their shaders |
| `src/platform` | The window, input, menus, the landing page (`Launcher`), settings (`%LOCALAPPDATA%\Universe\settings.txt`), the document viewer (`DocViewer`), the stats on screen (`Stats`), the watchdog (`Watchdog`) |
| `docs/` | The guides: `COMPARED.md` (against the field), `GUIDE.md`, `HOW-TO-BUILD.md`, `LINUX.md` (on Linux, through Wine), the in-game pages. They're built into the program too (`build.cmd`'s `/resource` lines), so **Help** shows the same pages; **Help > Documents** is the directory of them all (`docs/in-game/DOCS.md`) |
| `docs/img/` | The logo, the journey clip the readme shows, and the repo page's share images (`social.png` for the link preview, `avatar.png` for the repo's own picture) |
| `installer` | Our own installer, and the icons, drawn by our own `MakeIcons.cs` |

---

## How it holds together

| | |
|---|---|
| **Templates** | Each kind of thing is an entry in `content/` with ranges. A thing made from it takes its own value in each range from its seed (`PlanetTerrain.Instance`), so every world is its own and a seed always gives the same one. Which kind forms where is read from the template too (`SpaceGen.WorldKind`) |
| **One camera** | `UniverseView` keeps the camera as an anchor (a galaxy's centre, a star, a world) plus an offset, in double precision, so it's exact from light-years to quarks and below. Nothing switches views |
| **Zoom** | Each notch of the wheel moves a share of the way to the nearest thing, so it slows by itself and never runs out. Inward there is no floor: below the quark, `MatterView` keeps the point you ride (a quark or an electron) exactly at the focus with its glow filling the view, the scale bar names units down to quectometres and then the number itself, and the card says what is known there (nothing; below the Planck length, not even length). `MatterView.BottomKm` is only where double precision gives out. Outward, `HoldInside` keeps you inside the visible universe. W A S D Q E fly at half the distance to the nearest thing a second |
| **Depth** | Reversed floating-point depth (`Mat4.Perspective`, compare GREATER), so near and far never fight |
| **The galaxies** | About 100 billion within your horizon, 13.4 billion light-years across and centred on you (there is no edge: `SpawnRegion` makes regions wherever you go, each region's own, from its place; nothing made while crossing faster than a couple of regions a frame); beyond them, a glow of points along the same web that takes over at the one distance where the galaxies made in full end, its light matched to theirs there. The tour's far galaxy is made ahead from its own region and held until you arrive (`FarGalaxy`) |
| **A galaxy** | One star field: the far view is the first part of the near view, so nothing swaps. Real stars round you are made in cubes (`real-stars-cube-ly`) at true density, every cube within the reach (`real-stars-reach-ly`) of where you are, each from its own position and kept while in reach. Each star is kept as an offset from the cube the list was built round and placed from there in double, so on the card the stars are exact to a fraction of an AU (in the galaxy's own frame a float step is 190 AU, and the sky snapped to a lattice); they fade out once the view is wider than a few times the reach, where the galaxy's own field stands for them |
| **Worlds** | Ground is built in the background on every core, finer under the camera. Changes (mountains, craters) are stored as CDF 9/7 wavelet terms and swapped in whole. The seas are dived into: within a metre of the water the floor becomes the sea bed (`UniverseView.Surface`), the view is fogged in the water's colour with the star's light dimmed by depth (`PlanetTerrain.Dim`), and at the bed the matter is the `ocean` mix with water molecules above its grains |
| **Grains and matter** | `GrainField` is one field of loose rock for a whole world. `MatterView` places grains, crystals, atoms, electrons and nuclei at their real sizes round where you dive in |
| **Detail at every size** | `Waveform`: stored CDF 9/7 waveforms, one per octave, and mode-E past them |
| **Clouds and patterns** | A world's cloud cover is worked out for each pixel on the card, so cloud edges are soft at any distance; every layer of noise, on the card and on the processor, is turned to its own angle, so no pattern lines up in rows |
| **The card's time** | Two Direct3D 12 timestamps a frame measure the card's work; the GPU use setting (10 to 90%) holds it there by turning the detail up or down |
| **The stats** | `Stats` samples twice a second: the processor's time on the frame (from its start to handing it to the card), the card's time (the timestamps), this process's share of every core (`GetProcessTimes`), its working set (`GetProcessMemoryInfo`), the card's memory in use and the budget it allows (`IDXGIAdapter3::QueryVideoMemoryInfo`), the detail and the ground backlog; and the processor's time by part (each draw pass named for the card's log, `GpuLog.Pass`, clocks the pass before it; the frame's update, the card and menus, the screenshots and the clip each their own), its five biggest under "CPU parts", and a line in `last-run.log` whenever a frame takes over 50 ms. `UniverseView` draws them under the FPS when `show-stats` is on (the View menu, or the landing page) |
| **Processor and card at once** | A frame is handed to the card and not waited for until the next frame's commands are recorded (`Gpu.BeginFrame`), so the next frame's game work runs while the card draws; freed buffers are held back eight frames, so the card never reads one let go |
| **Physics** | `Physics` (`src/core/Physics.cs`) reads gravity and light from `content/physics.unt`: Kepler orbits, pulls, escape speeds, black-hole horizons. `MatterView` reads the strong force, the protons' push, the binding-energy formula and beta stability for every nucleus |
| **Time** | `UniverseView.TimeSpeeds` sets how many years pass each second; a world's day is one turn of its spin (its template's `day-hours`) |
| **Tidal locking** | A world close enough to its star (`tidal-lock` in `content/physics.unt`) turns once each orbit: its day is its year, one face always lit |
| **Orbits** | Every orbit an ellipse (`orbits` in `content/physics.unt`); `Body.At` solves Kepler's equation, so each body is fastest at its closest point. Moons choose their kind from the same templates as planets (`moon-weight`) |

---

## Reading the code

Be warned before you open it: the code is **dense**. It is readable, but not the way a textbook is.

| | |
|---|---|
| **What it is like** | About 23,000 lines in 115 files. Most lines are ordinary (the middle line is 64 characters), but the hot paths are packed: one line in eleven carries three or more statements, one in twelve runs past 160 characters (the longest past 1,300), names are short, and the three big files are long (`UniverseView` 4,700 lines, `MatterView` 2,400, `PlanetTerrain` 1,570) |
| **How to read it** | By its comments. Nearly a fifth of all lines are plain English (2,500 comment lines and 1,400 trailing ones): every block says in words what it is about to do and why, with the physics and the numbers. Read the comment, then the statement under it, and the long lines unpack |
| **Where it is densest** | The per-pixel and per-frame work: the shaders (HLSL inside `Pipeline.cs` and `MeshPipeline.cs`), the camera and tour (`UniverseView`), the matter at its real sizes (`MatterView`), the ground (`PlanetTerrain`) |
| **Where it is easiest** | The content (`content/`: every template is a few plain lines), the generators' entries, `Physics`, `Stats`, `Settings`, the writers (`PngWriter`, `GifWriter`) |
| **The rule it follows** | Everything is said once, in English, next to the code that does it. Nothing is left for a reader to guess at; but nothing is spread out either |
| **A suggestion** | Change the templates freely: a text editor is all they need. For the code, unless you are an advanced programmer at home in C#, Direct3D 12 at the COM level, HLSL and double-precision numerics, we suggest changing it with an AI coding assistant rather than by hand: the comments are written so that one can read a block, understand it and change it safely, and a careless edit in the hot paths breaks the picture |

---

## Change it

| You want to change | Go to |
|---|---|
| Kinds of worlds, stars, galaxies | `content/*.unt` (see **Build your own universe**) |
| A different universe | Change the seed: the same seed always makes the same universe |
| The look of points | The pixel shader in `src/render/Pipeline.cs` |
| Controls | `UniverseView.Update`; the keys of named actions: `Input.Actions` |
| The widgets on screen | `UniverseView.Ui` (the widget tree: `src/platform/Widgets.cs`), drawn by `src/render/Ui2D.cs`; letters and icons in `src/render/UiFont.cs` |
| The view's own words on screen | `UniverseView.Readouts` (each text as a live readout: stats, scale, where, tour, making, picked, note) and `OwnTexts` (off: the view draws none of them itself) |
| What a power looks like where it is cast | `UniverseView.Powers` (lightning, storms, fire, cold, rain, quakes, the life nudges' waves, reap's rising souls, a spark of life) |
| Auroras | `UniverseView.Aurora` (rings round a world's magnetic poles, from its core's field) |
| Life drawn on the ground | `UniverseView.Life` (`DrawLife`, `LifeDots`: many small things at once in the planet's own space) |
| The tour's camera | `UniverseView.TourStep`, and the stops in `content/tours/` |
| The info cards | `UniverseView.Card` (what they say), `ScaleHud.DrawCard` (how they look) |
| The Help documents | `docs/` (built in by `build.cmd`'s `/resource` lines), shown by `DocViewer` |
| Minerals and elements | `content/minerals.unt`, `content/elements.unt` |
| The laws of nature | `content/physics.unt`, read by `Physics` and `MatterView` |

> **Keep it a toolkit:** read traits from templates, never test for a kind's name in code; give every trait a range; make things from their seed, never store them; and do heavy work on the graphics card.

---

## Licence and credits

**MIT.** Universe is built to be taken: use it, change it, ship it inside your own project, sell what you build with it, no permission needed; keep the licence notice with it. Made by the **Unity AI Lab**. [unityailab.com](https://unityailab.com)
