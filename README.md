# Whispers In The Pines

A short third-person investigation horror game made in Unity for **SWE402** at KFUPM.

An outsider detective arrives at a quiet forest diner and finds an abandoned car. Three clues lead from the car to the lake, and from the lake to a cabin deep in the pines. Find out what happened, then escape whatever is still out there.

---

## Play the game (macOS)

1. Download **WhispersInThePines-macOS.zip** from the [Releases](../../releases) page.
2. Unzip it.
3. Right-click the app and choose **Open**, then choose **Open** again.
   macOS asks this only the first time, because the app is not signed by Apple.

If macOS says the app is "damaged" or "can't be opened", run this once in Terminal, then open the app again:

```bash
xattr -cr "/path/to/WhispersInThePines.app"
```

The build is a Universal app and runs on both Apple silicon and Intel Macs.

### Tested hardware

| | |
|---|---|
| Machine | MacBook Pro, Apple M2 Pro, 16 GB RAM |
| OS | macOS 27.2 |
| Target | 60 FPS at native resolution (profiling results are in `docs/phase3/final_report.md`) |

---

## Controls

| Action | Key |
|---|---|
| Move | **W A S D** or **Arrow keys** |
| Run | **Left Shift** or **Right Shift** |
| Interact / inspect | **E** |
| Back / skip | **S** |
| Flashlight | **F** |
| Journal | **J** |
| Pause menu (settings, controls, quit) | **Esc** |
| Start game / skip intro | **Space** |

---

## How to play

- **Explore.** Start at the diner parking lot, next to the abandoned car.
- **Investigate.** There are three clues: the phone in the car, a note by the lake, and a cassette inside the cabin. Each clue points to the next one.
- **Use the journal.** Press **J** to review what you've found and your current lead.
- **Survive.** Something wakes up once you play the tape. Run back to Nora's car at the diner.

**Win:** collect all three clues and reach Nora's car.
**Lose:** get caught. You can retry from the cabin checkpoint.

---

## Open the project in Unity

- **Unity version:** 6000.3.27f1 (Unity 6.3), Universal Render Pipeline
- **Main scene:** `Assets/Scenes/WhispersForest.unity`

```bash
git clone https://github.com/ReemaAlqahtani1/WhispersInThePines.git
```

Open the folder in Unity Hub, load `WhispersForest`, and press **Play**.

## Build it yourself

1. Open the project in Unity **6000.3.27f1**.
2. Go to **File → Build Profiles** and select **macOS**. If it isn't active, click **Switch Platform**.
3. Check that the **Scene List** contains only `Scenes/WhispersForest`.
4. Set **Architecture** to **Intel 64-bit + Apple silicon**, and leave **Development Build** off.
5. Click **Build** and choose an empty folder outside the repository.
6. Zip the `.app` for sharing. Don't include the `*_BurstDebugInformation_DoNotShip` folder.

The first build compiles every shader variant and can take 30–60 minutes. Later builds use the shader cache and are much faster.

---

## Team

| Member | Responsibilities |
|---|---|
| **Nada** | Environment and trails, player movement and collision, lighting, character, story and voice lines, performance optimization, release build. |
| **Reema** | Car and phone, lakeshore note, cassette clue, journal, prompts, interaction audio, post-processing, rain and lightning, music, cabin camera shot, checkpoints. |
| **Zahraa** | Cabin, enemy AI and chase, game-state flow, intro, start screen, settings and pause menu, audio mixer, surface footsteps. |
| **All** | Integration, playtesting, builds, documentation, demo. |

---

## Documentation

- Phase 2 checkpoint report: [`docs/phase2/checkpoint_report.md`](docs/phase2/checkpoint_report.md)
- Phase 3 final report: [`docs/phase3/final_report.md`](docs/phase3/final_report.md)
- Task plan and bug log: [Google Sheet](https://docs.google.com/spreadsheets/d/1782D5VOi_chcTGFv9IJjTQpZva2vmStMIEdl4A_yPho/edit?usp=sharing)
- Phase 3 gameplay demo (v1.0.1): [YouTube](https://youtu.be/fxtb8Uf8bu8)
- Phase 2 demo video: [Google Drive](https://drive.google.com/file/d/10oXsxAtxk_pwFozZPaBWdjMeN0K8ez_T/view?usp=sharing)

---

## Credits

### Music

| Track | Artist | License |
|---|---|---|
| *Velvet Sax* | Bogart VGM | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| *Distant Screams* (Stinger, Threat) | Ricardo Cuello | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| *Sirens in Darkness* | cynicmusic | [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |

The *Distant Screams* tracks were trimmed for in-game use and are shared under the same CC BY-SA 4.0 license. See `Assets/Audio/Music/DistantScreams_License.txt`.

### Voice

The phone recording and cassette voices were generated with **ElevenLabs**.

### Assets

- Unity **Terrain Demo Scene** (Unity Technologies): terrain, vegetation and sky assets
- Unity **Universal Render Pipeline** and **AI Navigation** packages

---

## Course

SWE402, King Fahd University of Petroleum and Minerals (KFUPM).
