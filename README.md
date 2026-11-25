# Phase 2 — Systems Vertical Slice Checkpoint

**Project:** WhispersInThePines  
**Team:** Nada, Reema, Zahraa  
**Checkpoint date:** 25 November 2026  
**Scene:** `WhispersForest`  
**Engine:** Unity 6000.3.27f1  
**Status:** Car door, lakeshore note, and cassette interactions tested by Reema in the Unity Editor. Full win/loss/retry and standalone-build results are documented separately below.

## 1. Playable Slice Summary

WhispersInThePines is a single-scene investigation and survival vertical slice. The player explores a forest, follows three connected clues, and attempts to escape an enemy.

### Boundaries and core loop

- **Start boundary:** The player begins near the diner and abandoned car.
- **E1 — Phone:** Open the car door, inspect and take the phone, and watch its recording. The recording directs the player toward a distinctive rock by the lake.
- **E2 — Lakeshore note:** Inspect a paper note near the lake. Its message directs the player to a recording inside the cabin.
- **E3 — Cassette:** Play the cabin recording. Completing playback registers the third clue in the journal. The cassette also activates the enemy encounter.
- **Challenge loop:** Explore → inspect → interpret a clue → travel to the next location → evade the enemy.
- **End boundary:** A win or loss screen, with the existing replay/checkpoint controls requiring validation.

### Win and fail behavior

**Implemented win condition:** All three evidence IDs are registered, the enemy has chased the player, and the player has escaped. Escape is recorded when the enemy finishes its search and returns to patrol. The current search duration is eight seconds. Winning is deferred while the car/journal interaction system reports that it is busy.

**Existing fail condition:** The enemy catches the player after its attack delay if the player remains within attack range and line of sight. Current scene settings are a 1.5-metre attack range and a one-second attack delay. The caught event is connected to the Game Over screen.

**Retry flow:** The existing cabin checkpoint can be armed after closing the cassette transcript and saved when the player crosses its trigger. Checkpoint restoration resets the player and enemy. Retry before a checkpoint exists currently returns without restarting; this is a known limitation.

### Current readiness and limitations

Reema reports that she has tested the implemented car door, lakeshore note, and cassette interactions in the Unity Editor. These interactions are no longer classified as untested. Earlier compilation stalls are recorded as development issues, not evidence that these interaction tests were never performed. A complete start-to-finish win/loss/retry run and standalone-build result have not been explicitly reported for this checkpoint.

Additional limitations:

- The lakeshore note has been repositioned; Reema confirmed that its location is now suitable. The note interaction has also been tested by Reema.
- The cassette interaction has been tested by Reema. The full three-clue escape/win condition still needs a separately recorded result.
- Evidence is held in memory; preservation across scene reloads is not implemented.
- The journal is a first-pass interface and still needs visual and usability refinement.
- Final cinematics and a complete audio/visual polish pass are outside this checkpoint's verified scope.

## 2. Systems Implementation Status

| System | Current implementation | Verification and remaining work |
| --- | --- | --- |
| Player controls | Investigator controller, character controller, camera follow, and flashlight exist. | Test movement, camera recovery, slopes, and the full route between clues. |
| Car interaction | Door opening/closing, inspection camera, phone pickup, and return prompts are implemented. | Car door interaction tested by Reema. Record detailed collision/camera/repetition outcomes when documenting regression tests. |
| Phone clue | Phone recording playback and E1 journal registration exist. | Confirm audio/video playback and clear direction toward the lake. |
| Paper clue | E2 inspection, collection, and journal registration exist. The note has been repositioned to a suitable location, confirmed by Reema. | Note interaction tested by Reema; placement confirmed suitable. Duplicate-collection edge case is not separately documented. |
| Cassette clue | Proximity playback and transcript exist; completed playback now registers E3. | Cassette interaction tested by Reema. Record separate stop/replay, journal-registration, and duplicate-entry outcomes in the test log. |
| Journal | Three evidence slots, progress count, descriptions, current lead, and phone replay are implemented. | Verify E1/E2/E3 ordering, 3/3 progression, readability, and input conflicts. |
| Physics/collision | Character controller and environment/car colliders are used. | Investigate excessive rock collision boundaries and negative-scale collider warnings. |
| Enemy AI | Patrol, chase, search, attack, and caught states are implemented with a NavMeshAgent. | Verify navigation, activation, detection, pursuit, and escape transitions in the scene. |
| Game-state flow | Playing, Ending, and Completed states exist. Three-clue escape now triggers the ending flow. | Verify win and loss are mutually exclusive and replay resets correctly. |
| Checkpoint | Cabin exit checkpoint and retry logic exist. | Test checkpoint activation, retry after capture, and behavior before the first checkpoint. |

### System boundaries and dependencies

- `CarClueInteraction` currently owns the evidence dictionary, journal, phone inspection, and recording playback.
- `LakeNoteInteraction` registers E2 through the journal system.
- `CassetteInteraction` controls playback/transcript and registers E3 after playback completes. It also activates `EnemyAI`.
- `EnemyAI` controls navigation and encounter state, exposes escape/caught status, and invokes the caught event.
- `GameFlowManager` checks evidence and escape state to begin the ending.
- `GameOverUI` displays failure and restores the cabin checkpoint.

