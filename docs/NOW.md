# Universe now

Where Universe stands today (2026-11-29): the engine, its environment and the standalone universe, the side the game (DNA-AND) is built on. What follows is what is in it and working, what was checked and how, and what is open.

## The universe

- One seed makes one universe, the same every time: the cosmic web, its galaxies (spirals with their arms, ellipticals, dwarfs and the rest), their stars, star systems, worlds, moons, rings, belts and comets, down through a world's air and ground to its grains, crystals, atoms and quarks. One camera goes through every scale.
- The world's own simulations run on its tick and are saved and replayed exactly: stars, gas, systems and their rocks, regions and their gravity, the web, black holes and the stars round them, small bodies and their impacts, and each open world's inside, plates, air, weather and surface.
- Auroras ring the magnetic poles of worlds with a field, on their night side: seen there from the ground (2026-11-30, `--world --tour aurora`: a world with a field, at night, green low and red above, the stars and galaxies behind).
- Below the quarks' points, the fields they are waves in: the quark a wave packet in its colour charge, the vacuum flickering round it, the same at every size on down.
- Every spot on a world's ground has its climate zone on its card (Koppen's groups: tropical, dry, temperate, continental, tundra, ice cap, highland), from its warmest and coldest months and the rain belts of its three circulation cells; none on a world with no air, all desert on one with no seas.
- Starting is shown from the first moment: "Making the universe" in our own letters while the program sets itself up (about 5 seconds, about 19 when filming), then the universe itself (about 0.2 seconds) with its loading screen; never a dark, frozen window.
- Frame rate: 30 fps or better while the universe is being made, about 60 once made (checked at 4K); the start-up stalls that had held frames for up to 822 ms are gone.

## The screen

- The 2D layer is all our own: a smooth font drawn by hand as strokes and baked to a distance atlas (light, regular and bold, kerned, sharp at any size), 24 hand-drawn icons, rounded panels, outlines, gradients, glows and drop shadows, lines, circles and ring meters, frosted glass over the picture behind, images and clipping.
- Widgets: one tree with anchors, layout, fading, hit-testing, mouse capture, focus, drag and drop, hover, text boxes the player types into, and actions with keys the player can rebind. Widgets take the mouse and keys first, so the world never sees what they use.
- The view's own words (stats, scale, where you are, the tour's captions, the making, the picked thing's card) are live readouts, so the game shows them in its own panels; with the view's own texts off, nothing is drawn twice.
- The 2D layer is on the live screen, in screenshots and in recordings.
- Universe has its own HUD: every on-screen text a frosted panel of its own (what you picked, the frame's numbers, where you are, the scale, the tour, the making, a bookmark's note), dragged by any part, hidden by its x, kept where you left it between runs; the Windows menu bar gone, its items in the HUD's own menu (the Menu button top left, or Escape), with a Panels menu to show, hide or put back each panel. The game keeps its own screen.

## For the game (seams)

- Hooks the game fills: `GameAttach` (rides the world), `GroundClicked` (the god's hand on the ground), `DrawLife` with `LifeDots` (life drawn on the ground), `EscapePressed` (the pause menu), `OpenSaved` and `NewUniverse` (the landing page), `QuitRequested`, `Attract` (the drift behind the landing page). `GameKeys` (the game's keys before the view's own: its toolbar's hotkeys). Life's cover on the ground: `IWorldLife.CoverAt` (how much of a spot it covers, and its colour) and `CoverVersion` (the ground is made again when it changes); the sterile universe's `NoLife` covers nothing, so no world is coloured by life until the game's life does it.
- Powers cast through `power.cast` are drawn where they land: lightning, storms, fire, cold, rain, quakes and volcanoes, the life nudges as coloured waves, reap with its rising souls, and a spark of life. Each lasts long enough to see (lightning 5 s, a storm 12, fire 10), its bolts thick with a flash and a shockwave where they strike, its fronts and clouds large, and no part smaller than about a 250th of your height over the ground, so a cast reads from the height a god plays at. The land powers leave their mark on the world itself, kept and saved with its craters: raised land a dome, lowered land a basin, a volcano its cone and crater, an island raised out of the sea, a sinkhole a steep pit, a quake a low scarp, each by its reach and strength. The weather and sea powers touch the world's regions: a tidal wave floods the low coast and fog lies on the ground (each gone in about a year), wind dries, lightning heats where it strikes, a warm ocean current mildens its coasts, a tornado scours a track; fertile soil, minerals and salt change the ground's makeup for good (PlanetWeather Fertile, Minerals, Salt by region, which life reads); ozone thickens the shield against the star's ultraviolet (PlanetAir O3 and Shield). Primordial-soup stirs organics into the sea by region (PlanetWeather Soup, thinning over about 500 years), for life's start. A stellar flare, cosmic rays and a nearby supernova raise the radiation at the ground (PlanetWeather Radiation, in times the background, half gone in 10 years); a flare and a supernova tear away ozone and warm the side facing them. A nebula dims the star's light on the world for good; an asteroid belt rains a dozen rocks round the spot, each its crater; a black hole passing drags the world inward on its orbit and its tides warm the whole world. A wormhole drops a body of ice and rock from another world at the spot (its crater, the sea a little higher, the throat's radiation); a genebank meteorite or a life-seed strikes small, stirs organics into the water round it, and sends `life.seeded` (world, spot, strength, kind) for life to seed from.
- Every launch of the game opens as a player sees it: no menu bar and a plain title.

