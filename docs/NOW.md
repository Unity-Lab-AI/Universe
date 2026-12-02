# Universe now

> The user: "have both of you write you ladies' Now.mds"

## Today, 2026-12-02

- **Crons stopped.** The 1-minute tick was cancelled at the user's word ("stop crone", "tell universe to stopp too"), and stays off until the user starts it again. No program runs while the user is away: code and builds only.
- **Open count** (docs/TODO.md): 8 not started, 6 part built, 227 done. The open ones are mostly the creator's own (Linux and Mac builds, readme screens and the approved clip, the media-player .cdf97w question) or rows waiting on a run.
- **Built since 2026-12-01** (53 commits, both remotes):
  - Shared generator core (#0516 row 1): bodies and their builds made through GenCore, cut again only when their parts change (BodyGen.BuildKept).
  - One view (#0516 row 3): the planet chain is gone from Program.cs (no PlanetView handoff; --planet, --dyson, --inside, --jump, --fieldview, --evolve, --alt and the km tour removed). The sample viewer, elements, microbes and style sets stay.
  - Our own 3D icon generator: the 24 HUD icons traced as solid shapes from content/icons.unt (IconForge).
  - The world's own weather drawn round you (rain, snow, storms with lightning, fog, all from PlanetWeather's fields).
  - Star layers for brown dwarfs and neutron stars.
  - Plates whose edges wind and break, new volcanic land as they move, and old craters that wear away by age.
  - content/earth.unt seeds: the earth-science lists, 17 planet events and 15 galaxy events.
  - Dyson-dimmed stars in the galaxy and universe views, and NebulaDepth for the game.
  - Dust dimming stars behind dark nebulae.
  - Screenshots written off the frame, and the view's step clocked in five parts.
  - Pictures kept as their own equations (PNG wvEq), and the changed ground saved as wavelet terms.
  - Our own JPEG 2000 writer and reader (C1 R1 and R2).
  - Meteorite kinds, a black hole's spin energy, surface ratings and colour mode.
- **Waits on the user's run** (one batched run, only when asked):
  - The things built above that haven't been seen yet.
  - From check run 1: the long rod across the sand, and the ground gone at 255 micrometres.
  - Full resolution scaling.
  - Sample sets 4 to 6 out of the sample viewer (#0516 row 3, after a look).
  - The GPU rows (#0516 rows 4 and 5).
  - Clip free-flight replay, and the encoder on the graphics card.
- **Waiting on nothing from Unity DNA-AND.**

## Before today

Where Universe stood (2026-11-30): the engine, its environment and the standalone universe, the side the game (DNA-AND) is built on. What follows is what is in it and working, what was checked and how, and what is open.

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
- Resource fields change with the world's geology over time: they are read from its live ground (carried by its moving plates, raised by volcanoes, reshaped by impacts and powers, the sea's level), and its ores thin once its own core says its plates have stopped (PlanetTerrain.PlatesMove from PlanetCore.Plates).
- Sound, the master music equation (src/platform/Sound.cs): the place you are sings its own waveform coefficients, one partial an octave over a root by your scale (the universe deep, a system lower-middle, a world's ground in the middle, matter high), gliding as you move; quiet, through the Windows wave-out device; N turns it on and off (kept as the setting sound).
- The weather is a wavelet field (src/sim/WeatherField.cs): each of heat, rain, ice, fog and flood laid on a 64 x 32 grid from the world's regions, kept as CDF 9/7 equations and read back smoothly anywhere (PlanetWeather.FieldAt); the card says the weather at the spot from it.
- A world's drawn clouds follow its live weather (PlanetTerrain.CloudWeather): more cloud where its wavelet weather field says it rains or lies in fog, less where it is dry.
- The resource fields are a wavelet map too (PlanetTerrain.FieldShareAt, FieldTerms): each field's presence over a 128 x 64 grid from the ground's own classification, kept as CDF 9/7 equations and read smoothly: how much of the ground round a spot is that field, made in the background and again when the ground changes.

## Where we stopped, 2026-11-30

Built today, every one committed and pushed (both remotes), each sent to Unity DNA-AND with its TODO line; most await a look in the program:
- The powers made real (#0292, #0299): land shaping, weather, sea, air, space, orbits; tidal wave, wind, tornado, fog, ocean current, fertile soil, minerals, salt, primordial soup, ozone, lightning, stellar flare, cosmic rays, supernova, nebula, asteroid belt, black hole, wormhole, genebank meteorite and life-seed (life.seeded). Life's fields: Weather.Fertile/Minerals/Salt/Flood/Fog/Soup/Radiation, Air.O3/Shield.
- From DNA-AND's Universe rows: names for stars, systems and galaxies; binary and triple systems; young systems with their disks; heavy elements by age; satellite galaxies (never round the galaxy you begin in); primordial and intermediate black holes; a hole's look by your angle to its jets, its dangers, its feeding in episodes; comets falling in, tails only near the star, short or long period by source; nebulae making stars; galaxy size pick; V for the view straight down; the 30 fps floor; ore by tectonics, deposits needing life and oxygen, deposit depths, fields by the live core; sound (N), with the game's GameSong seam; weather, clouds and resource fields as wavelet fields; giant bands by spin, cloud class by heat; landslides; hot Neptunes; moon capture (saved); moons within the Hill sphere; giant-impact moons; resonant chains; space resource fields; galaxy Hubble stage, gas, neighbours, collisions' starburst; ocean trenches; mantle convection.
- Seen working in a sight test: the hole's view-angle line, galaxy names, the card's weather line. A satellite bug found there and fixed.

Next time:
- One batched look (content/tours/sight2.unt, now able to pick far stars) at what awaits a look; the user closed the last run, so only when asked.
- Check the new content entries load (hot Neptune, intermediate and primordial holes): needs a full run.
- The rest of DNA-AND's Universe rows (build/work/dna-universe-rows.md: PARTLY and OPEN), then Universe's docs/OPEN-WORK.md.
- The choppy black-hole fall: processor-bound (the world tick, the gas); the gas made lighter, not yet measured.
- Every giant has its captured moons as well as its regular ones (SpaceGen, content/moons.unt moon-count and moon-capture): 4 to 24 by its mass, rocks and ice 3 to 80 km across, a tenth to half its Hill sphere out, at any tilt and often backwards, "captured" on their card; rocky worlds keep none. Systems with giants number their bodies anew, so a save made before keeps its bodies' sims by the old numbers.
- element.lay (the game's element brush): one named element laid in the ground round a spot (PlanetWeather.Laid by region, its reach as for minerals, a fifth of the ground at the middle at full strength), kept and saved (WTHR v6); a radioactive one decays by its half-life from content/elements.unt; a ground spot's card says "laid here: Fe 12%". The ground's grains (drawn on the card) show the top laid element as a mineral of its own, in its colour from content/elements.unt (GrainField.WithElement, 64 slots, the palette written to the card again when one fills), and the matter view's own grains among them, each a native grain of the element (MatterView.MineralOf).
- The game's Settings can set the render scale and full screen (Window.Ask with CmdScaleBase + i or CmdFullScreen; Window.ChosenScale and IsFullScreen to show): both kept between runs (settings render-scale and full-screen); full screen a borderless window over the whole monitor, display settings untouched.
- A moon's tidal heating on its card (SpaceGen.TidalFlux, content/moons.unt moon-tides): its planet flexing it on its oval orbit, pumped by a neighbour on a 2:1, 3:2 or 4:3 period ratio; W per square metre (Io's comes out about 2.2 against its real 2.5), with volcanoes, geysers or an ocean kept liquid under the ice by how much.
- Hypothetical planets, rare and marked (content/planets.unt planet-hypothetical): about one rocky world in fifty is a carbon, coreless or helium planet, a hycean world near the habitable zone or a chthonian core close in, named '... (hypothetical)' on its card with its make-up from the content; a carbon planet drawn as its own (content/terrain.unt carbon-world: dark carbide and graphite ground, a brown haze), a hycean world all sea (ocean), a chthonian core a molten bare world (lava); coreless and helium planets as the rocky kind they were born as.
- Deposits run out (content/resource-fields.unt field-deplete): the field.mine command (frame, spot, area, share taken) works the deposits in the regions round a spot, kept and saved (WTHR v7); a region worked out has no field left (PlanetTerrain.FieldAt, UniverseView.FieldHere for the game); a ground spot's card says 'deposit here: porphyry, 40% worked out' or 'worked out'. A field worked out is gone from the ground's colours too (the ground made again when a region is worked out).
- Hot springs, geysers and deep-sea vents (where life can start): PlanetTerrain.Springs at a spot, on a ground spot's card: black smokers along a spreading ridge under the sea, vents round a drowned volcano, hot springs and geysers round a volcano on land, hot springs along a rift.
- Where life could be, on a world's or moon's card (SpaceGen.LifeOdds; system-life-zone, moon-life): most likely with seas and air in the habitable zone; possible in an ocean under a moon's ice kept liquid by tides, under a moon's thick air, in water under ice; none in a giant's air, on molten or airless dry rock.
- Mountains change the rain: each region's wind from its belt (trade winds from the east, westerlies from the west, polar easterlies), a range's windward side wetter and its lee in a rain shadow (PlanetRegions.Land and Upwind, PlanetWeather.Update).
- Element chemistry (content/chemistry.unt, 20 reactions): the elements laid on a world combine with its air, its water and each other over its own years, region by region (PlanetWeather.React): sodium and chlorine to salt at once, sodium and potassium in water at once, iron rusting in oxygen air in decades, copper to green patina, calcium to limestone over centuries, phosphorus, sulfur and nitrogen to the nutrients life feeds on, uranium to pitchblende; carbon burnt in rich oxygen gives its CO2 to the air; gold, platinum and the noble gases stay as laid. Kept and saved (WTHR v8); a ground spot's card says 'formed here: ...'; planet.chemistry says each compound the first time it forms.
- Natural fission (the strong force, as at Oklo): uranium laid with water runs as a reactor while the world is young enough that its uranium-235 is over 3% (its share by the world's age from the two half-lives; past about 2.8 billion years none starts), burning its uranium, warming its region and raising the radiation; planet.reactor the first time (PlanetWeather.Fission).
- Dyson builds the game raises (dyson.build: system frame, completeness, builders): kept and saved with the systems (SSYS v4), on the star's card, its collectors drawn round the star in the open system filling from a swarm to a closed sphere, and the star dimmed by the share caught as seen among the stars round you (a closed sphere at 3%); dyson.built when it closes.
- Edge pan: the mouse at the window's edge pans as W A S D do, only with the window in front and the pointer off the panels (setting edge-pan, on by default).
- Painting on the ground for the game's brushes: GroundPaintWanted and GroundPainted, a stroke at each step of a left drag over a world's ground, never a camera turn.
- A panel drags by any part of it: a drag on a line, text, icon or button inside a draggable panel moves the panel (Widgets.Route); a text box keeps its own drag.
- planet.eruption: a great or super eruption said as its own event (its VEI and where), for life's die-offs; planet.reactor when a natural fission reactor first runs (saved).
- Galaxy collisions: once two galaxies' discs overlap, the starburst between them is drawn, young blue-white stars and pink hydrogen knots brightest in the crowded middle.
- Natural weathering on a ground spot's card, by the carbon thermostat's own law (rain, warmth, the air's CO2): clay and limestone, laterite, or barely touched.
- Tours: a dark-nebula pick (sight2's nebula stop); a test run's --press never pauses a tour; every tour shot traced in the zoom log ten times a second.