These dependencies are functional integration points, but centralizing the journal in the car interaction script creates coupling. A dedicated evidence manager is a potential Phase 3 improvement, after the current flow is stable.

## 3. UI and Audio First Pass

### UI and feedback

- Contextual interaction prompts for the car, phone, note, and cassette.
- Car inspection controls: **E** to take the phone; **S / Esc** to return.
- Phone recording controls and playback overlay.
- Journal opened with **J**, containing three evidence entries and the current lead.
- Paper inspection and cassette transcript interfaces.
- Existing Game Over and completion screens.

All prompts must be checked in-game against actual input behavior. Modal interfaces must not allow conflicting interactions or leave player movement disabled after closing.

### Audio and presentation

- Separate car door opening and closing clips have been assigned.
- Phone vibration cues are intended to attract attention after opening the door and stop when the phone is taken.
- Phone video playback includes an audio track.
- Cassette playback and timed subtitle support exist.
- Phone screen illumination and inspection camera movement provide visual guidance.

Audio balance, spatial attenuation, overlapping sounds, and missing-source errors require a full runtime pass. Music integration has not been verified at this checkpoint.

## 4. Competency Coverage and Next Evidence

| Competency | Current application | Evidence or next action |
| --- | --- | --- |
| Core gameplay engineering | Three-clue progression, interactions, win/fail flow, retry. | Record a complete successful run and a failure/retry run. |
| Physics and collision | Character controller, scene colliders, proximity checks, enemy attack distance and line of sight. | Test car and rock boundaries, slopes, and capture thresholds. |
| AI behavior design | State-driven patrol, chase, search, attack, and capture. | Record state transitions and test loss/reacquisition of the player. |
| Real-time graphics | Forest materials, terrain, lighting, water, and phone visibility. | Check clue readability and material/import warnings. |
| Technical art | Character animation, camera transitions, and phone inspection. | Verify transitions and resolve visible animation issues. |
| Audio systems | Door SFX, vibration, video audio, and cassette playback. | Capture an audible interaction sequence and check mixing. |
| UI/UX | Prompts, journal, transcript, win/loss feedback. | Ask a tester to complete the route without verbal guidance. |
| Performance/debugging | Investigation of import, compilation, collider, and missing-reference issues. | Collect Profiler captures and measured performance results after stability is restored. |
| Production practice | Feature-branch workflow and assigned subsystem ownership. | Link actual Issues, PRs, and board items before submission. |

## 5. Playtest and Debugging Report

### Test setup and evidence limitations

Development and interaction testing have been performed by Reema in the Unity Editor on macOS. Reema explicitly confirms testing the car door, lakeshore note, and cassette interactions. These are valid internal playtests; an external tester is not required to acknowledge them. The specific test date, commit, and per-step outcomes were not supplied and must not be invented.

No standalone-build test result, measured FPS report, full win/loss/retry run, or independent tester result has been supplied for this report. These gaps do not invalidate the completed interaction testing. A separate automated compilation check was not confirmed complete.

### Observed issues and priorities

| Priority | Observation | Action and current status |
| --- | --- | --- |
| P0 — Blocker | Unity stalls at Compiling Scripts and can stall while cancelling. | Inspect compilation logs and file availability; restore reliable compilation before gameplay validation. Unresolved. |
| P0 — Blocker | iCloud has made project/import files unavailable locally; missing-content/import errors have recurred. | Download and keep project files locally; plan a verified move outside cloud-managed folders. Recurrence remains a risk. |
| Resolved — Placement | E2 note was previously placed far from the intended lakeshore rock. | Reema repositioned the note and confirmed its location is now suitable. Placement issue closed; Reema also confirms testing the note interaction. T04 retains the duplicate-collection regression check. |
| P1 — Integration | Cassette did not previously update the journal. | Added E3 registration after playback completion. Reema confirms cassette interaction testing; a separate journal-update outcome is not recorded. |
| P1 — Integration | Ending flow had no automatic three-clue escape trigger. | Added evidence/escape check and completion transition for the current scene without an ending listener. Runtime verification pending. |
| P1 — Collision | Player has been blocked too far from some rocks; earlier car pass-through was reported. | Inspect colliders and test route accessibility. Not confirmed resolved. |
| P1 — Retry | Retry does not restart if no checkpoint has been saved. | Define and implement a fallback restart; test capture before and after checkpoint activation. |
| P2 — Audio | Missing AudioSource errors were observed on cabin interactions. | A runtime source fallback was added; validate clip references and resulting audio. |
| P2 — UI | Journal presentation and prompts need refinement. | Three-slot count/order updated; conduct readability and usability testing. |
| P2 — Assets | Import, mesh, and collider warnings have been reported. | Triage warnings by visible or gameplay impact and document repairs. |

### Completed internal interaction tests