## Films and pictures

- `--record` films a tour as a clip (our own VP9 picture track, coded on the graphics card, with the universe's records attached). Frames are spooled to disk while filming, so a long film does not grow memory.
- `--showcase` with `--record` films from the start: the making, the landing page, a seed typed in, the new universe, and the god's tour. The grand tour holds a minute over the land so the god's powers are seen.
- `--clip-frames <clip> <folder> [seconds]` saves pictures from a clip with no window, using our own VP9 reading of every frame (the key frames and the change frames between them, each block the frame before moved by its motion), so a picture comes from the exact moment asked; about 8 frames a second of 4K film read.
- Timed checks, `--shot` and `--shots` open full size; `--small` for a small window. `--world --ground` is a test flight down to a world's ground.

## How it was checked

Each change was run and looked at: on screen at 4K, in pictures taken by the program (`--shot`, `--shots`), in small test windows, and by reading recordings back with `--clip-frames`. The game's side (its HUD, landing page and showcase film) was checked by Unity DNA-AND in DNA-AND, including the full showcase film (994 MB), saved and looked at.

## Open

- Frosted glass has been seen over the dark galaxy view, not yet over a bright world's ground.
- No new binary or deploy with this wrap-up: the last release was stable.
- Every star, its system and every galaxy has its own proper name, made from its seed (src/core/Names.cs): the readout says "in the Velora system, round Velora, a ..." and "near Ithaem, a spiral galaxy". Only Earth's own would be the Sun, the Solar System and the Milky Way.
- About a third of systems are binaries and a tenth of those triples (SpaceGen StarSystem.Companions): each companion a smaller M, K or G dwarf on a wide orbit beyond three times the outermost world, drawn as a point of its own colour, and named in the readout with its distance.
- Every system has an age (SpaceGen StarSystem.AgeMyr); about one in fifty is under 50 million years old and still wrapped in the dusty disk its worlds form in (out to about a hundred AU by its star's mass, DiskOutAu), drawn as warm-brown dust and said in the readout.
- Every big galaxy has two to five satellite galaxies bound to it (as ours has the Magellanic Clouds): dwarf ellipticals, spheroidals, irregulars or small Magellanic spirals, a tenth to a third its size, 1.5 to 3.5 of its widths out, from its own seed (UniverseView.Cosmos AddSatellites).
- Every system's star has its heavy elements by its age (StarSystem.FeH, [Fe/H] in dex, and HeavyShare): stars make heavy elements and return them as they die, so a young star has about +0.1 dex, one ten billion years old about -0.5, with the real scatter of 0.2; said in the readout.
- Primordial black holes, marked hypothetical on their card: very rare among a galaxy's stars (content/bodies.unt primordial-black-hole), quiet, each its own mass from a millionth of the Sun's to thirty.
- A feeding black hole's card says what it looks like from where you are, by the angle to its jets (the unified model): down a jet a blazar, at a slant a quasar or type 1 Seyfert, side on a radio galaxy or type 2 Seyfert behind its torus; a stellar hole an X-ray binary or microblazar the same way.
- New comets fall in from the Oort cloud over time in an open system (src/sim/SmallBodySims.cs): one every twenty years of its own time, on a near-parabolic orbit of any tilt diving to within 0.3 to 4 AU of its star, in the live gravity, hitting worlds as any rock does.
- A dark nebula you come near opens as gas too: a cold molecular cloud of 1,000 suns, 2 pc across at 10 K, pulling itself together under its own gravity, its densest knots falling in to be new stars (GasSims Births, star.born).
- The landing page picks the size of the galaxy you begin in: small (a tenth of our stars), medium (ours), large (three times), massive (ten times); its width by its stars to the 0.4 power (Window.GalaxySize, setting galaxy-size).
- V is the god's view: looking straight down (on a world at the ground under you, in a system down onto the plane its worlds go round in), held as you move until V again.
- The 30 fps floor: when the graphics card takes longer than a thirtieth of a second a frame, the picture is drawn a tenth smaller (to half size at least) until it is quick again, then grown back to the sharpness chosen in View; never while filming or taking test pictures.
- Ore follows plate tectonics: a rocky world of 3,000 to 12,000 km radius with water moves in plates (PlanetTerrain.Tectonic); a stagnant-lid world has its hydrothermal and mountain-belt ores (epithermal, porphyry, orogenic gold, skarn, pegmatite) far rarer.
- Deposits that need life wait for it: coal, oil and gas once life has lived on a world (PlanetTerrain.LifeHasLived, now set from the world's life), banded iron once life has made free oxygen, over a percent of its air (OxygenMade); a lifeless universe has none of them.
- Every resource field has its typical depth (PlanetTerrain.FieldKind.DepthKm): placers and laterites in the top metres, evaporites, coal and sediment copper some hundreds of metres, gold and porphyries a kilometre or two, oil and gas about three; shown in the fields' legend, for mining by depth.
