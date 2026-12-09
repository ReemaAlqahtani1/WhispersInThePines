# Phase 3 — Final Build & Presentation

**Project:** Whispers In The Pines
**Team:** Nada, Reema, Zahraa
**Scene:** `WhispersForest` (single-scene vertical slice)
**Engine:** Unity 6000.3.27f1 (Unity 6.3 LTS), Universal Render Pipeline
**Release:** [v1.0.1](https://github.com/ReemaAlqahtani1/WhispersInThePines/releases/tag/v1.0.1) (final). v1.0.0 is kept as the first release candidate.

---

## 1. Final Build Summary

### Release candidate

| | |
|---|---|
| Build | [WhispersInThePines-macOS.zip](https://github.com/ReemaAlqahtani1/WhispersInThePines/releases/tag/v1.0.1) (Universal: Apple silicon + Intel) |
| Version | 1.0.1, tag `v1.0.1` on `main` (v1.0.0 = first release candidate) |
| Declared hardware | MacBook Pro, Apple M2 Pro, 16 GB RAM, macOS 27.2 |
| Target framerate | 60 FPS. Measured 60–150 FPS in Editor Play Mode across all areas (Section 4) |
| Build type | Release (Development Build off), Mono scripting backend, Metal, Linear colour space |

### How to run

1. Download and unzip `WhispersInThePines-macOS.zip`.
2. Right-click `WhispersInThePines.app` → **Open** → **Open**.
3. If macOS reports the app as damaged, run `xattr -cr /path/to/WhispersInThePines.app` once.

Steps for building from source are in the [README](../../README.md#build-it-yourself).

### Controls

| Action | Key |
|---|---|
| Move | W A S D / Arrow keys |
| Run | Left Shift / Right Shift |
| Interact / inspect | E |
| Back / skip | S |
| Flashlight | F |
| Journal | J |
| Pause menu | Esc |
| Start / skip intro | Space |

### Final playable experience

The player is an outsider detective who arrives at a forest diner at night, in the rain. The loop runs from start to finish without any developer intervention:

1. **Start screen → intro video.** The intro can be skipped. The HUD stays hidden while the video plays, apart from the skip prompt.
2. **E1, phone:** Open the abandoned car, take the phone, and watch the recording. It points to a rock by the lake.
3. **E2, lakeshore note:** The note points to the cabin. Reading it triggers a short camera fly-through along the trail to the cabin.
4. **E3, cassette:** The cabin tape plays and wakes the enemy.
5. **Escape:** The enemy reveals itself in the cabin, stalks the player, then chases them back through the forest.
6. **Win:** With all three clues, reaching Nora's car (the escape zone at the diner) triggers the ending.
   **Lose:** If the enemy catches the player, the Game Over screen appears and the player can retry from the cabin checkpoint.

---

## 2. Visual Production Pass

| Area | Decision | Why |
|---|---|---|
| **Lighting** | Dark night scene with low ambient light and very few real-time lights. The cabin window glows at all times; the phone screen is lit because it is a screen. | Two reasons: an overall horror atmosphere, and **performance**, since fewer real-time lights and a dark, fogged scene keep lighting and rendering cost low (see Section 4). |
| **Flashlight** | Optional player-held spot light on **F**. The scene stays playable without it. Its base material was darkened after testing. | Gives the player control over what they see, which adds tension. The earlier material showed as a bright, odd-coloured disc under fog; the darker one keeps the beam without the artefact. |
| **Fog** | Global scene fog (RenderSettings). During the cabin camera shot it is thinned to 35% and then restored. | Fog creates the Twin Peaks-inspired mood and hides distance pop-in. Thinning it for the shot keeps the cabin readable. |
| **Materials / shaders** | URP Lit for the environment, URP Unlit for the glowing phone screen, terrain via URP Terrain/Lit. | The phone screen must read as self-lit in the dark. **Build fix:** `Shader.Find("Universal Render Pipeline/Unlit")` can be stripped from a standalone build, so the script falls back to `Sprites/Default`, which is always included. It also sets either `_BaseColor` or `_Color`, whichever the shader has. |
| **Weather VFX** | Rain loop, randomized lightning flashes with thunder, and rain muffled inside the cabin. | Adds tension and covers the forest's silence. Muffling indoors tells the player they are sheltered. |
| **Camera** | Third-person follow camera with collision against walls and rocks. Inspection close-ups for the car and phone. A scripted **cabin fly-through** follows the NavMesh path from the player to the cabin, rides above the terrain (Raycast + `Terrain.SampleHeight`, 2 m minimum clearance), and stops 14 m before the cabin. | The fly-through replaced on-screen instructions. It shows the route to the next clue without treating the player as unable to explore. |
| **Animation** | Investigator locomotion (walk/run) and enemy animations. Animator damping no longer breaks while paused (see Bug log B07). | Consistent poses during pause and menus. |
| **Post-processing** | One global URP Volume (`PostProcess`, profile `MoodProfile`): **ACES tonemapping**; **Bloom** (threshold 2, intensity 0.3, warm tint) so only bright sources such as the phone screen and the cabin window bloom; **White Balance** temperature −15 for a cold night tone; **Shadows/Midtones/Highlights** with slightly darker shadows (0.97) and brighter highlights (1.15); **Lift/Gamma/Gain** with a small gain lift (1.09); **Color Adjustments** saturation +20; **Vignette** (black, intensity 0.35); **Film Grain** (intensity 0.3); subtle **Chromatic Aberration** (0.027). | Gives a cinematic, slightly filmic 90s TV look that matches the Twin Peaks-inspired direction. The high bloom threshold keeps the effect on light sources instead of washing out the dark scene. The cold white balance and darker shadows support the night mood, and the saturation and highlight boost keep the scene from turning grey under fog. Vignette and grain focus the eye on the centre of the frame and hide banding in the dark gradients. |
| **UI look** | A shared IMGUI style (`HudStyle`) used by the start screen, pause, settings, controls, journal and prompts: dark translucent cards, spaced gold title with a subtle flicker. | One consistent theme across every menu. |

**In-game screenshots (v1.0.1 build)**

**Start screen:** spaced gold title over the rainy diner, with the shared menu style.
![Start screen](images/game_start.png)

**E1, the phone in the car:** inspection camera; the self-lit phone screen reads clearly in the dark interior.
![Phone in the car](images/game_phone.png)

**Cabin camera fly-through after the note (E2):** fog thinned for the shot; the cabin window glows on the horizon.
![Cabin fly-through](images/game_cabin_shot.png)

**Final chase:** the enemy follows the player back to the diner; the objective tells the player to reach Nora's car.
![Enemy chase](images/game_chase.png)

**Pause menu:** same visual style as the start screen and HUD.
![Pause menu](images/game_menu.png)

**Post-processing profile (`MoodProfile`)**

![MoodProfile: tonemapping and bloom](images/postprocess_1.png)
![MoodProfile: lift/gamma/gain, curves, vignette](images/postprocess_2.png)
![MoodProfile: shadows/midtones/highlights, color adjustments, film grain](images/postprocess_3.png)
![MoodProfile: color adjustments, film grain, white balance](images/postprocess_4.png)

---

## 3. Audio Production Pass

### Mix

All sources route through an **Audio Mixer** with separate **Music** and **SFX** groups. Players can adjust both in the Settings menu, and can switch rain off. Pausing the game also pauses the AudioListener.

### Event-driven SFX

| Event | Sound |
|---|---|
| Car door open / close | Separate open and close clips |
| Phone in car | Vibration / notification cue that stops when the phone is taken |
| Phone recording / intro | Video audio track |
| Cassette | Voice recording with timed subtitles |
| Enemy reveal | Stinger |
| Footsteps | Investigator footsteps (volume lowered to about 0.2 after playtesting so they sit under the rain) |
| Weather | Rain loop, randomized thunder after lightning |

### Music integration (`MusicManager`)

Music follows the game state instead of looping one track:

| Mood | Track | When |
|---|---|---|
| Title | *Sirens in Darkness* | Start screen |
| Explore | *Velvet Sax* (synth version) | Free roaming |
| Chase | *Distant Screams* – Threat | Enemy chase |
| Ending | *Velvet Sax* (solo) | Win screen |
| Silent | — | During the intro, the phone recording and the cassette, so the voices are clear |

The enemy stinger plays once on reveal. Tracks fade in and out (about 2 seconds) when the mood changes, and the chase track gets louder in the final stretch.

### Spatial / 3D audio

- **3D (spatialBlend = 1):** The phone notification in the car uses linear rolloff with a 6 m maximum distance. The player hears it only near the car, so it works as a cue to locate the phone.
- **2D (spatialBlend = 0):** Music, rain and video/voice recordings stay at the same volume everywhere, so narration stays intelligible.

---

## 4. Performance & Optimization Report

### Method

Profiled in **Play Mode in the Unity Editor** on the declared hardware, using the Unity Profiler (CPU Usage, target frame time 60 FPS) and the Game view **Stats** panel. Each location was sampled for about 10 seconds, then paused for capture. Editor numbers include Editor overhead (`EditorLoop` was 22–34% of the frame), so the standalone build runs at the same speed or faster.

### Metrics

| Location | Avg FPS | CPU frame time | Batches / SetPass | Notes |
|---|---|---|---|---|
| Diner / car | 92 FPS (10.8 ms) | 10.8 ms main / 3.8 ms render | 1,108 batches (547 saved by batching) / 109 SetPass | 2.4 M tris, 294 shadow casters, 1461×822 Game view |
| Forest trail | 60 FPS (16.8 ms) | 16.8 ms main / 4.9 ms render | 1,716 batches (1,115 saved by batching) / 119 SetPass | 3.5 M tris, 666 shadow casters (heaviest area: dense trees and vegetation) |
| Forest trail (after terrain fix P6) | 61–88 FPS (16.3–11.3 ms) | 16.3 ms main / 5.1 ms render | 1,917 batches / 123 SetPass | 3.4 M tris, 764 shadow casters |
| Chase (forest, toward the diner) | 150 FPS (6.6 ms) | 6.6 ms main / 4.5 ms render | 2,315 batches (270 saved by batching) / 109 SetPass | 4.1 M tris, 919 shadow casters (long view across the map) |

#### Profiling screenshots

**Diner / car, 92 FPS**
![Profiler at the diner](images/profiler_diner.png)

**Forest trail, 60 FPS (before the terrain changes)**
![Profiler in the forest](images/profiler_forest.png)

**Forest trail, 61 FPS (after the terrain changes, P6)**
![Profiler in the forest after terrain changes](images/profiler_forest_after_terrain.png)

**Chase, 150 FPS**
![Profiler during the chase](images/profiler_chase.png)

**Where the frame time goes (Profiler Highlights, P7)**
![Systems impact in frame](images/profiler_systems_impact.png)

**Shadow settings in the URP asset (P5a)**
![URP shadow settings](images/shadow_settings.png)

**Terrain settings after the change (P6)**
![Terrain settings](images/terrain_settings_after.png)

### Bottlenecks and fixes

| # | Problem found | Fix applied | Result |
|---|---|---|---|
| P0 | (Before Phase 3) 12 point lights cast shadows, creating 66 shadow maps and overflowing the 2048 shadow atlas | **No Shadows** on the 12 small/distant point lights; URP shadow distance **50 → 40 m**; shadow cascades **4 → 2**; LOD Group bias **2 → 1**; terrain pixel error **2 → 4**; reduced terrain detail distance | Shadow casters dropped from about **1,067 to 250** at the diner; the "reduced additional punctual light shadows" warning disappeared |
| P1 | The enemy NavMesh covered only a 170 × 40 × 60 m volume around the cabin. Off-mesh, the enemy could not path to the player, so chase catch-up never fired. | Rebaked the NavMeshSurface over the whole map (Collect Objects = All, Use Geometry = Physics Colliders). | The enemy can reach the player anywhere. The NavMesh data is 24 MB. |
| P2 | The enemy fell too far behind in long chases, or got stuck behind rocks. | Rubber-band speed (7 → 7.5 m/s when more than 12 m away). Repositioning to a NavMesh point that has a **complete path** to the player (`NavMesh.CalculatePath` = `PathComplete`, path length ≤ 2.5× straight distance). Recovery if the enemy ends up off the NavMesh. | No stuck states seen in the final playtest. |
| P3 | `Shader.Find` targets can be stripped from builds. | Fallback to an always-included shader (see Section 2). | Phone glow renders correctly in the standalone build. |
| P4 | The first standalone build compiled every shader variant (Terrain/Lit: 384 variants per pass). | URP shader prefiltering was updated from the build; later builds reuse the shader cache. | First release build: about 40 minutes (00:17 to 00:58). The v1.0.1 rebuild took **24 seconds** with the shader cache. |
| P5 | Lighting cost in a large outdoor scene | Kept the scene dark, with very few real-time lights, and used fog to limit visible distance (a design choice that also supports the horror mood) | Rendering took about 2.4 ms per frame in the forest (P7) |
| P5a | Shadow rendering cost in a large outdoor scene | Kept from P0: shadow max distance **40 m** with **2 cascades** (split at 10 m); main-light shadow map 2048. Distant trees are fogged and dark, so their shadows are not visible anyway. | Shadow cost limited to the area around the player |
| P6 | Forest was the slowest area (60 FPS, 3.5 M triangles). Suspected terrain rendering cost. | On all four terrain tiles: **Pixel Error 4 → 8** (fewer terrain triangles at distance), **Base Map Distance 2000 → 250 m** (distant terrain uses the low-cost base map; it is hidden by fog anyway), **terrain Cast Shadows Two Sided → On**. | Small gain only: 60 → 61 FPS, 3.5 M → 3.4 M triangles. This showed the terrain was **not** the main bottleneck. |
| P7 | Finding where the frame time actually goes | Profiler **Highlights** view on a forest frame: main thread 100% active; game systems took only about **6.5 ms** (Others 2.9 ms, Rendering 2.4 ms, Scripts 1.1 ms). The rest of the 11–16 ms frame was Editor overhead (`EditorLoop` 25–34%). | The game itself fits well within the 16.7 ms budget for 60 FPS. The standalone build, without Editor overhead, has more headroom. Remaining short spikes (red markers in the CPU graph) are listed under Known issues. |
| P8 | The standalone build felt noticeably slower than Play Mode. Cause: on a Retina MacBook the build rendered at the full native resolution (about 3456×2234, roughly 6× the pixels of the 1461×822 Game view), and every pixel also goes through the post-processing stack. | Player Settings → Resolution and Presentation → **Mac Retina Support off**, so the game renders at the standard (non-Retina) resolution. | Smooth play in the v1.0.1 build on the declared hardware. In a dark, fogged scene the lower resolution is hard to notice. |

---

## 5. Bug Triage & Stability Log

Full team bug log (all phases): [Bug Log sheet](https://docs.google.com/spreadsheets/d/1782D5VOi_chcTGFv9IJjTQpZva2vmStMIEdl4A_yPho/edit?usp=sharing).

Severity: **High** = blocks progress, crashes or breaks performance · **Medium** = breaks a feature or immersion · **Low** = minor or cosmetic

| ID | Sev | Issue | Resolution | Status |
|---|---|---|---|---|
| B01 | High | Enemy could not reach the player outside the cabin area (NavMesh too small) | Full-map rebake (P1) | Fixed |
| B02 | High | Build scene list contained only `SampleScene` | Scene list set to `WhispersForest` only | Fixed |
| B03 | Medium | Pressing Space on the start screen also skipped the intro, so the HUD showed during the video and its audio played with no image | Skip accepted only 0.5 s after the video begins | Fixed |
| B04 | Medium | Music played over the phone recording and the cassette voice | `MusicManager` goes silent during recordings | Fixed |
| B05 | Medium | Car door passed through the player | Player is moved out of the door's swing radius over 0.3 s | Fixed |
| B06 | Medium | Cabin camera shot clipped into the ground, was blocked by a rock, and the cabin was too dark | Ground-following camera, view point, shot light and fog thinning | Fixed |
| B07 | Medium | Character froze in a raised-arms pose while paused (`Time.timeScale = 0` broke animator damping) | Controller returns early when `timeScale ≤ 0` | Fixed |
| B08 | Medium | Phone glow shader could be stripped in the build | Shader fallback (P3) | Fixed |
| B09 | Low | Footsteps were inaudible under the rain | SFX volume rebalanced, footsteps at about 0.2 | Fixed |
| B10 | Low | Flashlight showed an odd-coloured disc under fog | Darker flashlight base material | Fixed |
| B11 | Low | Too many on-screen instructions | Prompts reduced to context-only (E / S / J / F / Esc), locked clues show no prompt | Fixed |
| B12 | High | Phase 2: Unity stalled at *Compiling Scripts*; iCloud made project files unavailable | Project moved out of iCloud-managed folders | Fixed |
| B13 | Medium | Phase 2: retry did nothing before the first checkpoint | Resolved by flow design: the enemy only activates after the cassette, and the cabin-exit checkpoint is saved before the chase, so the player cannot be caught without a checkpoint. If the player opens checkpoint restart from the pause menu before one exists, a short "no checkpoint yet" card is shown instead of a silent failure. | Fixed |
| B14 | Medium | Player could walk through the car body (no collider), found in the release-build playtest | Non-convex Mesh Collider added to the car body (`sedan-unibody`); doors are separate meshes, so they still open | Fixed in v1.0.1 |
| B15 | High | Release build stuttered on a Retina display | Retina rendering disabled (P8) | Fixed in v1.0.1 |

### Known issues (carry-over)

- Evidence is held in memory; progress is not saved across sessions.
- **Occasional frame-time spikes** (Low): short single-frame spikes were visible in the CPU graph in the Editor, mostly in the forest. Average frame rate stays above 60 FPS (Section 4).
- The release targets macOS only (the declared hardware). A Windows build is possible from the same project but was not shipped, because it could not be tested on Windows hardware before submission.

---

## 6. Final Presentation Package

### Live demo plan (about 5 minutes, played live from the v1.0.1 build)

1. **Start screen and intro** (skip after a few seconds): show the title, music and skip prompt.
2. **Car and phone (E1):** door, inspection camera, phone glow, recording; music goes silent.
3. **Lake note (E2):** cabin camera fly-through.
4. **Cassette (E3):** enemy reveal, stinger, chase music.
5. **Chase and escape:** run back to Nora's car → ending.
6. **Pause menu:** settings (music, SFX, rain) and controls.
7. **Optional, if time allows:** get caught → Game Over → retry.

**Backup:** if the live build fails, switch to the fallback video immediately.

### Fallback video

[Whispers In The Pines – Gameplay Demo (v1.0.1)](https://youtu.be/fxtb8Uf8bu8) (YouTube, unlisted). Recorded from the v1.0.1 standalone build on the declared hardware; follows the same order as the live demo plan.

### Repository cleanup

- New `README.md`: run steps, controls, build steps, tested hardware, team roles, credits.
- Phase 2 report moved to `docs/phase2/checkpoint_report.md`.
- Build settings committed: scene list, product name, version 1.0.1, bundle id, app icon, Mac Retina off.
- Final work merged through PR #8 (`release/build-v1.0` → `main`) and PR #9 (`release/v1.0.1` → `main`); this report and the README update through PR #10.
- Release `v1.0.0` (first release candidate) and `v1.0.1` (final: Retina fix for smooth framerate, car collider, terrain optimization, app icon) published with the macOS build attached.
- Build output and debug symbols (`*_DoNotShip`) are kept out of the repository; tracked `.DS_Store` files were removed and added to `.gitignore`.

---

## 7. Team Postmortem

### What worked

- A **clue chain** in which each clue points to the next gave the slice a clear, self-explaining loop.
- **State-driven systems:** an enemy FSM (Patrol → Chase → Search → Attack → Caught), a game-flow state (Playing → Ending → Completed) and music moods all read from the same game state.
- **Replacing instructions with diegetic guidance:** the camera fly-through, the phone's glow and its 3D notification sound.
- **Ownership split** (environment & player / clues & interactions / enemy & game flow) let the team work in parallel.

### What failed or cost us time

- **Scene merge conflicts** in the single shared `WhispersForest.unity` file.
- **iCloud sync** broke imports and stalled compilation in Phase 2.
- **NavMesh scope:** the enemy looked broken for a long time, but the cause was bake coverage, not AI code. We learned to check the data before the logic.
- **Testing in the Editor only** hid build-specific problems until late: the scene list, shader stripping, and the Retina resolution that made the first build stutter.

### What would be next

- A dedicated **evidence manager** instead of storing evidence in `CarClueInteraction`.
- Save and load of progress.
- Splitting the scene into additive sub-scenes to avoid merge conflicts.
- Earlier, regular standalone builds and automated performance captures.
- A Windows build, tested on Windows hardware.

---

## 8. Competency Coverage

| Competency | Where it is shown |
|---|---|
| Core gameplay systems | Three-clue chain, interaction model (E / S / J / F), win by reaching the car / lose when caught, `GameFlowManager` states, checkpoint and retry |
| Physics & collision | CharacterController, mesh colliders on rocks, asphalt and the car body, door swing push-out, enemy attack range and line of sight, camera ground raycasts |
| AI behaviour | `EnemyAI` FSM, reveal and stalk, NavMesh path validation, rubber-band catch-up, off-mesh recovery |
| Real-time graphics | URP, night lighting, fog, flashlight, unlit phone screen, shadow and terrain settings, build shader fallback |
| Technical art & polish | Post-processing (`MoodProfile`), cabin fly-through, inspection cameras, rain and lightning VFX, start screen, animation pause fix |
| Audio systems | Mixer groups, event SFX, state-driven music, 3D phone cue, 2D narration |
| UI/UX | Unified `HudStyle`, context-only prompts, journal, pause / settings / controls menus, intro skip |
| Performance & debugging | Profiler results (Section 4), bug log (Section 5) |
| Production practice | Feature branches with PRs #8, #9 and #10, release tags `v1.0.0` and `v1.0.1`, README; tasks and bugs tracked in a shared team sheet with task IDs, owner, priority and status ([task plan and bug log](https://docs.google.com/spreadsheets/d/1782D5VOi_chcTGFv9IJjTQpZva2vmStMIEdl4A_yPho/edit?usp=sharing)) |

---

## Credits

Music: *Velvet Sax* by Bogart VGM (CC BY 4.0) · *Distant Screams* by Ricardo Cuello (CC BY-SA 4.0) · *Sirens in Darkness* by cynicmusic (CC0). Voices generated with ElevenLabs. Environment assets from Unity's Terrain Demo Scene (URP).