| Tester | Environment | Tested feature | Reported result |
| --- | --- | --- | --- |
| Reema | Unity Editor on macOS | Car door interaction | Tested by Reema; no current failure reported. |
| Reema | Unity Editor on macOS | Lakeshore note | Location corrected and confirmed suitable; interaction tested. |
| Reema | Unity Editor on macOS | Cassette interaction | Tested by Reema; no current failure reported. |

These user-reported results replace the earlier blanket “untested” status. They do not imply that every edge case below has been individually executed.

### Detailed regression and acceptance checklist

The car door, note, and cassette have already received internal testing. The checklist below defines detailed expected behavior for recording results and future regression testing; it is **not a claim that every listed feature remains untested**. Full win/loss/retry, standalone-build, and individual edge-case outcomes remain unreported unless stated above.

| ID | Procedure | Expected result |
| --- | --- | --- |
| T01 | Start a fresh run and approach the car. | Player can move; door prompt appears at the intended distance. |
| T02 | Open the door, return, and close it; repeat. | Correct SFX, camera recovery, collision, and no stuck input. |
| T03 | Take the phone and play its recording. | Vibration stops, video/audio play, E1 appears once, and the lake lead is understandable. |
| T04 | Reach and inspect the lakeshore note; collect it twice if possible. | E2 appears once and directs the player toward the cabin. |
| T05 | Start the cassette, stop early, then replay to completion. | Early stop does not award E3; completed playback adds exactly one E3 entry. |
| T06 | Review the journal after collecting all clues. | E1, E2, E3 appear in order and count is 3/3. |
| T07 | Trigger a chase, break detection, and survive the search with all clues. | Enemy returns to patrol and the completion screen appears. |
| T08 | Escape with fewer than three clues. | No win screen. |
| T09 | Remain within attack range through the attack delay. | Game Over appears and the player cannot continue normal movement. |
| T10 | Retry after saving the cabin checkpoint. | Player/enemy reset correctly; screens and controls recover. |
| T11 | Attempt retry without a checkpoint. | Record the current limitation and verify the planned fallback after implementation. |
| T12 | Complete the route in a standalone build without developer guidance. | Entire loop works with no manual scene intervention or progression blocker. |

For each executed test, record **tester, date, build/commit, actual result, pass/fail, evidence link, and related Issue**. Attach screenshots or short clips of wins, losses, journal updates, and any failures; do not mark tests passed based on code inspection alone.

## 6. Production Update

### Ownership

| Owner | Responsibility |
| --- | --- |
| Nada | Environment, roads, player movement/collision, lighting, character and performance. |
| Reema | Environment, Car/phone, lakeshore note, cassette clue integration, journal, prompts, and interaction audio. |
| Zahraa | Cabin, Enemy AI, chase/search/capture, checkpoint/retry, and game-state flow. |
| All members | Integration, playtesting, missing-reference fixes, builds, documentation, and demo. |

### Recent code work

- Journal reduced to three clues and sorted by evidence ID.
- Cassette completion connected to E3 journal registration.
- Escape state connected to the three-clue win condition.
- Car prompts, audio, phone recording, and note inspection have first-pass implementations.

Car door, note, and cassette interactions have been tested by Reema. Full-flow acceptance and individual edge-case results remain to be recorded separately. Latest changes were saved locally; their push/PR/review status must be confirmed before submission.

### Repository workflow and tracking

Repository: https://github.com/ReemaAlqahtani1/WhispersInThePines
video link:https://drive.google.com/file/d/10oXsxAtxk_pwFozZPaBWdjMeN0K8ez_T/view?usp=sharing
Use feature branches and reviewed pull requests. Coordinate before editing `WhispersForest.unity`, retain `.meta` files, and track integration bugs as Issues. Do not merge directly into `main` without teammate review.

**Submission items still to fill with verified links:**

- Phase 2 GitHub Project board and milestone.
- Issues for the P0/P1 problems above, with owner and status.
- Reviewed PRs for the submitted implementation.
- Exact tested commit or milestone tag.
- Playtest screenshots/clips and tested build location.

The board's actual completion counts and PR status were not audited for this report.

## 7. Phase 3 Readiness

**Ready to build upon:** The scene structure, three-clue narrative chain, interaction scripts, enemy state machine, and first-pass UI/audio are in place.

**Must complete before declaring Phase 2 stable:**

- Restore reliable editor compilation and local asset availability.
- Retain the completed E2 interaction result and record journal/duplicate-collection regression outcomes.
- Pass the full three-clue progression, win, loss, and retry tests.
- Verify a standalone build and attach structured playtest evidence.
- Update the Project board and obtain review for integration changes.

**Carry-over polish for Phase 3:**

- Journal visual design and feedback transitions.
- Camera and character animation polish.
- Lighting, clue visibility, VFX, and post-processing.
- Audio balancing, ambience/music, and spatial sound tuning.
- Profiling-backed optimization of vegetation, shadows, and rendering.

The Phase 2 acceptance target is a repeatable, understandable start-to-end loop with documented results. Visual polish should follow resolution of compilation and progression blockers.
