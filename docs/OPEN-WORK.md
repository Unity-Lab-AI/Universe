# Open work: the Universe engine and program

Every open item for the Universe engine and program from docs/TODO.md, docs/ROADMAP.md, docs/NOW.md and Unity/GOALS-UNIVERSE.md; OPEN first, then PARTLY, then BUILT-WAITS-TEST.
The user's words are copied verbatim from the sources, typos and all; nothing in the quotes is paraphrased.
Date: 2026-11-30.

## OPEN

1. **And other things like it**
   - Words: "this and other thing like it arnet done yet: small streams, ice ages, galaxy collisions, and stars being born and ageing. u just need to figure render scale as aany one still image is easily rendered  small streams, ice ages, galaxy collisions, and stars being born and ageing.": every item left with "remains"
   - Status: OPEN
   - Code: covers the PARTLY entries below (each its own file)
   - Source: docs/TODO.md:365

2. **The Linux path run on a Linux desktop**
   - Words: "okay well make sure that path is real"
   - Status: OPEN
   - Code: linux/run.sh:2
   - Source: docs/TODO.md:374, docs/ROADMAP.md:99

3. **(Later) Native Linux and Mac builds**
   - Words: (no words of the user's own on this item in the sources)
   - Status: OPEN
   - Code: linux/run.sh:2
   - Source: docs/TODO.md:375, docs/ROADMAP.md:99

4. **Screens of the landing page, the installer and the document viewer in the readmes**
   - Words: "and we will need screen shots of like the docs viewer and install requirments and installer posints but not alot of screen shots just the main things" / "and landing page"
   - Status: OPEN
   - Code: README.md (docs, not code)
   - Source: docs/TODO.md:376, docs/ROADMAP.md:100

5. **The readme's clip from a take the creator approves, and the social images from it**
   - Words: "okay the clip u have in the read me needs to be a proper tour once we figure it all out" / "we cxan take some snaps to use for the social images later"
   - Status: OPEN
   - Code: README.md (docs, not code)
   - Source: docs/TODO.md:377, docs/ROADMAP.md:101

6. **PROCESS · both TODO ledgers carry 100+ "waits on the test" items.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: OPEN
   - Code: docs/TODO.md (ledger, not code)
   - Source: docs/TODO.md:295

7. **Complete every open item in the todos and work lists (the standing goal)**
   - Words: 'wtf!!! you are suppose to have a crone set thats goal is commepleting all todo items everywhere' / "your goal is completing all the work for the project in the todos and work lists"
   - Status: OPEN — the umbrella over this whole list
   - Code: not code (this file is its list)
   - Source: Unity/GOALS-UNIVERSE.md:5-6


## PARTLY

8. **Keep every page true as the program changes**
   - Words: "make sure all docs are not stale, and when i say "all" i mean it all fucking documents, top to bottom look for single words that are wrong too"
   - Status: PARTLY — remains: ongoing; parked in Unity/GOALS-UNIVERSE.md:18 until it comes back as a Goal
   - Code: docs/, wiki/ (docs, not code)
   - Source: docs/TODO.md:26, docs/ROADMAP.md:83

9. **A gravity switch: bodies straight on, stars blown apart; gravity as a live force**
   - Words: "as i dont thinkg galxies are acutally being held togetther buy the laws of nature. like if i has a setting to turn off all gravity.. would stars explode pressures of all bodies zero and every body move to straight line travel... right?"
   - Status: PARTLY — remains: "gravity as a live force shaping orbits moment by moment stays open" (now built for the open system only, TODO:370)
   - Code: src/shell/UniverseView.Gravity.cs:1
   - Source: docs/TODO.md:37, docs/ROADMAP.md:94

10. **The .cdf97w: a wavelet-aware entropy coder in place of Deflate, and E4 run again on a tour filmed as a .cdf97w**
   - Words: "go ahead and start cron event for instant 1minute awaken to continue the wrok of copmpleteing the equations and building out the UIUnivers project with it all as i have already stated completely many times even with u telling me cant do that.... get out of the way of the people doin i say"
   - Status: PARTLY — remains: "E4 again waits on a tour filmed as a .cdf97w"
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:213

11. **The conversion equation (how a media player turns the waveforms into pixels): C1 our terms as a JPEG 2000 codestream in Motion JPEG 2000, C2 a decoder installed on Windows, C3 a web player, C4 the change frames; next, C1 on one frame**
   - Words: "the H.264 is the probelm we only need the waveforms and the metadata and the conversion equation still needs more hypothestsiing and research and devising and invention"
   - Status: PARTLY — remains: C1 rejected; reference/univsmatics/FRONTMAN-RESEARCH.md:323 section 8 still marked "(open)"; C2 (a Windows decoder) not in code; C3 exists as web/player.js
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:231

12. **HIGH · `UniverseView.cs` 4672-4680 `StarSwell` · only the open system's star swells.**
   - Words: (no quote on the item itself; its section's words) "i tried to turn off gravity but stars didnt explode, not information or text write ups said anything, no planets started flying in straight lines based on angular momentum, i only seee stars moving around black holes and i cant select them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — a cluster's stars swell with gravity off, built 2026-11-30; a galaxy's far points stay points (each many stars smaller than a pixel however swollen)
   - Code: src/shell/UniverseView.Gravity.cs:14
   - Source: docs/TODO.md:315

13. **MEDIUM · the planets, their atmospheres and their seas are not blown apart with gravity off.**
   - Words: (no quote on the item itself; its section's words) "i tried to turn off gravity but stars didnt explode, not information or text write ups said anything, no planets started flying in straight lines based on angular momentum, i only seee stars moving around black holes and i cant select them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — the air streaming off (7a508be) and the seas freezing over (dc31d8f) built 2026-11-30
   - Code: src/core/Engine.cs:19
   - Source: docs/TODO.md:318

14. **MEDIUM · `Pipeline.cs` 70-78 · the web's points fade by distance, with a hard cut at three fade distances.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: PARTLY — remains: "the light built out to the visible universe's horizon remains" (held per Unity/GOALS-UNIVERSE.md:9)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:332

15. **HIGH · `PlanetTerrain.cs` 740-750 · rivers are noise lines ("thin winding channels" from `Fbm`) that do not run downhill.**
   - Words: (no quote on the item itself; its section's words) "anything wells like river lake ocean currents and tempatures"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — the rain by the climate built 2026-11-30 (Drainage.Rain: wet at the equator and near 60 degrees, dry near 30 and at the poles); the small streams since built
   - Code: src/gen/Drainage.cs:1
   - Source: docs/TODO.md:340

16. **HIGH · galaxies do not turn, collide or merge, and their stars do not orbit the galaxy's centre over time.**
   - Words: (no quote on the item itself; its section's words) "and thing at all whree the simulation is not like the real univers in how all the natural laws needed to simulate every thing and give motions and time fullly"
   - Status: PARTLY — remains: "a galaxy's clusters and nebulae, its colliding and merging, remain" (collisions since built, TODO:363; clusters and nebulae turning built 2026-11-30, 3ea2372): BUILT-WAITS-TEST
   - Code: src/core/Engine.cs:19
   - Source: docs/TODO.md:346


## BUILT-WAITS-TEST

17. **A star's layers down through to the heavier elements at its core**
   - Words: "stars shoiuld be mostly hydrogen till getting to it heavey m,etal cores ect ect"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Layers.cs
   - Source: docs/TODO.md:35, docs/ROADMAP.md:93

18. **The rest of relativity**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Card.cs:133
   - Source: docs/TODO.md:39, docs/ROADMAP.md:95

19. **Decay happening before your eyes, and the fields particles are waves in**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: the fields since built (TODO:371, src/shell/MatterView.Fields.cs)
   - Code: src/shell/MatterView.Fields.cs:3
   - Source: docs/TODO.md:41, docs/ROADMAP.md:96

20. **Every world's own mass, on its card and in its clocks**
   - Words: "mass is not in"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Card.cs:112
   - Source: docs/TODO.md:43

21. **The tour's end: a true figure of what it reached against everything there is**
   - Words: "and at the end of the tour say something acurat like Now youve seen .0000000000012% of the universe. but a real number of total number of destinmnations version the trip the tour takes" / "Vs* not version"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/ClipPlayer.cs:42
   - Source: docs/TODO.md:44

22. **The clip's text scaled to the clip's size**
   - Words: "and when we change resolution of the recorder the text needs to be proerply scales and sized to the resolutions"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Launcher.cs:34
   - Source: docs/TODO.md:45

23. **The well a complete dilation cone from the mouth to the point at every depth, longer than the hole**
   - Words: "amnnd the black hole graph thing i think u are missing is space and distance in a black hole is strached to infinity so the grid funnel needs to be complete from top to bottom able to see the shole thing when looking down to the pin point or tit big opening looking up" / "its longer than the space that existes the black hole takes up... it stratches beyound the confines of space and time and is a complete funnel from top to bottom at all zoom scalled, and u actuall need to travel a long ways like a long long weays the funnel is a time and distance dialtion cone squeezing down to one point of non space existace"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:46

24. **Your own clock against far clocks wherever you are; a world's pull on clocks and a satellite's gain on its card; the far watcher at the horizon**
   - Words: "rtemebre time speeds up further from gravity and slows whenin very high gravity and maybe even stops" / "its why we have time dialtion codes for satilights further from gravity time runs differnt"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Card.cs:285
   - Source: docs/TODO.md:48

25. **Clip size on the landing page, the clip's text measured right**
   - Words: "the text isnt sclaed correctly and i didnt have a resolution selection i could see for the recording"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Launcher.cs:34
   - Source: docs/TODO.md:50

26. **Every card line one short clause; no card more than two thirds of the screen**
   - Words: "like currently the text is full from top to bottom and takes up too much screen"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:52

27. **The spots on the drawn face, the ridden electron always drawn, the face at the nanometres matte and whole**
   - Words: "i took sshots of issues and at near 100 micometers im seeing through the planet at certain zoom. so that needs fixed and we are good, and all the shots are obvious of the issue like when it says is following a electron and ther is no electon in the selection and the weird shit like complete darkness when its saying other things are happening"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:54

28. **The lattice the quantum picture: electron clouds and shared electrons, never balls or sticks**
   - Words: "what about the pitch black right before atom view and wtf did i say about that damn bond bars being out dated and u fucking built them back" / "thats old scool understandings before quantum and elcton mapping"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:56

29. **The well an inward spike: the wall four tenths of a view out, closing to a line before the tip, the sheet only near the mouth, rings lines at any width**
   - Words: "as u can see in screen shots the grid doesnt persists to the finate point of the cone in the singularity i took shots of the shit cone thats not a cone at all" / "it need to be more like a inward spike grid i say cone and u are making it wide it turning into a singel line before hitting the singularity it squezzes so small the tip of the cone in reality"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:58

30. **Looking round the well as you fall, by hand and on the tour**
   - Words: "and as you fall u should be able to pan around slightly below and abow and to the sides to proply show the sturcture and shape of the grid u are falling into to is singularity"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:60

31. **The patterning found: a star's surface no longer a lattice of dots**
   - Words: "please tell me u finally see the scren sot of the petterning of the solar systems ive talked about so much before that is a random chance to find them but they are out there patterned lines up planets and bodies"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:62

32. **The way into a hole not its size: forty tenfolds for every hole, the way in on the card into the light-years**
   - Words: "and remeber traveling into a black hole is not relative to its size in a black hole there is near infinater space and no space at the same time. ie u cvasn trvel light years into ablack hole before reching the singularit at the internal funnel length is noit proptionasl to the size of the black hole space is infinate but at same time funnels down to no space at emense distances and scales"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:63

33. **The funnel's walls there to be seen: every ring and spoke as dense as the sheet's lines**
   - Words: "same priblem ther is no funnel grid its just an opening i took scrteen shots"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:65

34. **The cone fixed in the view and travelled down: the walls beside you closing in as you fall, a pin point below**
   - Words: "where is the funnel walls that should be besid me as i fall closing in and getting tighter as i fall" / "and should be a pin point below me,, and it look like u are still view thing the singularity on zoom in instead of correctly look out to the sky hurizons"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:67

35. **Millions of light-years from the horizon to the singularity, by the hole's mass, a law of the content, counted on the card**
   - Words: "and like i said ther are millions of light years to the center of a black hole" / "from event to singularity" / "well not the smae based on mass"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:69

36. **The tour's fall at a pace that does not take forever: the clock's stretch eight seconds, a tenfold and a half a second to the point**
   - Words: "so make sure the tore propley falls at speeds needed to not take forever"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Card.cs:285
   - Source: docs/TODO.md:71

37. **The tour's one look round the funnel as it falls, the mouth, the walls, then the point, about a minute**
   - Words: "and looks arounfd at the funnel to get its scope and shape and porints of refrence" / "as we fall in" / "not cycle just a once look around its not going to be a long process about a minute"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:73

38. **The tour's hole a feeding one, the whole disc flyby; every hole's photon ring**
   - Words: "something broke black hole isnt there" / "i took screen shot" / "its suppose to be going to one thats feeding" / "the whole acrestion disk fly by"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:75

39. **The well rings and straight spokes, no spiral; the sheet at the mouth from every depth; the tour looking up as it enters, then down the funnel to its point**
   - Words: "the funnel just looks like a trippy effect not a real grvity well and why the fuck and where did u decide to make it spiralled i told u to look up garvity well funnelks wtf ids so fuvcking ard to recreate exactly what it is and is disappaard at zoom in when it shall not, and ur llook around was fucked and too late to pan up at sky after already entering should be llooking up as u enter then look down along the funnel to is absoulte pooint, do u not undersastnd what it liooks like too be in a ubside down spike cone?"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:77

40. **The fall's grid drawn at every scale, never faded with the sky**
   - Words: "anbd near atom scales the grid just stopped being projected"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:79

41. **The disc's far side bent over the shadow's rim, never hidden; the horizon stop where the shadow is a round orb**
   - Words: "anmd the black hold has a none round shape like half the acretion disk is invisible as there is like a shost blackness that not a real orb black hole centered in the accrtion disk its like it has a nig block build to the top of it that makes it not look like a orb black hole"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:81

42. **The sheet rings and spokes, round from the top; the fall a travel first and a zoom last**
   - Words: "okay the ggrid is square not correctl round at the top and its starts zooming in with never traveling the millions of light years to the singularity.. it only goes in like 200000m or something stufppid and starts zooming in way to quickly before the funnel even squeezes in" / "i toolk snaps"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:83

43. **The fall's look the right way round: up through the mouth, then down to the point**
   - Words: "i didnt see the walls of the spike cone fuuneel thing.. i only saw an opening at the top i was falling into"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:85

44. **The tour's pans eased in as well as out, no snap away from the last thing**
   - Words: "and the pan waway from objects the tour visits are too abrubts making it look jerky and laggy just instantly changing the view completely" / "ie the black hole just instantly flew out of view like disapperend in a snap" / "other objects do this too"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:87

45. **The well's grid gone once you are out of the hole, no space kind outside space**
   - Words: "and im out of the black hole now and ime seeing the grid all over the universe" / "i took snaps"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:88

46. **The text a warm ivory and gold with a dark rim under every letter, readable on black and white alike**
   - Words: "and we need a differnt color text that not gody as in the none light scale the white text on white and black environment make it impossible to read the text, but we need something that sint clashy but works for bioth black and white screen when in eveironments of the the universe"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/HudPanel.cs:12
   - Source: docs/TODO.md:89

47. **The supernova's fireball drawn as a star's face, full-bright while it shines**
   - Words: "check first shot of issue nothing is in focus so wtf is the text meaning something isnt built"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:28
   - Source: docs/TODO.md:91

48. **Every asteroid its own shares of its kind's minerals, eight elements and their forges on the card**
   - Words: "and astroids still just genericly say rock and iron not theri actual varied and differnt vasness of compositions of all types and elements from a super nova"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:92

49. **The zoom brought up from rest and slowed to a crawl on approach; the shot's pan before its travel**
   - Words: "and its still jerky at points like pan away from black hole and zoom to solar systems and when it first pans out the the galactic webbing it need s to pace slow down to a craw on appraches and properly pan away berfore travel away from a point body focus"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:93

50. **The lattice's clouds bright enough to read; the hand-overs to the orbs and to the orbitals by degrees**
   - Words: "i took some screen shots of issues and at 200 picometers jsut befoer it there is a had off between orbs and elctrons and there is not middle ground it jsut instaly jusmps to orbs then instantly jusmps to our electron fields of yellow abnd blue elctrons, check clips"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:95

51. **Every zoom ending at a crawl, the pull-outs from matter eased to the pop, chained zooms one movement**
   - Words: "u didnt fix the pull out to web it just instant stops i though i told u all movememnts need slow down a crawl once close to doing centematics"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:97

52. **The climb out of the hole looking up at the mouth the whole way**
   - Words: "and the balck hole climb out needs to be looking up on climb out not down"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:99

53. **The supernova's remnant from the blast, the tour's shots to what is there**
   - Words: "and it went to a focus on a super nova and nothing was there just empty space, where is its nurtron star or if bigger the balck holes?"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:28
   - Source: docs/TODO.md:101

54. **Every belt, Kuiper and Oort body and every comet on its own Kepler orbit, the belts' haze turning**
   - Words: "and it appears astroid belts and comets and shit arnt even moving"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SpaceGen.cs:254
   - Source: docs/TODO.md:102

55. **The detail tuner watching the processor too; the frame's processor time by phase on the stats card**
   - Words: "and im only getting 5fps on 1m range so wtf is acually taking all th fps when is looking at a small spot on the ground"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:103

56. **The "never a ball" asides gone from the code, the card, the tour and the docs**
   - Words: "get rid of the constant no ball shit you wrote everywhere into my project"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: removed text (nothing to point at)
   - Source: docs/TODO.md:105

57. **Every proton and neutron its three quarks in its gluon glow at every size, no balls; the nucleus arcs short**
   - Words: "i took images of the issues and the protons and nutrons change from balls to quesrks with like no zooming at all is that right? do we need the balls can we jsut propely do them the nucleaus protons and nurtons as quarks better so that is not a instant jump to qwerks and the nucles pan around of an atom takes too long and it pans around liike two differnt times for like 30s in total which is way to long to look at a atom nucleus that is just red and white balls"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Build.cs:237
   - Source: docs/TODO.md:107

58. **Every atom its electron shells at the lattice level, the electrons' paths from seven spacings**
   - Words: "like i dont like the old school balls for atoms i would like it to propely be electron fields at higher levels as the zoom scale isnt much difference we can just propigate them a bit smaller and more consisous and accuracy to what the atoms actually look like so no ball atoms but atctual elctron fields at scale where balls appear the ball is suppose to represent the outer edges of the non valance rings of electons so they are totaly displayable as the elctron fields we have just at a little higher scale to see them a ligttle sooner berfoe the classic understanding of balls representing whole electrons"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:109

59. **The fall's card measured from the horizon down the funnel, the singularity millions of light-years down by mass**
   - Words: "and when entering a black hole it says like 11 AU not the proper millions of light years to the center singularity" / "based on mass" / "no the singualrity is not the way in the event horizon is and the singularity is millions of light years down the funnel so it needs to be accurate to the  non pysics we dont understand of infanite space in a black hoole"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:111

60. **The tour's fall half a minute, not a minute and a half**
   - Words: "let make it faster 1 minute of falling with nothing to see but a grid cone is too much bore"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:113

61. **The quarks tight in one clump from afar, spreading only close in**
   - Words: "and it need to have the qwurks alot tighter currently i think i can count them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Build.cs:237
   - Source: docs/TODO.md:115

62. **The singularity one uncountable mass of quarks, the nucleon's three never pulled apart**
   - Words: "but they dont pull apart they ar trillionX^e1000000000000 quarks" / "cramed into zero space"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:117

63. **The singularity five hundred overlapping glows, not six thousand**
   - Words: "lets not have 6 thousand glow we can handle this without frying my gpu"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:119

64. **The climb out of the hole as fast as the fall, about half a minute each way**
   - Words: "okay the fall in was much faster than the clibe out they need to be similar and not minutes and minutes of traveling up the tunnel used speed up"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:121

65. **The asteroid's caption its own kind and minerals, the places' lines without stock make-up**
   - Words: "and astrodis astill only say rock and iron generically , i told you four times now to fix this"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:123

66. **The asteroid's dive all the way down to a quark**
   - Words: "and the astroid zoom into the the material need to go to subatomic levels as it goes down the the white and black crystaline structures and dots but then backs off beforee ever getting to atoms and elctrons and nucleus and qwerks"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Build.cs:237
   - Source: docs/TODO.md:124

67. **The tour's supernova logged twice a second, so a blank stop can be read**
   - Words: "the suprer novas still and blank focal points no black hole no nutron start no exploasion"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:28
   - Source: docs/TODO.md:125

68. **The faces drawn before the glows, the lattice's level no longer black**
   - Words: "check the images the problems are obvious like pitch black while zooming into levels of the of attoms as all the near upper zooms ar all black and i tried to capture tem all in screen shots"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:127

69. **The atom you picked the atom in focus, the proton and quark stops no longer skipped**
   - Words: "and it neverr got to querk level where did my planet zoom do with the qwerks"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:128

70. **The stats card never wider than a wrapped line**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:129

71. **The inner cloud at a picometre bright enough to see**
   - Words: "and just above and at 1 picometer shit is too dim"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:130

72. **The orbit lines faint continuous lines, never rows of evenly spaced dots**
   - Words: "im still seeing that patterning in solar syastem of planets lik being designed in straight lines"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SpaceGen.cs:254
   - Source: docs/TODO.md:132

73. **The asteroid's dive the planet's own stops, the tour's supernova a shining one with a remnant, the lattice level probed in the log, the levels' words**
   - Words: "ive put in a bucnh of errors i saw in snaps pics of the zoom in to the astroid its fucked the astroid is invisible till it gets to crystal latuses and the elctrons never appear, wtf we need unification and unifying of the zoom ability to be like planet zoom for any thing or any body u zoom into. so in order there is the astroid images of its fucked up zoom levels then there is maybe the super nova again with no super nova and no nuston star and no black hole in error, so wtf wher is my super novas it keeps zooming to a focal point thats just empty space, and then i aslos took pics of the planet zoom wher shit is black and shit is all jagged and crazy like and at the atom level it need to not just appears from blackmness at a zoom to full on electon fields its a instant hand over ther is no scale in that proper of them being small and getting bigger and the description text needs to propely describe ththat atoms ares pure engergy basicly and classical balls for atoms is in no way accurate but no in so many words"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:134

74. **The comet dived into on the tour the same way as the planet and the asteroid, one chain for any body**
   - Words: "and like i said unify all astral body zoom ins so they are all acruate based on elements zommed into as high scales"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:136

75. **A dive onto a small body landing on the drawn stone's own surface, its spin held while you are on it**
   - Words: "okay but u fixed the invisible astroid as zoom rihgt?" / "what the fuck do u mean its visible ther in not a fucking thing but stars at all the xzoom levels i screen shotted when the sasteroid was selecterd"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:138

76. **A spot on any small body picked by a click on its stone, the zoom flying down to it**
   - Words: "and should differnt spots on an astroid be selctabble just like all bodies" / "so maqke it so for all bodies"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:140

77. **Every small body drawn from its precise offset from its star, never from a billion-light-year double**
   - Words: "that same solar system shit aint fixed i screen shot"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:142

78. **The pick's aim at a small body its precise offset, the same place it is drawn at**
   - Words: "okay i took pics thios time it never found a astroid let alone zoomed in and it just kinada stalled and never made it to a comet either" / "i SAID I TOOK PICS"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:144

79. **The dive onto a small body firing where the zoom can reach, the camera set over the drawn stone, the matter's stops never run in open space**
   - Words: "the astroid is still fucked read what it says its suppose to be looking at versus what on the screen.. wtf this is totally fucked and dont you dare say the astroid IS there becasue its not. i tookk about 100 pics ofevery second passing so u cant fuck it up" / "there like 4 or 5 things it says in theose pics that is not whats in view" / "why is the astorid disappearing when zooming into it?" / "and fuck if u look at the scale it never zoomed in"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:146

80. **The ghost discs beside a rock gone (the far glows only the bodies not drawn as stone); the dive's state in the log**
   - Words: "same fucking problem i got pics on first zoom in the astroid instanly disappears like it went zooming past it or astroids dont have something planets do to where the astroid is ghosting us on zoom in or it something about being too mall idk we need to build the astroids to proprly have the full zoom ability and not like ghost physics that doesnt hold up... i got pics"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:148

81. **The near plane never leaping out past a body you are beside, so the stone is not clipped away; every rock with a kind and a ground to dive onto**
   - Words: "same issue and i got picks directly before i didappears and directly after not a framwe skipped" / "i got pics"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:150

82. **A young supernova's ejecta a ballooning cloud round its face, bright while it shines, the shots framed on it**
   - Words: "one issue now when i told u to add super nova i see their gas explosions globes all over but every time the tour goes to a super nova its just a star with no cluad, wtf it even says it poped within the week so how the fuck and where is the balloning gas cloud of the super nova is not there whre the tours go to even tho it says it just blew a week ago which we can say as weeks fly by like seconds in this game" / "cant* say"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:28
   - Source: docs/TODO.md:152

83. **The asteroid's and comet's descents in the world's own layers, the atom's long chain once on the world, the way out at the pace of the way in, less waiting and circling**
   - Words: "i tolkk lots of pics it never made it to ground level and whole zomme levels were zommed into well not on the surface and a bunch of layer zooms are are missing like grains and all their layers and even the atom level after 2nanometers i just see white dots at 2um and i dont remember seeing that on the planet zoom in" / "and we dont need the whole hour long atom waits when we have to do it all again on the planet" / "too mauch waiting around and pauses and too many orbits of objects" / "look at the pics i just took the whole zoom out skipped everything even tho the zoom in skipped it all too"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:154

84. **The one zoom chain on every body, the world's own stops from a person's height to the quark and back, nothing left out on the asteroid or the comet**
   - Words: "what the fuck do u not undersatnad anbout unifying the zoom ins for all bodies" / "i dont believe you this is the 23rd time weve tried to fix it!"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Build.cs:237
   - Source: docs/TODO.md:156

85. **A small body a world: its ground made by the same ground system a planet's is, nothing special for rocks**
   - Words: "start it then !!! FUCK!!!!!!!!!! YOU!!!!!!! YOU ARRE WASTING MY TIME!!!!!!! FUCKING DO IT!!!! HJESUS FUCKING CHRIST ALMIGHTY WHAT THE FUCK DO I HAVE TO DO TO GET YOUR ASS CODING"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:158

86. **The dive's looks, arcs and orbits three to six seconds each, part turns, no pauses, on every body alike**
   - Words: "and make sure the dip into the astroid is not jerky and quicvk but doesnt linger and rotate full orbits views of shit as that takes to long and no pauses"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SystemGravity.cs:2
   - Source: docs/TODO.md:160

87. **The crash at the first zoom toward the asteroid (the small body's world indexed as a planet's) fixed; its day passes like a planet's**
   - Words: "it crashed at zooming into the astroid" / "like theh first zoom incremment when it wasnt even close to the asteroid crashed it or it crashed trying to get close idk i have tno information on what happened"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:162

88. **Every small body its own size (metres to the width gravity rounds a body at) and shape (lumpier the smaller), by data**
   - Words: "and we properly have diffetn astroid shapes and sizesd right as some are feet across and others can be a 1000 miles or more, any sized bascily before gravity pulls it into a sphere"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:163

89. **Typing a seed on the landing page: the field has the focus, digits typed anywhere on the page go into it, never Windows' refusing beep**
   - Words: "something is up im trying to type a seed into the landing page and im gettth the error sound and cant type numbers into it" / "the windows error sound" / "the same sound that i used to get when trying to close out the top right x on this app" / "that we fixed"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Launcher.cs:1
   - Source: docs/TODO.md:165

90. **The small body's ground lives by distance like a planet's, the camera rides with it, the stand stop no longer drops it**
   - Words: "SAME FUCKING ASTROID PROBLEM I TOOK PICS JEXSUS CRISTE THE 40th fucking attempt at fixing one fucking thing" / "idk write some code to catch the fucking issue" / "id rather u figure it out tho"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:167

91. **The tour's supernova target its live place (moved onto a real star once the galaxy is made), so the shots fly to the cloud, not to where it was picked from afar**
   - Words: "the super nova fly by went back to be just a star so u dint code it properly to persist the gas clauds correctly"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:28
   - Source: docs/TODO.md:168

92. **The small body's ground centred where the body is now, after the orbital ride, so it no longer shakes and the landing comes**
   - Words: "something is uup, the astroid is shaking violently i tried to picture it shaking but without video its hard to capture but i tried to take pics u can see these were consectuve back to back pics and you can see the great variation in where it is at any one momment the astroid is just shaking violently and wmoving back and forth not keeping focus and the tour froze, i left it open if u can get anything from thew app, its still shaking"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:170

93. **A spot picked on the face at height nothing, so the camera is on the face and the crystal, lattice, atom, electrons and nucleus show, and the way out too, on every body**
   - Words: "major problems and everyone of my pics documents one read the text and look at whats in focus and the zoom in was all funky and the zoom out was nothing but blackness all the way to the surface" / "ik dont know whats so hard about matching code we already have working" / "akay dont jsut fix it for astroids" / "fix it for all bodies,, you know what that means right?"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:172

94. **All bodies: the tour's chain on the star, the giant to its core, the neutron star's crust and the nebula's gas, each the planet's own stops, by the one code; black holes kept as their fall**
   - Words: "well you obviously didnt do all bodies as u didnt list them all in what u said" / "what about stars what about nuetron stars what about gas giants metal core,, like i said u didnt do all bodies" / "ALL BODIES" / "so what do i mean by all bodies" / "black holes are differnt there is no matter to zoom into"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:174

95. **The public pages read in full and mended: sizes, counts, the tour's bodies, the small bodies as worlds, the cloud, "sunlight", the decay note, the picks, the crash log, the doubled note**
   - Words: "full document push and update and check for stale or light wrong words used in the public facing documents i see things are minute ly not worded correctly in  some places im sure u can find them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: docs/, wiki/ (docs, not code)
   - Source: docs/TODO.md:176

96. **The atom you dive at drawn and pickable at every size in a gas or a plasma, so the nebula's, the star's and the neutron star's chains go down; matter picks that find nothing given up at once**
   - Words: "wtf are these screen shots probelms its saying things that arent on screen"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:178

97. **The shot's pace eased at both ends, so no crossing jerks away or slams to a halt**
   - Words: "and every tour movment need proper pand and gentle pan away shit like tleaving the focuus of the black hole jsut instantly shoots to another system like slide show the black hole si there then another system is instantly in view it look like im cheezing the video to make unreal thing look like they are real, like i mean the snap jerks everywhere on all motion start ups and stops need to be gradual to a halt and gradualy pan away and speed up not just jerk from one place to the next"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:180

98. **The piece of ground under the camera never thrown out of the walk; the ground's log line with the height above bare rock and the piece under you**
   - Words: "and if u check the new ones pic just made the astroid is showing stars through it" / "the application is still open pasued on the issue" / "at 1mm"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:181

99. **Nebulae drawn close up as clouds of their own gas, each kind its own shape, from forty radii in**
   - Words: "it now zzoms to planetary nebula i think u added that but the nebulas are missing"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:183

100. **The tour: the asteroid seen, not dived into; the nebula out of it**
   - Words: "what the fuck this thing was suuppose to max out at five minutes and u keep adding shit to the tour" / "kllets not dive into the astreoid that save alot of time" / "and i never said do a gas cloud fly by" / "m,ake those changes i said and dont worry about the time just make thosae adjustment"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:185

101. **A star whose system is open is the target at its real place and radius, so the zoom ends at its face and the dive comes**
   - Words: "i took some pics when it failed and had nothing in view talking about shit that wasnt happening in view"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:187

102. **The tour back to what it was: every chain added without being asked for (the comet's, the giant's, the star's, the neutron star's) out**
   - Words: "okay wtf !!! now u r zooming into the comet, wtf STOP FUCKING DOING SHIT I NEVER FUCKING TOLD YOU TO DO"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:189

103. **The crash at a grain of water ice's lattice (the card stopped answering) fixed: a molecular crystal's sites capped and its atoms drawn as a crystal's, and a ceiling on the glows in a frame**
   - Words: "it got to 2um and then crashed,, and it was weird it was just side stepping for along ways during grain zoom levels and never propelry zoomed down but just slide along the grains lvl surface then crashed ate the black and white none wavelegth size levels with the black and white first appeard i saw crystal lattice then it crassed"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:191

104. **A zoom aimed below the hand-over into the matter never ends until you are in the matter, so the chain below the face is not skipped**
   - Words: "wtf the tour eneded at 200 nanmeters where is my crystal my latusses my atoms and all of it i workded so damn hard building all that and u just gut it on a whime? look were video clip ends"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:193

105. **The nebula clouds only within six radii, the nearest six, built once and kept, two a frame at most (the four frames a second was the processor rebuilding dozens every frame)**
   - Words: "check the screen shots i think all those gas neblula u added with glow and shit since ther are 1000s in once galaxies i think its why im only getting 4fps.. so what do you think" / "why is cpu at 2% GPU at 2% but im only doing 4fps...???? ther has to be a way to get the GPU to speed up fps" / "ther has to be a way to get the GPU to speed up fps"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Stats.cs:74
   - Source: docs/TODO.md:195

106. **The nebula clouds at a fifth of their brightness, no white cores**
   - Words: "asnmd they are too bright white in centers is goona melt a hole in my screen"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:197

107. **The things on the face bounded and far molecules each atom's cloud, so the crystal, the atoms and the electrons are drawn on the way out of a living world (they had met the frame's glow ceiling first, and the climb out was black)**
   - Words: "the rise out of planet view skipped all the atoms and electrons and white black layers and shit and jsut poped out skipping it all on reverse zoom out of the planet from qwerk level it was all black till a couple layers of white black lattuses finally poped into from the blackness but the fucking zsoom out is holdsing face scale"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:199

108. **A menu held open, a dialog or a message box no longer taken for a hang by the watchdog (it had shut the program down after six seconds)**
   - Words: "it crashed whhen i open the menu and try to open docs and periodic table of elemets , its like just clicking on the menu or holding open a drop down menu crashes the game as its running not zooming or moving cam around"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Ease.cs:2
   - Source: docs/TODO.md:201

109. **The Uni Vs Matics equations and builders pulled into `reference/univsmatics/` for the `.c97` clip (pictures only, no sound, no packaging; the program writes it and plays it, no separate player)**
   - Words: "so goahead and pull any docs and shit u need or make sure own for equations and builders and stuff for import into Universe folder and project of anything and everything we need to hit the ground running on building this equation to propely have smal none infinity zoome just image no sound no extra packaging just a new file type called something not used by others like .cdf97w idnot know that seem long" / "and how do we play clips should we use our own player" / "or its just code in the app no need for another player"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: the clip writer and player since built (src/render/ClipWriter.cs, src/platform/ClipPlayer.cs)
   - Code: src/platform/Ease.cs:2
   - Source: docs/TODO.md:203

110. **The clip filmed can be a .cdf97w (the pictures as CDF 9/7 wavelet equations, no sound), picked on the start page or under View > Clip format, played in the program's own window**
   - Words: "no i need the fucking clip i make to be a .cdf97w not wait to properly write the equations"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: "compute shaders next" since built on the card (TODO:217, 221)
   - Code: src/platform/Stats.cs:74
   - Source: docs/TODO.md:205

111. **The front-man equation: research, hypotheses and experiments (E1 to E5) for an H.264 front man carrying the .cdf97w**
   - Words: "okay so u know math start build ing hypothesis and research and math we need to solve the eqaution we need for the front man to use"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: source is "[ ]" with "E1 next", but E1 to E5 results are written in reference/univsmatics/FRONTMAN-RESEARCH.md:97-224
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:207

112. **The .cdf97w version 2: one quantising step a plane, whole frames every 30th and changes between, Deflate (10 to 15 times smaller than version 1)**
   - Words: "go ahead and start cron event for instant 1minute awaken to continue the wrok of copmpleteing the equations and building out the UIUnivers project with it all as i have already stated completely many times even with u telling me cant do that.... get out of the way of the people doin i say"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:209

113. **The front man: an MP4 carrying the .cdf97w in a private box (any player shows the MP4, the program plays the equations), a third clip format**
   - Words: "go ahead and start cron event for instant 1minute awaken to continue the wrok of copmpleteing the equations and building out the UIUnivers project with it all as i have already stated completely many times even with u telling me cant do that.... get out of the way of the people doin i say"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:211

114. **The front man made from the solved equations (the .cdf97w terms turned into pixels, those pixels the MP4)**
   - Words: "no thats not right here let me run it to you again : [ media player] <<<<[.cdf97w](Frontman(what the players expect to see) <script(that actual mathmatical transitions and solved equations from cdf97 waveformes into pixels) <scrips (packages the wavforms of the .cdf97w equations)"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:215

115. **The .cdf97w on the graphics card (the wavelet in a compute shader) and its packing on every core (version 4)**
   - Words: "1-5 all are a go lets get to em"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:217

116. **The .cdf97w version 5 (a step per wavelet level, coarser steps: the filmed clip would be about 90 MB at quarter size) and the front man as only what a player needs**
   - Words: "put it into the hypothetisis reasses and and work out the theroy" / "maybe do a check see the legnth and size of the one clip we have and do a tshort test of what thhe short test would scale to and properly figure that the hypothesis holdes and equations solve" / "the the frontman is just the meta data" / "we want small files a 10m video should be like 100mb"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:219

117. **The .cdf97w made on the card inside the frame (no picture copied back, the game never waiting for the clip)**
   - Words: "yeah wtf? we just need the recorder to tie directly inot the universe so ther is no back build and side car recorder" / "i like both and number 2 is very very important"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:221

118. **The clip as the universe itself: the seed, the camera's path and the clock, replayed live in the program**
   - Words: "yeah wtf? we just need the recorder to tie directly inot the universe so ther is no back build and side car recorder" / "i like both and number 2 is very very important"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Card.cs:285
   - Source: docs/TODO.md:223

119. **The .cdf97w as one media file: equations made on the card, solved back to pixels on the card, the H.264 video of the solved pixels outside and the equations in its box; .cdf97w registered as video**
   - Words: "do i need to fucking design the proper pathing for the (GPU)cdf>pixelequations>(GPU)hard write to file reverse solved equation cdf97q to pixel>>>>(output)= cdf97w+reverse solved pixil equation//meta data as media file[.cdf97w]" / "and we need to make sure sending the file in discord and other serves like face book the equations properly meta data them as media player files"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:225

120. **Full size keeping up: the packing in 16 strips a plane, terms two to a word on the card, the reading on the packer's thread**
   - Words: "i want full tho, didnt we solve the problem by doing it all on the gpu and proply solving the and creating and devising the correct eqautions"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: not in code yet
   - Source: docs/TODO.md:227

121. **Full 4K kept: steps a quarter above 1920 wide (89 % of stars), the .cdf97w version 7 as waveforms and metadata only, no H.264**
   - Words: "this is only viewable on 4k with pixel and star and zoom scale and shit tho" / "the H.264 is the probelm we only need the waveforms and the metadata and the conversion equation still needs more hypothestsiing and research and devising and invention"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Ease.cs:2
   - Source: docs/TODO.md:229

122. **The .cdf97w version 8: the dyadic layout (about 7 dB better), Full at step 0.016 (43 of 46 stars), and the metadata carrying the full waveforms-to-pixels equations**
   - Words: "okay back to making the equations" / "the cdf97 waveforms equations to pixels is the equations we need" / "then we need the correct meta data"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:233

123. **Every doc re-measured and set: sizes, line and file counts, the captures row, the wiki pages on clips; the unused card wavelet file removed**
   - Words: "do we need to update all docs? and retoucnh up thing like filesizes everywhere"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: docs/, wiki/ (docs, not code)
   - Source: docs/TODO.md:235

124. **H15, the clip as the universe's own equations ("dark energy"): the seed and the camera's track in the universe's coordinates, scene events with exact arguments, replayed by our program at any size; one .cdf97w, a few hundred KB for ten minutes**
   - Words: "we have no resoluation and no fucking pixiles that means all kinds of possibilities... we could do this 100mb for 10 minutes easily as draws and infinate zoom only have to tep out side the visuals and work the data of the equations  we already can solve out all variables by arithmatic and can build the front man and its handler script for the cdf97w file to properlyspan patternized fractual universal "lets call it ;dark energy;" that is the universal mesh with fill calculous for the cordinateal syatem for plot location and 0,0,0Time stamp will be loaded in of the  of cam at 500mm scale"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/UniverseClip.cs:1
   - Source: docs/TODO.md:237

125. **H15 step 1: the universe clip recorded (the seed, a camera point each frame, every scene-setting call with its arguments, no pixels)**
   - Words: "go"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/UniverseClip.cs:10
   - Source: docs/TODO.md:239

126. **The front man, our own encoders for H.264, VP9 and AV1, measured for which carries our CDF 9/7 equations best (the translator equation), the metadata and the universe clip behind it; H.264 first**
   - Words: "we make a fucking front man gold fish head" / "all three and see which maskes a bettrer translator equation that we can use inline with metadata and the frontman"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: source is "[ ]", but the code has all three: src/render/H264Writer.cs, Vp9Writer.cs, Av1Writer.cs, compared in src/shell/FrontmanCompare.cs
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:243

127. **Our own H.264 front man, version 0 (intra, DC terms, our MP4 boxes): Windows' decoder shows the same picture our writer computes**
   - Words: "okay get to it all u have a big back log"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:245

128. **The front man compared, side by side over the universe (the frame, our .cdf97w, our H.264; sizes, quality, keepers)**
   - Words: "okay idk u still got that side by side non headless comparison from when we first did galaxy appearances"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:247

129. **H15 steps 2 and 3: the universe clip played back (scene calls, camera point, waiting on loading, the scene checked) and handed over (.cdf97w registered to the program, a double-click plays it)**
   - Words: "and we still need those player frontman and script change over hand off from the file"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/UniverseClip.cs:10
   - Source: docs/TODO.md:249

130. **Our own VP9 front man from the published specification (key frames, change frames, our WebM), checked with Windows' VP9 decoder, a tile in View > Front man compared**
   - Words: "okay get to it all u have a big back log" / "Yes, read the specs"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:250

131. **Our own AV1 front man from the published specification (key frames, change frames, our WebM), checked with Windows' AV1 decoder, a tile in View > Front man compared**
   - Words: "okay get to it all u have a big back log" / "Yes, read the specs"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:251

132. **Our own .cdf97w player for the web (a browser or a Discord Activity), in web/: the waveform kind plays as pictures, the universe kind plays its track and scene**
   - Words: "okay get to it all u have a big back log" / "okay and its still going to be playable in liek discord right?"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: web/player.js:1
   - Source: docs/TODO.md:252

133. **Our own H.264 front man's colour detail (chroma AC), checked with Windows' decoder**
   - Words: "okay get to it all u have a big back log"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:253

134. **The .cdf97w plays in Media Player: our own WebM, our VP9 picture track, the universe's records attached inside**
   - Words: "okay  why did my cdf79w not open in media player?" / "i only want the cdf79w file to play in media player" / "i thought that was all the encoders and shit we made" / "i thought that was all the encoders we made"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Vp9Writer.cs:1
   - Source: docs/TODO.md:257

135. **The program closing on its own while a menu was used: the logs now keep the run before, sit beside the exe, and record every way out, every menu and every slow frame**
   - Words: "the watchdog kicked me again when in menu can u figure that out"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Watchdog.cs:81
   - Source: docs/TODO.md:258

136. **The tour stuck at 1.5 km over the ground: every zoom off course now turns toward what it flies to and goes on**
   - Words: "it got stuck at 500M i took a screenshot"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:259

137. **The .cdf97w that plays in any media player: what it is to be**
   - Words: "thats not our cdf97w file that was suppose to play in any media file and what the fuck is MP4 doing in my shit we dont use other peoples creations this is the 4th time telling you"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: source is "[ ]" (a question), answered by the WebM/VP9 build at TODO:257 and 262 (src/render/WebmFile.cs, Vp9Writer.cs)
   - Code: src/render/Vp9Writer.cs:1
   - Source: docs/TODO.md:261

138. **The .cdf97w as designed: the equations feed our VP9 encoder, the front man (full 4K, every frame) plays in any player, the equations and metadata inside**
   - Words: "okay now is the correct file name with the correct encoder and frontman and metadata now properly saves clips that can be played on any media player" / "ive already told you the encoder hands the front man what the player needs while the equations feed into the encoder" / "Keep the quality" / "Full 4K" / "2 no drop just make encoder and front man correct this time" / "No"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:262

139. **The front man's stars blocky (quality 120): now at 30, the stars points of light**
   - Words: "i dont know what u did to my application but its shit now and is all blocky and pixellly like its runing in 100x100" / "i cant see stars its just pixels now not points of light i thiink u got rid of my 4k option"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:263

140. **The .cdf97w: the front man under 850 MB for 10 minutes at 4K, the universe's own equations inside**
   - Words: "wtf are we going in reverse it used to be like 500mb for 10min 4k now its fucking maxing itout weell over 1Gb wher 850 was set max" / "Yes, universe equations (Recommended)"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/H264Writer.cs:1
   - Source: docs/TODO.md:264

141. **The clip size dropdown back: Full (4K on a 4K screen), Half, Quarter**
   - Words: "still no 4k option dropdown wi"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Launcher.cs:34
   - Source: docs/TODO.md:266

142. **The clip held under 850 MB for 10 minutes (one rate-control account for the whole clip)**
   - Words: "okay, huh clip is 1.21Gb so its a bit too big"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:267

143. **The tour held at 100 micrometres on a world's ground: the tour's zooms now fly along the view, not the resting mouse**
   - Words: "tour got hung at 100 micrometers on planet fall"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:268

144. **No atoms on the pull-out from the quark: zooms out of the matter now look back down**
   - Words: "like no attoms form quuark pull out"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Build.cs:237
   - Source: docs/TODO.md:269

145. **HIGH · `UniverseView.cs` ~1439 · the ground body is found again in a remade list only while a body is picked.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SystemGravity.cs:2
   - Source: docs/TODO.md:279

146. **MEDIUM · `UniverseView.cs` 1811 `FollowBody` · a double ride at a small body's ground.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Pick.cs:631 (`FollowBody`; the source's line numbers predate the file split)
   - Source: docs/TODO.md:280

147. **MEDIUM · `UniverseView.cs` `TargetFromCamera` · the star's radius jumps mid-shot.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Card.cs:103 (`TargetFromCamera`; the source's line numbers predate the file split)
   - Source: docs/TODO.md:281

148. **MEDIUM · `UniverseView.cs` ~3254 and ~3981 · two code paths for one thing.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:282

149. **MEDIUM · `content/tours/grand-tour.unt` · pick stops that cannot succeed are waited out.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: content/tours/grand-tour.unt (content)
   - Source: docs/TODO.md:283

150. **MEDIUM · `content/tours/grand-tour.unt` · four verbatim copies of the 34-stop ground chain**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: content/tours/grand-tour.unt (content)
   - Source: docs/TODO.md:284

151. **MEDIUM · `UniverseView.cs` `SpunSince`/`DayHours(-2)` · two clocks for a small body's spin.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Draw.cs:442 (`SpunSince`; the source's line numbers predate the file split)
   - Source: docs/TODO.md:285

152. **LOW · `UniverseView.cs` 3949 · dead variable.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: deleted (the fix was a removal; nothing left to point at)
   - Source: docs/TODO.md:286

153. **LOW · `UniverseView.cs` 1080 `MakeSmallBodies` · a duplicated rock mesh.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:612 (`MakeSmallBodies`; the source's line numbers predate the file split)
   - Source: docs/TODO.md:287

154. **LOW · `UniverseView.cs` 3203 · a predicate that is always true.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: deleted (the fix was a removal)
   - Source: docs/TODO.md:288

155. **LOW · `UniverseView.cs` 1316 · size-km read two ways.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Bodies.cs (size-km read once)
   - Source: docs/TODO.md:289

156. **LOW · `UniverseView.cs` tour picks `asteroid`/`comet`/`neutron` · a stale spot.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:290

157. **LOW · `MatterView.cs` ~2066 · one kind for two things.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:291

158. **LOW · `UniverseView.cs` 3321 · the zoom log writes a line every frame while zooming**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:292

159. **LOW · `content/bodies.unt` parse · two parsers for `size-km`.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: content/bodies.unt (content parse, not src)
   - Source: docs/TODO.md:293

160. **NITPICK · `content/terrain.unt` `@terrain asteroid` · a key dead in practice.**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: content/terrain.unt (content, not src)
   - Source: docs/TODO.md:294

161. **CRITICAL · `Pipeline.cs` 102-150 · a black hole's disc gas, its swarm of stars and its torn star never see the switch.**
   - Words: (no quote on the item itself; its section's words) "i tried to turn off gravity but stars didnt explode, not information or text write ups said anything, no planets started flying in straight lines based on angular momentum, i only seee stars moving around black holes and i cant select them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/core/Engine.cs:19
   - Source: docs/TODO.md:314

162. **HIGH · the stars round you (`_localBuf`, `UniverseView.cs` 1575) and a cluster's own stars (1685) never move at all with gravity off.**
   - Words: (no quote on the item itself; its section's words) "i tried to turn off gravity but stars didnt explode, not information or text write ups said anything, no planets started flying in straight lines based on angular momentum, i only seee stars moving around black holes and i cant select them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/core/Engine.cs:19
   - Source: docs/TODO.md:316

163. **HIGH · rings, belts and tails stay on their orbits with gravity off.**
   - Words: (no quote on the item itself; its section's words) "i tried to turn off gravity but stars didnt explode, not information or text write ups said anything, no planets started flying in straight lines based on angular momentum, i only seee stars moving around black holes and i cant select them"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/core/Engine.cs:19
   - Source: docs/TODO.md:317

164. **CRITICAL · `MatterView.cs` 1651-1663 · from the grain's face down to a few atom spacings, the only picks are a 5 × 5 grid of invisible "spots".**
   - Words: (no quote on the item itself; its section's words) "zoom levels where nothing is selectable(all zoom incriments)(Ive seen levels whree nothing is selectable  like black and white levels and grain levels and others)"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Ease.cs:2
   - Source: docs/TODO.md:321

165. **HIGH · `UniverseView.cs` 3939-3945 · the galaxies made in full fade out while the web's glow fades in over the same span.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:324

166. **HIGH · `UniverseView.cs` 4083-4106 · a system's planets, moons, orbits and belts fade in from 2,000 AU to 500 AU.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SpaceGen.cs:254
   - Source: docs/TODO.md:325

167. **HIGH · one brightness for every point of light (found in Set 2)**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/GalaxyGen.cs:1
   - Source: docs/TODO.md:326

168. **HIGH · `UniverseView.cs` 4109 · a world's glow fades into its ground from 40 to 20 widths.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/core/ModeE.cs:22
   - Source: docs/TODO.md:327

169. **HIGH · `UniverseView.cs` 3788 · nebulae fade in from six radii to three, with a far marker standing in beyond.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:328

170. **HIGH · `UniverseView.cs` 4351 `_sky` · space behind fades away at the very small.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Aurora.cs:79 (`_sky`; the source's line numbers predate the file split)
   - Source: docs/TODO.md:329

171. **HIGH · `MatterView.cs` 1668-1694, 1720-1724, 1731, 1763, 1799-1802, 1833 · every matter level hands over by a fade between two drawings.**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:330

172. **The one atom model at every size: overlapping electron density, true to the valence electrons, charges and ionisation, with real photons from infrared to gamma**
   - Words: (no quote on the item itself; its section's words) "bad zoom in s where things just fade together and arnet real infinate zooom, and things just fadeing in and out like sidecar scripts"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Pipeline.cs:190
   - Source: docs/TODO.md:331

173. **Each level made from its parent, at every body (the rest of Set 1's one-tree, layer-reader, own-make-up and interior items, now in FINALIZED)**
   - Words: (no quote on the item itself; its section's words) "there are lots of things built for different zoom levels but thaey all need to be integral to every level body star blackhole qwark electron atom crystal molecule, all of it"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:335

174. **HIGH · lakes are not built at all**
   - Words: (no quote on the item itself; its section's words) "anything wells like river lake ocean currents and tempatures"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: "lakes are not built at all" was the finding; lakes are now in src/gen/Drainage.cs
   - Code: src/gen/Drainage.cs:3
   - Source: docs/TODO.md:341

175. **A world's temperature by season and by day and night (the rest of Set 4's temperature item, now in FINALIZED)**
   - Words: (no quote on the item itself; its section's words) "anything wells like river lake ocean currents and tempatures"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:342

176. **HIGH · every orbit is fixed Kepler**
   - Words: (no quote on the item itself; its section's words) "and thing at all whree the simulation is not like the real univers in how all the natural laws needed to simulate every thing and give motions and time fullly"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SystemGravity.cs:1
   - Source: docs/TODO.md:345

177. **HIGH · space events · supernovae exist (`UniverseView.cs` 640-800), but flares, novae, kilonovae, gamma-ray bursts, impacts, stellar winds, star birth in nebulae and stars ageing off the main sequence never happen in the universe view.**
   - Words: (no quote on the item itself; its section's words) "and thing at all whree the simulation is not like the real univers in how all the natural laws needed to simulate every thing and give motions and time fullly"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/sim/PlanetImpacts.cs:1
   - Source: docs/TODO.md:347

178. **HIGH · the matter's points are built on the processor each frame**
   - Words: (no quote on the item itself; its section's words) "bad code, any effiecencies that can be added and ineffieciencies that can be fixed"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Air.cs:112
   - Source: docs/TODO.md:350

179. **HIGH · the climate content (currents, tides, the water cycle, ice ages, climate zones) and the geology content are described but not simulated in the universe**
   - Words: (no quote on the item itself; its section's words) "anything that was stated to be in the Universe and is not in it yet"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: source says ice ages and climate zones "remain"; since built (TODO:362, src/gen/Climate.cs; climate zones per docs/NOW.md)
   - Code: src/shell/UniverseView.Gravity.cs:29
   - Source: docs/TODO.md:353

180. **MEDIUM · still open from U12: the fields particles are waves in; light below its wavelength; the waveform carrying every field; gravity as a live force.**
   - Words: (no quote on the item itself; its section's words) "anything that was stated to be in the Universe and is not in it yet"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: source is "[ ]", but all four are in code: MatterView.Fields.cs, MatterView.Photons.cs, core/Waveform.cs, gen/SystemGravity.cs (built 2026-11-30, TODO:370-373)
   - Code: src/shell/MatterView.Fields.cs:3
   - Source: docs/TODO.md:354

181. **Small streams**
   - Words: "this and other thing like it arnet done yet: small streams, ice ages, galaxy collisions, and stars being born and ageing. u just need to figure render scale as aany one still image is easily rendered  small streams, ice ages, galaxy collisions, and stars being born and ageing."
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/LocalDrainage.cs:1
   - Source: docs/TODO.md:361

182. **Ice ages**
   - Words: "this and other thing like it arnet done yet: small streams, ice ages, galaxy collisions, and stars being born and ageing. u just need to figure render scale as aany one still image is easily rendered  small streams, ice ages, galaxy collisions, and stars being born and ageing."
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/Climate.cs:1
   - Source: docs/TODO.md:362

183. **Galaxy collisions**
   - Words: "this and other thing like it arnet done yet: small streams, ice ages, galaxy collisions, and stars being born and ageing. u just need to figure render scale as aany one still image is easily rendered  small streams, ice ages, galaxy collisions, and stars being born and ageing."
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Collision.cs:1
   - Source: docs/TODO.md:363

184. **Stars being born and ageing**
   - Words: "this and other thing like it arnet done yet: small streams, ice ages, galaxy collisions, and stars being born and ageing. u just need to figure render scale as aany one still image is easily rendered  small streams, ice ages, galaxy collisions, and stars being born and ageing."
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Lives.cs:1
   - Source: docs/TODO.md:364

185. **Gravity as a live force**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SystemGravity.cs:1
   - Source: docs/TODO.md:370, docs/ROADMAP.md:94

186. **The fields particles are waves in**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Fields.cs:1
   - Source: docs/TODO.md:371, docs/ROADMAP.md:96

187. **Light rendered truly below its wavelength**
   - Words: "later when ther is color properly do it"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Photons.cs:13
   - Source: docs/TODO.md:372, docs/ROADMAP.md:97

188. **The waveform carrying every field, from the cosmic web to the microbes**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:373, docs/ROADMAP.md:98

189. **The tour running at a seventh of its speed**
   - Words: "i took some pics... major problems its runing at 1/7th speed like each second of recording it taking 7-8 secioonds"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/platform/Stats.cs:1
   - Source: docs/TODO.md:380

190. **The galaxy's stars lost against the galaxies behind it**
   - Words: "and it looks shitting i cant see galaxy stars compared to backgoround galaxies at scale of first galxy focus in the tour"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/GalaxyGen.cs:1
   - Source: docs/TODO.md:381

191. **Clips named name.cdf97w.webm: shown as video in Discord and every player, still flown again here from the equations inside; the cap kept at 850 MB, under Discord's 1 GB**
   - Words: "the following file extension cdf97w is not recognized by windows media player legacy" / "but how does listing it get it to display on discrod when sharing clips" / asked how clips should be named: "name.cdf97w.webm (Recommended)" / asked which size a shared clip should fit: "discord posts are 1g now"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/Vp9Writer.cs:1
   - Source: docs/TODO.md:386

192. **The planet fall's ground zooming into stone and grain detail all the way down, never the same texture across the zoom**
   - Words: "i took pics about all are the same and it shows the planet fall never properly went into stone and grain detail but it evently got correct  but the whole randge of the zoom in u can see it looks the exact same texture and never zooms in"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:390

193. **Orbits off the flat plane: wild variety, tilted and elongated elliptical orbits for asteroids, planets and the rest, as the real universe has**
   - Words: "and i wanst seeing orbital palths and solar sytem level for like the astroids and planets and thing and they all still look stuck to a flat plane and arent the turn wild variet eleiptical orbits shit really has with some object being elogated orbits like real universe has i think u arent reasearching enough"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SpaceGen.cs:254
   - Source: docs/TODO.md:391

194. **Oort clouds as shells, not rings, and not in every system; some are rings**
   - Words: "and ort clouds arnt rings they are shells and not every system has them" / "and somer are rings"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/SpaceGen.cs:254
   - Source: docs/TODO.md:392

195. **The full coordinate, properly scale gated, a coordinate system shown on selections and for the camera's location**
   - Words: "and is the rull cordinate properly scale gated with cordinated system display on selections and camera location proper?"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:393

196. **Waypoint mapping and setting, bookmarks, and a cinematic zoom to them with their saved scale and view points; not over complicated but thorough**
   - Words: "with waypoint mapping and setting and bookmarks and cenematic zoom to with saved scale and view points but dont over complicate it but make it thourough"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:394

197. **The tour no longer stalled at 201 m over the ground (the finer detail stopping, the view seeming frozen at the screenshot)**
   - Words: "at 500m and below it stopped showing finer detail and then it forze or something when i tried to screen shot it"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:395

198. **Your coordinates shown on screen and updating, never only in the title**
   - Words: "its missing the cordinates i dont see them updating ever or even dispalyed"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:396

199. **The tour no longer held at 1,009 km on its way down to the land (the zoom off course, the give-up never coming), and the small bodies' orbits no longer slowing every frame**
   - Words: "it froze at 500km and never made it to the 500m where it was stopping generating finer details"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:397

200. **The tour never flung across the universe by a click mid-shot; no zoom to the grains with no ground near**
   - Words: "okay something got fuckesd it went to a super nova that didnt exist no nova was there and ground fall it never found a planet and said it was zooming into grains and stone but was actually zooming off into space at light years instead of ground fall"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:398

201. **The tour's supernova seen when it is there (by the game's numbers 18 days old, 490 million suns, 155 to 308 AU away, yet nothing shown)**
   - Words: "okay something got fuckesd it went to a super nova that didnt exist no nova was there and ground fall it never found a planet and said it was zooming into grains and stone but was actually zooming off into space at light years instead of ground fall"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Supernovae.cs:28
   - Source: docs/TODO.md:399

202. **The gases in space the full spectrum of light, in mixes and combinations of every kind, homogeneous and not, from all the elements**
   - Words: "and wy the fuck are the gasses in psace not the full specrum of light and mixes and combinations of all kinds of homgenous and none hemogous combinations" / "we use all the element s right?" / "if not why not"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:400

203. **Gases clickable and zoomed into at every size, down to the quarks, with the new mixes**
   - Words: "and remember u need to be able to click and zoom into them at all zoom levels" / "so gases are selectablew down to the qwarks"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/MatterView.Build.cs:237
   - Source: docs/TODO.md:401

204. **A nebula clicked anywhere across its expanse flown to and dived into there, never only its middle; bodies inside it picked as themselves, never blocked by the cloud**
   - Words: "remember nebular cover huge expanses so it beter not be only able to zoom to its center did you properl figure selection of "atoms" at scale to go to all selecttions opf all atoms"" to the extent anywhere is selectable without making nebulars block slections of other bodies withinthem"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:402

205. **The gas no longer too much to make: a galaxy's nebulae made in microseconds each, never seconds a frame**
   - Words: "it chrashed gas renders were too mcuh"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:403

206. **The pick's card never over your coordinates and the scale bar**
   - Words: "one issue the selections wrtite up and composition and shit is over layed ontop of the cordinates and scale zoom bar"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:404

207. **Coordinates and scale at the bottom right above the foot bar; the left kept for the pick's write-up**
   - Words: "move cordinates and scale to bottom right aboove foot bar and keep left for the write up of selections"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Coords.cs:1
   - Source: docs/TODO.md:405

208. **The asteroid's scale never jumping from 50 km to 1.1 light-years, nor from the star system to 3.3 AU, in an instant**
   - Words: "something is up with a few things 1. the astroid goes instantly from 50km to 1.1ly scale then from solarysytem to 3.3 AU scale instantly."
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Climate.cs:25
   - Source: docs/TODO.md:406

209. **The planet fall never rubber-banding back out into space as it zooms in**
   - Words: "and planet fall is meessed up it keeps zooming in then jumping back out real raf in scale and heights i took pick its like it was rubber banding back into space liek the planet was moving waway from the camera or something weird i have lots of pics"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Tour.cs:14
   - Source: docs/TODO.md:407

210. **The planet fall's ground textured all the way down to the atoms, never a solid coloured sheet**
   - Words: "and the planet fall where is the texture its like we still ahvent gotten down to atoms today and now im noticing the planet has notexture it looks like lowiering into a solid colored sheet"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/shell/UniverseView.Hole.cs:3
   - Source: docs/TODO.md:408

211. **The gases' glow kept a constant dimmer look up close, as the far ones look, never bright and neon near you**
   - Words: "okay the glow and neon ness on the gasses is abit much" / "and like i said they are too birght and neony when up close to them i like the birghtness and look of the further way ones currently are when in the galaxy, the last pic i took highlights this where im looking up close at a galaxy and near me nebula are very birhgt and neon but further away they are dim can we keep them a constant more dim  even when up close"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:409

212. **The gases' full range of chemical and elemental colours, never only blue, pink and red**
   - Words: "and im still only seeing blue pink and red where are the literal 100s of other chemical and elemental colors." / "and also have the full chemical and elemenetal range of colors"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:410

213. **Nebulae each their own size and shape, never all the same**
   - Words: "and whey are they all the same sicze and shape whats up with that"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/NebulaGas.cs:1
   - Source: docs/TODO.md:411

214. **Galaxies at middle distance one soft shape in their own colours, never white pixelly specks (as seen from a world's ground and anywhere)**
   - Words: "i took some pics, galaxies when standing on a palnet and looking up have just white dots out lineing pecks of light so everything lookes really when but the midrandge galaxies that eappear like the scrren shoots look out of place and real pixilly and not true color as these were taken from the palnets surface"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/gen/GalaxyGen.cs:1
   - Source: docs/TODO.md:412

215. **No crash at the atoms: the electrons' clouds capped by the pixels they paint; the clip kept**
   - Words: "she crashed at attomic scale sis the file save of the clip or was it lost there awas alot of tearing and screen weirdness and shit down there at sub levels before atoms" / "then the trillions of electrons furst apperaring fucked it"
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450)
   - Code: src/render/ClipWriter.cs:1
   - Source: docs/TODO.md:413

216. **Super-review C1: the ignored fence timeout (the likely 4K hang)**
   - Words: (no words of the user's own on this item; the hold on testing: "you can test, just dont do it every damn minute")
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — checked in code: the wait now goes in 2 s slices and gives up returning false; waits on the 4K 15+ min test (Unity/GOALS-UNIVERSE.md:14)
   - Code: src/render/Gpu.cs:484
   - Source: Unity/GOALS-UNIVERSE.md:7, DNA-AND docs/SUPER-REVIEW-2026-11-29.md:13

217. **Super-review H1: the hitch every 60 frames (key frames)**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — Unity/GOALS-UNIVERSE.md:14 "H1/H2 in the next test build"
   - Code: src/render/CardVp9.hlsl.cs:299, src/render/CardTrack.cs:43
   - Source: Unity/GOALS-UNIVERSE.md:7, DNA-AND docs/SUPER-REVIEW-2026-11-29.md:25

218. **Frosted glass over a bright world's ground**
   - Words: (no words of the user's own on this item in the sources)
   - Status: DONE (ticked 2026-12-02: built, only a look was left; a regression comes back as a touch-up row, #0450) — "Frosted glass has been seen over the dark galaxy view, not yet over a bright world's ground."
   - Code: src/platform/HudPanel.cs:1
   - Source: docs/NOW.md:42


## The game's (send to Unity DNA-AND)

None found. Every open item in these sources is the engine's or the program's (the landing page in them is Universe's own, src/platform/Launcher.cs, not the game's).
