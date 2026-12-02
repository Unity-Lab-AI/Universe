# The conversion equation, C1 researched again (2026-12-02)

The user, on #0438 Q8: "Research it again" (C1 with fresh research). The source item, TODO:231: "the H.264 is the probelm we only need the waveforms and the metadata and the conversion equation still needs more hypothestsiing and research and devising and invention".

This page holds the fresh research. No code has been written for it. It lives in Universe only, because `reference/univsmatics/FRONTMAN-RESEARCH.md` comes over from DNA-AND by the sync; section 8 there is the earlier work, and this page is meant to be folded into it.

## Why C1 can be looked at again

C1 was rejected on 2026-11-08 because it leaned on someone else's software: the plan was to check it with OpenJPEG, and to rely on JPEG 2000's own decoders. The creator's rule: "WE DO NOT USE OTHER PEOPLES CODE SCRIPS FILES SOFTWARE CREATIONS".

Since then, the front man has set a pattern the rule allows (FRONTMAN-RESEARCH.md section 12). Our own H.264, VP9 and AV1 writers are written line by line from the published specifications, and the decoder is whatever player the viewer already has. Nothing of anyone else's is in the program or in its build.

C1 fits that same pattern. **Our own JPEG 2000 writer, written from the published specification** (ITU-T T.800, the same text as ISO/IEC 15444-1), with no outside library, no outside tool for checks, and the viewer's own player doing the decoding.

## What maps one to one

| Ours (`.cdf97w`) | JPEG 2000 Part 1, lossy path | Fit |
|---|---|---|
| CDF 9/7 wavelet by lifting | The irreversible 9/7 transform | The same filter |
| Luma and two chroma planes | The irreversible colour transform (ICT) | The same split |
| A dead-zone quantiser, one step per level | A dead-zone scalar quantiser, one step per subband | Ours is a special case: every subband of a level gets that level's step |
| Levels (6 at most) | Decomposition levels (up to 32) | Fits |

The steps are the one catch. JPEG 2000 stores each subband's step in the QCD marker as a 5-bit exponent ε and an 11-bit mantissa μ, so the step is Δ = 2^(R−ε) · (1 + μ/2^11), where R is the subband's nominal dynamic range. Our steps are free real numbers.

So for every term to carry over unchanged, our steps have to be chosen from that grid. The `.cdf97w`'s own steps would then be rounded to the nearest JPEG 2000 step, a change of at most about 1 part in 4096 of a step. That is below what any frame shows, but it is still a change to the format, so it needs measuring with our own code first.

## What does not map

- **Reconstruction.** JPEG 2000 leaves the dequantised value inside the dead-zone interval up to the decoder (r in [0, 1), commonly 0.5). Players will therefore differ from one another by up to half a step. Our own player picks its r, so for the picture to come out the same everywhere, our r should be 0.5 too.
- **Packing.** JPEG 2000 codes each code-block (64 × 64 at most) bit plane by bit plane. Each plane takes three passes (significance propagation, magnitude refinement, cleanup), and a context-adaptive arithmetic coder (the MQ coder, 19 contexts) packs the result. Tier 2 then groups the code-blocks into packets. Our range coder and its odds are a different packing, so C1 means writing tier 1 and tier 2 ourselves. That is the bulk of the work.
- **Motion (C4).** Part 1 and Motion JPEG 2000 (`.mj2`) store every frame whole. There are no change frames. A C1 clip is therefore larger than the `.cdf97w` by roughly the ratio of our key-frame bytes to our change-frame bytes. That ratio has to be measured with our own code.
- **Where it plays.** Motion JPEG 2000 plays in VLC, MPV and anything built on ffmpeg. It does not play in browsers, Windows' own players or Discord's inline player. So C1 cannot replace the VP9 front man, which plays everywhere. It would be a second, exact front man: the waveforms themselves, in fewer players.

## Options

- **C1a, our own JPEG 2000 Part 1 writer** (`.j2k` frames inside `.mj2`), as above.
- **C1b, the high-throughput block coder** (HTJ2K, ITU-T T.814, JPEG 2000 Part 15). The same wavelet and quantiser with a much simpler and faster block coder. Fewer players read it today, so it is a later option.
- **No C1.** Keep the VP9 front man as the picture any player shows, with the waveforms inside it for our own player (the `.cdf97w` as built), and the web player (C3) for browsers.

## The experiments, own code only

1. **R1.** Write one frame's quantised terms, with the steps on JPEG 2000's grid, as a `.j2k` codestream. Use one tile, one quality layer, LRCP order, and the SIZ, COD, QCD, SOT, SOD and EOC markers. The tier-1 and tier-2 coders are ours, from T.800.
2. **R2.** Write our own reader for that codestream (the inverse of R1), and check it gives back exactly the terms of the `.cdf97w` frame. This is the exactness check, done with our own code only.
3. **R3.** The user opens the frame in their own player (VLC or MPV). This needs a run and is the user's. It is the same test the VP9 front man had.
4. **R4.** The Motion JPEG 2000 boxes for a whole clip.
5. **R5.** Measure the bytes against the VP9 front man and against the `.cdf97w`, with our own code.

## The decision this leaves for the user

| Option | What happens | Recommendation |
|---|---|---|
| **R1 + R2 now** | Our own JPEG 2000 writer and reader for one frame, checked bit for bit with our own code, before anything goes into the program | Recommended. It settles whether the steps' grid and the packing cost anything, and adds nothing anyone else made |
| **Stop here** | Keep the VP9 front man and the web player | — |
| **C1b first** | The high-throughput coder in place of Part 1 | — |

## R1 and R2, done (2026-12-02)

Built: `src/render/J2kCodestream.cs`, our own JPEG 2000 Part 1 writer and reader, from T.800 only. It has the MQ coder with its 47 states and 19 contexts, the three coding passes with the run mode, and the packet headers with tag trees, the passes' code words and the lengths. The markers are SOC, SIZ, COD, QCD, QCC, SOT, SOD and EOC. It writes one tile and one layer, in LRCP order, with 64 × 64 code-blocks.

The check was run with our own code only, in a probe compiled outside the build. It took check run 1's shot 157, made the colour split on DC-shifted samples (T.800 G.2), ran our CDF 9/7 over 6 levels, and quantised with our steps moved onto JPEG 2000's grid. Then it wrote the codestream and read it back:

| Picture | Terms | Differ after reading back | Steps moved onto the grid | .j2k | Our own packing of the same terms |
|---|---|---|---|---|---|
| 960 × 529 (padded 960 × 576) | 1,658,880 | 0 | at most 0.02% of a step | 373,964 bytes | 378,111 bytes |
| 3818 × 2104 (padded 3840 × 2112) | 24,330,240 | 0 | at most 0.02% of a step | 4,553,421 bytes | 4,672,985 bytes |

What this shows:
- **The steps:** the grid costs nothing that can be seen. The largest move is 1 part in 5,000 of a step.
- **The packing:** JPEG 2000's own packing came out about 1% smaller than ours on the same terms, so taking it costs nothing either.
- **The layout:** our steps are one per subband (checked: every subband's weight is the same across it), which is what QCD and QCC carry.
- **Speed:** 6.5 s to write the 4K frame on one thread. A clip would need it spread over the cores.

R3 is the user's: open `docs/c1-r1-frame.j2k` (the 960-wide frame) in their own picture viewer or player, one that reads JPEG 2000 codestreams. If it shows check run 1's sand, then the transform's normalisation, the subbands' order and the colour split are what players expect. R4 (Motion JPEG 2000's boxes for a clip) and R5 (the bytes against the VP9 front man) come after.
