# Ashes for a Goddess · Production Pipeline (State Machine)

> **Canonical design source:** `gdd.md`. Companions: `technical_design.md` (how the code works) and `level-design.md` (where things are). This file is the **order of operations**: small phases, in order, each with a hard check before the next one starts.
>
> **How to use this file:** treat each Phase as a node in a state machine. A phase may not start until its `Depends on` phases are `DONE`. Every phase ends with a **Verification Gate**: the feature is tested in **Play Mode** in the Unity editor (Unity 6.3 LTS, 6000.3.27f2) with no errors in the Console, and the user confirms before moving on. Never build UI before the gameplay it shows. Never build a level before its mechanics work in the `Test` scene.
>
> **Time box: 6 weeks in total, Monday 09.11.2026 to Sunday 20.12.2026.** Final build on **Saturday 19.12.2026**; Sunday 20.12 is buffer only. Unity prototype gate **Sun 22.11.2026**. This matches the GDD's Weeks 9–14 plan (which ended 20.12.2026). **Team (from 17.11.2026): two people, course Game Design Studio-III.** **Merve Özal**: level design (grey-box, rooms, spawn points, guard routes, hiding and eavesdrop spots, lighting), story and lines (with Tuana's review), data entry, all gameplay code, audio (music, dance songs, SFX, mix), packaging, tracker and board. **Tuana Tuna**: art (portraits, character looks, palace kit, UI style, 2D backgrounds), UI appearance, VFX, dance charts and animations, cutscene sequences (Timelines), credits, licenses, playtests; reviews the writing. A phase lists who owns it.
>
> **Engine (17.11.2026):** the teacher asked for Unity, so the game is remade in **Unity 6.3 LTS** and C# (HDRP at first; **URP since 18.11.2026**, Merve's decision because her asset packs are URP) (plain C# for the testable core, MonoBehaviours for glue, uGUI + TextMeshPro for UI, ScriptableObjects for data; see `technical_design.md`). The Unreal Engine 5.8 version (10.11–16.11.2026) stays in Git history; its Phases 0–6 were done there and are **redone in Unity** (marked "UE era" below). The older Unity skeleton is kept as the Git tag `unity-skeleton`.
>
> **Updated 10.11.2026 for the agreed gameplay:** each chapter is a day and a night in the open palace. Day = gather clues into the **Rumor Journal** while **avoiding patrolling guards** (hiding spots, eavesdropping). Night = the **nightly dance** minigame to keep Sahra's cover. Then the key conversation and an in-engine ending. Guards and the dance are must-haves.
>
> **Updated 12.11.2026 for the 7-chapter story:** Prologue (2D) → Chapters 1–6 in the palace (1 The Garden of Dusk, 2 The Practice Room, 3 The Private Dance, 4 The King's Favor, 5 Rooftop of Smoke, 6 The Trap) → Chapter 7 The Pyre (3D spirit walk in the ghost palace) → Epilogue (2D). Each palace chapter has a main quest, 2 "do" objectives, 6 clues (any 3 open the key scene), a night dance (30 → 45 s) and an in-engine ending. Turn limits: Zafir 11, Vashir 7, Nura, Idris and the 4 minor characters (Omar, Ilyas, Tariq, Aisha) 5 at most, about 10 ambient NPCs 1 line. All game texts (cards, 36 clues, 60 barks + 7 eavesdrops, 142 fallback lines, full offline trees) are in the Master Lore document.

**Legend:** `[C#]` C# code · `[EDITOR]` Unity scene, prefab or editor setup · `[REPO]` Git · `[TOOLS]` tool setup · `[ART]` assets · `[UI]` interface · `[VFX]` visual effects · `[AUDIO]` sound · `[WRITE]` lore, cards, lines · `[DATA]` data entry · `[TEST]` tests · `⚠️` risk / decision

---

## MACRO-STAGE MAP
```
STAGE 1: PROTOTYPE                 STAGE 2: FULL GAME                STAGE 3: POLISH
Weeks 1–2: 09.11 – 22.11           Weeks 3–5: 23.11 – 13.12          Week 6: 14.12 – 20.12
Phases 0 to 6                      Phases 7 to 17                    Phases 18 to 22
(Unreal 09–16.11, Unity 17–22.11)        |                                 |
      |                                  |                                 |
 [UNITY PROTOTYPE GATE 22.11] -> [CHAPTER 1 GATE 06.12] -> [CONTENT GATE 13.12] -> [FINAL BUILD 19.12]
         (week 3 = palace, Scene Director, clues; week 4 = guards, dance, Chapter 1; week 5 = all content)
```

**Stage 1 goal:** Sahra walks and talks in the `Test` scene; one conversation with Zafir (Chapter 1) works end to end, online through the built-in model and offline through pre-written lines, with the validator in between. (Reached in Unreal on 13.11.2026; redone in Unity by 22.11.2026.)
**Stage 2 goal:** Weeks 3–4 build every gameplay system and finish Chapter 1 as a complete day and night (clues and Rumor Journal, guards with hiding spots and eavesdropping, nightly dance, key scene, in-engine ending). Week 5 fills Chapters 2–6, the Chapter 7 spirit walk, the 2D Prologue and Epilogue, HUD and menus, offline mode (trees and fallback lines) for every scene. First playtest with outside players.
**Stage 3 goal:** Art, VFX and audio pass, tuning from playtests (dance difficulty, patrol timing, clue counts, turn limits), red-team pass with 0 spoiler leaks, Windows build that runs the built-in model without a key and falls back to offline mode, credits and AI disclosure.

### Scope for 6 weeks
| Priority | Feature | In the 6-week plan |
| :-- | :-- | :-- |
| Must | Open palace Sama'zar (Garden of Dusk hub + 5 rooms, practice room, servants' passage, Garden of Dawn, City Gate, temple path), third-person movement and camera | Yes (grey-box week 3, art week 6) |
| Must | LLM conversations with Zafir (11 turns) and Vashir (7 turns) (prompt builder, validator, clamped values) | Yes (weeks 2–3) |
| Must (decided 11.11) | Nura, Idris and the 4 minor characters (Omar, Ilyas, Tariq, Aisha) as LLM characters, 5 turns at most | Yes (week 5 content); offline nodes for every clue |
| Must | Scene Director with nudge, forced close and forced beats (Chapter 6) | Yes (week 3) |
| Must (new 09.11) | Clues and Rumor Journal; 36 clues, key scene locked until 3 of 6 | Yes (week 3 system, week 5 content) |
| Must (raised 10.11) | Guards on timed routes, Suspicion, hiding spots, eavesdropping (7 eavesdrops) | Yes (week 4), simplified: no chasing |
| Must (new 11.11) | Following (Chapter 4 tail) and being followed (Chapter 5 king's servant) | Yes (week 5) |
| Must (raised 10.11) | Nightly dance minigame, 6 nights (30 → 45 s), rewards and Suspicion | Yes (week 4 system, week 5 songs and charts) |
| Must | Day / night chapter flow; the palace's look per chapter (moon, banners, blossoms) | Yes (weeks 3–5) |
| Must (decided 12.11) | Offline mode: full offline trees for 7 key scenes and every side character's clue + 142 fallback lines | Yes (week 3 code, week 5 data) |
| Must (new 10.11) | Built-in AI model shipped inside the game (llama-server + Qwen3.5-4B, no key, no internet) | Yes (week 2 connection, week 6 packaging) |
| Must | 7 chapters: 6 palace chapters + Chapter 7 spirit walk (6 embers); 2D Prologue and Epilogue; in-engine chapter endings; `TL_Trap` | Yes (week 5) |
| Must | Conversation UI, exploration HUD, title, pause, chapter cards, Rumor Journal | Yes (weeks 2–5) |
| Must | Placeholder portraits, basic fire VFX, 1 music loop + 1 dance song per night (or one song at rising tempo) | Yes |
| Should (new 11.11) | About 10 ambient NPCs with 60 barks | Yes (week 5) if Phase 12 passes; else 5 NPCs |
| Should | Memories + generated Chapter 7 confession (6 pieces; pre-written fallback always there) | Week 5 if the Phase 12 risk check passes |
| Should | Final portraits, 3 music loops, phoenix-rise and ghost-palace VFX | Week 6 if time |
| Nice | TTS for Zafir, varying epilogue lines, optional external AI endpoint setting | ⚠️ Cut (varying epilogue lines only if memories land early) |

### Cut order if a phase slips more than one day
1. Generated memories and the generated Chapter 7 confession (the pre-written 6-piece confession plays).
2. Ambient NPCs from 10 to 5 (barks for the rest are dropped).
3. Dance songs: reuse one song with a faster tempo each night instead of 6 songs.
4. Eavesdrop zones: keep 1 per chapter.
5. Side characters' clue count: Chapters 4–5 required clues from 3 to 2.
6. Final portraits and custom models (placeholders stay).
7. ~~HDRP → URP if HDRP is too slow on the 4 GB laptop~~ Done 18.11.2026: switched to URP (Merve: her asset packs are URP).

---

## PROGRESS TRACKER

21.12.2026 · Windows hand-in candidate with the Water Temple voice fix. All 267 extracted files matched. Chapter 1 launched with bundled CPU inference. See PROGRESS.md for evidence and remaining checks.

21.12.2026 · Moved the quest pilgrim and marker to the Water Temple walkway. Added movement sounds and daytime rehearsal music with recovery after interrupted video. Unity passed 399 Edit Mode and 42 Play Mode tests. One optional render skipped. Listen in Palace for the gate approach, dialogue, night transition and movement across surfaces. Review pending.

21.12.2026 · Chapter 1 opening. The stranger waits at the palace entrance and gives directions to the Hall of Dancers. Edit Mode passed 398 and Play Mode passed 42 with one skip. Manually check the transition from the water carrier to the gate, then follow the marker to Nura.

21.12.2026 · Phase 19 follow-up. Quest distance frame matches the marker. Edit Mode passed 397 and the focused Title-to-Palace test passed. Check legibility at gameplay resolution.

21.12.2026 · Phase 19 voice conversion. Verified 68 normalized mono WAVs, 48 kHz and 16-bit PCM. Updated voice lookup and take grouping. Unity passed 398 Edit Mode and 42 Play Mode tests with one optional render skipped. Palace listening check pending.

21.12.2026 · Phase 19 documentation. The README credits all 14 shore clips across five implemented sounds. Playback code checked. Palace listening check pending.

21.12.2026 · Phase 19 follow-up. Added gusts, fading footprints, distance labels, NPC proximity fading, neighbour greetings and the celestial cursor. Corrected the renamed shore audio path. Edit Mode passed 397 and Play Mode passed 42 with one skip. Verify in Palace with the map and outdoor audio.

21.12.2026 · Phase 19 follow-up. Updated quest marker and edge arrow, raised outdoor wind and added pebble steps for villagers and pilgrims on sand. Edit Mode passed 394 and Play Mode passed 41 with one skip. Check contrast and sound balance in Palace. Standalone icon slots verified in Unity. Inspect the icon on the next Windows build.

20.12.2026 · Phase 19 follow-up. Shore wind, wading audio and eight-second wet sand transition integrated. Full Play Mode passed 41 with one skip. Final mix passed 394 Edit Mode tests and the focused wading Play Mode test. The Palace listening check and recording permissions remain open.

20.12.2026 · Phase 19 follow-up. Chapter 1 now leads from the road to Zafir, then Nura. Check the gold marker from the carriage, around corners and in the Hall of Dancers. Confirm it hides during dialogue and moves to a clue source after Nura.

20.12.2026 · Phase 19 follow-up. Brief NPC chats reduce gameplay music to 72% through the exchange. All 388 Edit Mode tests passed. Listen to a noble in Palace and confirm the music returns afterward.

19–20.12.2026 · Phase 19 remains in progress. Three story soundtracks, closing title chimes and NPC music reduction integrated. All 386 Edit Mode tests passed. Play Mode passed 38 tests across separate runs, with one optional screenshot export skipped. Manual listening check pending.

19.12.2026 · Centered map and rotating compass verified on both pages with a focused Play Mode render test and screenshot review. All 385 Edit Mode tests passed.

19.12.2026 · Outfit and navigation follow-up passed 385 Edit Mode and 38 Play Mode tests. Check the fitted gowns on Palace furniture and walk both map routes manually. Hold further builds until requested.

> 19.12.2026 · Display tab, two map pages, role labels, Idris voice selection, stance and seating changes, and stable fixture lighting implemented. Unity passed 385 Edit Mode and 36 Play Mode tests. Manual review remains open for Palace camera flicker, the reported seat, voice playback, outfit motion and Windows display switching.

> 18.12.2026 · Playtest changes in progress. Space jumps, Left Ctrl crouches, guard visibility is reduced and nearby LLM characters have names. Graphics includes a Fullscreen toggle. Conversation timing, gesture cleanup and daylight lighting changed. See [recording cues for both endings](StoryVoiceLines.md).

- [ ] Verify windowed and borderless switching, Alt+Enter and relaunch in Windows. Check the Test scene before the Palace pass. Review foot placement, guard detection, name visibility, interrupted dialogue and both lighting states.
> 17.12.2026 · Follow-up VFX polish on `feature/merve-vfx-depth`. Unity close-up reviewed, 381 Edit Mode and 31 regular Play Mode tests passed, one skipped. Gameplay camera review pending.

> 17.12.2026 · PR #41 merged (sand dust and water drips). Edit Mode 379 passed, Play Mode 31 passed and 1 skipped. Palace loaded. Visual review pending. See PROGRESS.md.

> Update this table after every work session. Status: `⬜ NOT STARTED` · `🔄 IN PROGRESS` · `✅ DONE` · `⏸️ BLOCKED`.
> When you resume, start from the first row that is not `✅`.
> **GitHub:** every phase is an issue on the project board: Phase N = issue #(N+2) (Phase 0 = #2 … Phase 22 = #24), labelled by week and owner, with the day-by-day tasks as checkboxes. Close the issue when its gate passes (or put `Closes #N` in the PR). The day-by-day view is `Docs/Production/workplan/index.html`.
> **Unity remake (17.11.2026):** Phases 0–6 were done in Unreal Engine 5.8 (10.11–15.11) and are redone in Unity; their UE results are in the Notes column as history.

| # | Phase | Stage | Owner | Target | Status | Last update | Notes |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| 0 | Project setup & test scene | 1 | Merve (+ Tuana clones) | Tue 17.11 | ✅ DONE | 17.11.2026 | Unity 6000.3.27f2 HDRP 17.3 project in the repo (PR #26): Unreal files removed from the branch (history), Unity `.gitignore` / `.gitattributes`, `Ashes > Setup` menu made folders, `Test` / `Title` / `Palace` scenes, build list and packages; Edit Mode 2/2 green; Merve played the `Test` scene with no Console errors (17.11). Still open (not blocking Phase 1): editor MCP bridge choice, Tuana's PC setup. UE era: UE 5.8 project, MCP + VibeUE (history) |
| 1 | Player movement & camera | 1 | Merve | Wed 18.11 | ✅ DONE | 18.11.2026 | PR #27: `IA_Ashes` input actions (Exploration, Conversation, Cutscene, Dance maps), `MovementRules` (walk 2.2, run 4.5 m/s), `PlayerInputRouter`, `CameraRig`, `PlayerMovement`, `P_Sahra` + Cinemachine third-person camera in `Test`; Edit Mode 8/8; played by Merve 18.11 |
| 2 | Interaction system (E: Talk) | 1 | Merve | Thu 19.11 | ✅ DONE | 18.11.2026 | PR #28: `IInteractable`, `InteractionRules` (2 m, 0.1 s coroutine scan), `Interactor`, `TalkableNPC`, `InteractPromptView`, `P_Zafir`, `UI_InteractPrompt`, TMP Essential Resources; Edit Mode 12/12; played by Merve 18.11 |
| 3 | LLM provider (built-in model + fallback) | 1 | Merve | Thu 19.11 | ✅ DONE | 18.11.2026 | PR #29: `ILLMProvider`, streamed `OpenAICompatibleLLMProvider`, `LocalModelService` (llama-server, free port, /health), `OfflineLLMProvider`, `LLMClient` (6 s hesitate, offline fallback), `SO_AISettings`, Ashes > Debug menu; Edit Mode 20/20. Speed test 18.11 on Merve's laptop (RTX 3050 Ti 4 GB): GPU first words 0.43 s vs CPU 3 s |
| 4 | Prompt builder & validator + lore and Zafir's card | 1 | Merve | Fri 20.11 | ✅ DONE | 18.11.2026 | PR #30: data classes + `SO_` tables, CSV importer and data check (Ashes > Data), Chapter 1 CSV (lore 682 words, Zafir card, scene, 6 clues, 61 fallback lines), `PromptBuilder`, `ResponseValidator`, `ReplyPipeline`, Talk to Zafir window; Edit Mode 54/54 |
| 5 | Conversation UI + Chapter 1 Zafir scene | 1 | Merve (code, UI sounds), Tuana (UI style, portraits) | Sat 21.11 | ✅ DONE | 18.11.2026 | PR #31: minimal `SceneDirector`, word-by-word reply (`StreamingReplyReader`), `UI_Conversation` (placeholder layout for Tuana), `ConversationController`; Edit Mode 62/62; Merve talked to Zafir online and offline 17.–18.11. Open: UI sounds (no CC0 files chosen), Tuana's styling and portraits |
| 6 | 🏁 Unity prototype gate | 1 | Both | Sun 22.11 | ✅ DONE | 18.11.2026 | PR #32: the 8 fixes from 13.11 done (prompt cache, knife facts, plainer Zafir, 3 choices, id slips, warm-up when ready, offline choices only, words limit) + GPU auto-pick; Edit Mode 68/68; in Play Mode first words 2.1 s on turn 1, then under 1 s on the GPU. Merve played 18.11: "seemed okay". HDRP kept at first, then switched to URP the same day (Merve 18.11, branch `feature/merve-urp`). Signed off by Merve 18.11 (no need to wait for Tuana's playtest). Carried on: Merve removes `ASHES_LLM_DEVICE=none` when she wants the GPU; check for stutter once the palace level is built; AI speed setting planned for Phase 15 |
| 7 | Scene Director & relationship values | 2 | Merve | Wed 25.11 | 🔄 IN PROGRESS | 18.11.2026 | PR #33: `SceneDirector` states (Intro, FreeTalk, Nudge at 2 turns left or 3 stalled turns with the scene's nudge note in the prompt, Resolve with full or romance closing, ForcedClose with the weaker closing and the missing beats set, Caught at Suspicion 100, NextChapter), beat `FromTurn` / `ForceAtTurn`, `ClosingRomance`; `NPCBrain` (per-turn clamps, unlocks, value words, mood hint lines, route); `OfflineTreeWalker` + `OfflineTrees.csv` (Chapter 1 tree, every path reaches `uneasy_truce`, checked by the data check); `FirstWordsLog` (GDD 13.5 early warning); Edit Mode 92/92. Open: Merve plays the Zafir scene online and offline (gate ✋); data for Chapters 2–7 (cards, scenes, trees, the other fallback lines) moves to Phase 13; Chapter 1 knife steal is now a stealth tail before the talk (Merve 18.11; built in Phases 10 and 12, the talk's data already assumes Sahra holds the knife); portrait and choices now show while the reply streams (playtest 18.11) |
| 8 | Open palace grey-box & day / night flow | 2 | Merve | Fri 27.11 | 🔄 IN PROGRESS | 22.11.2026 | Branch `feature/merve-daynight`: `ChapterFlow` (Day → Night → KeyScene → Ending → next chapter; Chapter 7 night only), `GameManager` (checkpoint save at each chapter start, Continue, Caught restores the checkpoint), `SaveSystem` (`save.json`), `DayNightManager` (spawns, dressing, restricted zones, locked doors, bell, day → night light fade, key scene end → ending → chapter card), `NPCSpawnPoint`, `PlayerSpawnPoint`, `ChapterDressing`, `RestrictedZone`, `LockedDoor`, `PhaseTrigger` ('Go to perform', placeholder 'Finish the dance'), `UI_HUD` goal line, `UI_ChapterCard`, `UI_TitleMenu`, `VP_Night`; flow added to Test, Title and Palace; Edit Mode 131/131, Play Mode 2/2; full chapter checked in Palace. Open: Merve's grey-box of the remaining rooms, `P_RestrictedZone` over the King's Chamber, spawn points for the other characters, chapter verses (MISSING), bell sound |
| 9 | Clues & Rumor Journal | 2 | Merve (code, placement), Tuana (UI art) | Sun 29.11 | 🔄 IN PROGRESS | 23.11.2026 | Branch `feature/merve-clues`: `ClueJournal` (unknown / duplicate / wrong chapter / wrong holder / locked by its "requires clue" link; key scene gate 3 of 6, none in Chapters 6–7; topics for other characters), kept in the save state; conversations add validated clue ids; clues found earlier go into the prompt ("Sahra has learned") and one clue topic becomes the third suggested reply; the key scene opens only in its phase (Zafir by day: "Learn more first (N more clues)"); nightfall needs the required clues ("Go to perform (n/3 clues)"), and night falls by itself at 3 once the conversation and journal are closed; `UI_Toast` ("New clue · Tab: journal"), `UI_RumorJournal` (Tab: question, found clues with who said them, "?" slots, "n of 3 clues needed"); `Ashes > Debug > Flow > Give Next Clue`; Edit Mode 139/139, Play Mode 2/2; checked in Palace. Open: Chapter 1 clue holders (Nura, Omar, Tariq cards are Tuana's writing; until then the debug menu gives clues), the other 30 clues, Tuana's journal and toast art, conversation log and memories in the journal (Phase 16) |
| 10 | Guards, hiding spots & eavesdropping | 2 | Merve (AI, routes, spots, SFX), Tuana (hiding-spot glow) | Thu 03.12 | ✅ DONE | 24.11.2026 | 5 guards, 2 hiding spots, entrance eavesdrop; caught → morning or after-dance checkpoint; audio and glow material still open |
| 11 | Nightly dance minigame | 2 | Merve (code, song), Tuana (chart, animations, UI art) | Thu 03.12 | ✅ DONE | 25.11.2026 | Dance in front of the throne, grading, favor/suspicion, reward clue, after-dance checkpoint; song, Tuana's chart and dance animations still open |
| 12 | ⚠️ Chapter 1 complete + risk check | 2 | Both | Sun 06.12 | ✅ DONE | 25.11.2026 | Chapter 1 end to end (day, guards, eavesdrop, dance, tail, knife, key scene, ending); open: song, Tuana's chart and dance anims, walk-back cutscene, red-team and token check |
| 13 | Chapters 2–6 content | 2 | Merve (levels, data, chapter logic, dance songs), Tuana (portraits, dance charts) | Wed 09.12 | 🔄 IN PROGRESS | 25.11.2026 | Chapters 2–6 playable (branches `feature/merve-chapter2` … `-chapter6`; menus `Ashes > Level > Set Up Chapter N`): data, clues, Do objectives, guards, key scenes. Open: Merve's playthrough of 5–6, lines checked against the Master Lore, Rooftop Terrace, songs and charts. |
| 14 | Cutscene system, 2D parts + Chapter 7 spirit walk | 2 | Merve (cutscene player, spirit walk, ghost palace), Tuana (Timelines, VFX, 2D art) | Thu 10.12 | 🔄 IN PROGRESS | 01.12.2026 | Chapter 7 spirit walk playable (`feature/merve-chapter7`): ghost palace, six `SoulEmber`s with Sahra's own lines and the pre-written confession. 09.12 (Tuana, PR #37, merged): the Prologue "Ash" and the Epilogue "The Long Flame" (romance and comrade) as captioned videos; `StoryVideo` plays them full screen (Prologue after New Game, Epilogue when Chapter 7 ends, then the Title); the old Epilogue text lines are removed; Zafir's Affection is saved after each talk with him (Epilogue route). Open: visual-novel `CutsceneView`, `TL_Trap`, ember VFX. |
| 15 | HUD, menus, chapter cards | 2 | Tuana (art) + Merve (wiring) | Fri 11.12 | 🔄 IN PROGRESS | 04.12.2026 | Branch `feature/tuana-celestial-ui`, step 1 of the Celestial UI (Tuana's kit v0.3): `UI_PauseMenu` (Esc in exploration or a conversation: game frozen, crescent with Resume / Settings / Restart Chapter / Quit to Title on its gold rim, confirm pages), Settings page (volume, AI mode Online / Offline + status line; `GameSettings` in PlayerPrefs; conversations follow the AI mode), Settings on the title screen; menu `Ashes > UI > Build Celestial Pause Menu`; Edit Mode 218/219 (7 new pass; `LongDressTests` fails: model missing on this PC), Play Mode 8/8 (3 new `PauseMenuPlayModeTests`), page renders checked. Step 2: `UI_CelestialMotion` plays the kit's frame-by-frame Opening (title), Loading Ritual (New Game / Continue, live destination, % and proverb), Eclipse (nightfall), Ember Burn (next chapter, Restart) and Astrolabe Iris (Quit to Title) from WebM videos with the kit's scene mattes; menu `Ashes > UI > Build Celestial Motion`, recipe `Tools/EncodeCelestialMotion.ps1`; Edit Mode 221/222, Play Mode 15/15 (7 new `CelestialMotionPlayModeTests`). Step 3: `UI_ChapterReveal` replaces the chapter card: the kit's Chapter Reveal timeline (18 tracks) with live numeral, neighbour stars, title and line, one of the kit's five skies per chapter, the kit particles; menu `Ashes > UI > Build Celestial Chapter Reveal`; Edit Mode 226/227, Play Mode 17/17. Step 4: every toast plays as the kit's Celestial Notice (tags and badges for New clue, New question, Secret overheard, Night falls, Favor of the king, Caught; waits under full-screen moments); menu `Ashes > UI > Build Celestial Notice`; Edit Mode 229/230, Play Mode 21/21. Step 5: the kit's Night Survived after the dance (night numeral, the hall's line, accuracy bar, seal stamp, waits for a key); menu `Ashes > UI > Build Celestial Night Survived`; Edit Mode 233/234, Play Mode 22/22. Step 6: the Long Count astrolabe in the pause menu (each chapter's night of 30 and moon from level-design), the Rumor Journal as the kit's Relic Viewer (clues as signed letters, A / D to turn), the palace map on M (our rooms on the kit's pins, sealed places with their reason, "you are here"); Edit Mode 243/244, Play Mode 26/26. Step 7: the Celestial title (the Opening's finished title as the picture, the menu as a row of crescent items, rising embers); Edit Mode 244/245, Play Mode 26/26. All seven Celestial steps built. Recording: Unity Recorder 5.1.8, F9 records the Game view to `Recordings/` (not in git), `Ashes > Record > Record UI Tour` plays and records every screen in Play Mode. Step 8: the remaining Royal-kit pieces in the Celestial look: HUD goal line (moon medallion of the Long Count, turning glyph ring, the gold rule that draws in with a glint, rising text), key hints as gem buttons (Tab: Journal, M: Palace Map), the Suspicion meter (the watching-sun crest, a gliding Star Gold → Ember → Rose Dawn bar, a breathing glow), the interact prompt (diamond keycap, veil tag, Ember-ease pop), the conversation screen (veil text box and name plate, portrait before the kit's turning orbits, gem replies and buttons that rise in, History on the Relic parchment), the dance screen `UI_Dance` (star-gold lanes, gem notes that light near the line, ring targets that flare and burst on a hit, Rose Dawn misses); menu `Ashes > UI > Build Celestial Everyday UI`; Edit Mode 244/245, Play Mode 30/30 (4 new `CelestialEverydayPlayModeTests`). Step 9: the kit page's 27 icons and journal book exported (rendered alone from the page's own CSS and SVG with headless Edge); Tab opens the book "What I have learned" (wax-sealed clues with glyphs, id lines and NEW, tabs, scrolling, the chapter page with moons and verse; the book opens, the ribbon drops, seals stamp); icon medallions on the HUD hints and the turns, icons on blank notice badges; menu `Ashes > UI > Build Journal Book`; Edit Mode 251/252, Play Mode 30/30. Open: MapLocation markers in Palace, the tour without stand-in backdrops on a PC with the full Palace, text speed and AI speed settings, Credits, `ScreenStack` |
| 16 | Memories + Chapter 7 confession (should) | 2 | Merve | Fri 11.12 | ⬜ NOT STARTED | | |
| 17 | 🏁 Content gate + playtest 1 | 2 | Both (Tuana runs the playtest) | Sun 13.12 | ⬜ NOT STARTED | | user sign-off |
| 18 | Art pass (palace kit, portraits, VFX) | 3 | Tuana (art, VFX), Merve (lighting) | Tue 15.12 | ⬜ NOT STARTED | | |
| 19 | Audio pass | 3 | Merve | Tue 15.12 | 🔄 IN PROGRESS | 15.12.2026 | Branch `feature/merve-audio`: Tuana's 453 SFX hooked up in code (UI, conversation, notices, map, journal, pause, reveal, dance, doors, stealth, footsteps, ambience, fire and water); 14.12: Merve's voice lines, steps, music and dance songs in the game; listening test and `AM_Main` next; 15.12 (`feature/merve-polish`, polish list B): music by place (outside, Crimson Zenith, dancers' room), sunrise and story-video cues, Settings tabs with Music, Sound effects and Voices sliders (PlayerPrefs, no mixer yet); 15.12 (polish list C): Epilogue tracks (Desert Vow, credits theme), the gift dress legs, the Chapter 4 tail to the Temple of the Last Spring, Crimson Zenith doors, the Chapter 7 ending (glowing embers, "Rise Again", dawn); 15.12 evening (polish list D and Merve's 20:45 changes): benches, gossip clues, fog, candles by day, her BGM outside and in the temples, no dancers' room music, a fuller Throne Hall and nobles inside the palace; 15.12 late evening (playtest): benches from the title menu, fire crackle, desert theme at the spring, gap-free music, Audio Mixer AM_Main, the gift dress without feet; listening test next |
| 20 | Tuning, playtest 2, red-team pass | 3 | Both (Tuana runs playtest 2) | Wed 16.12 | ⬜ NOT STARTED | | |
| 21 | Credits, disclosure, licenses, prompt log | 3 | Tuana (credits, licenses) + Merve (prompt log, headers) | Thu 17.12 | ⬜ NOT STARTED | | |
| 22 | 🏁 Windows build | 3 | Merve | Sat 19.12 | IN PROGRESS | ZIP verified locally. Clean-PC playthrough pending. | final |

---

# STAGE 1: PROTOTYPE (Weeks 1–2 · 09.11 – 22.11)

## PHASE 0: Project Setup & Test Scene
**Objective:** A Unity 6.3 LTS (6000.3.27f2) HDRP project both team members open, with `Test`, `Title` and `Palace` scenes that run. Replaces the Unreal Engine 5.8 project (10.11–16.11.2026), which stays in Git history.
**Depends on:** none.

**Tasks:**
- ✅ [WRITE] Merve (17.11.2026): update every document for Unity and the two-person team (GDD, docs, work plan, README, issues); course name Game Design Studio-III.
- [REPO] Remove the Unreal project files from `main` in a feature branch (`Ashes.uproject`, `Source/`, `Content/`, `Config/`, `Plugins/`; they stay in Git history; optionally tag the last Unreal commit `unreal-version`); Unity `.gitignore` (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`, `.vs/`, `Secrets/`, `Assets/StreamingAssets/LLM/`) and `.gitattributes` (Git LFS for models, textures, audio, video and fonts, lockable; Unity Smart Merge for `.unity` / `.prefab`).
- [EDITOR] Merve: Unity Hub → New project → **High Definition 3D** template, editor 6000.3.27f2, in the repository folder; Project Settings → Editor: Asset Serialization **Force Text**, Version Control **Visible Meta Files**.
- [EDITOR] Packages: Input System, Cinemachine, AI Navigation, Timeline, TextMeshPro (uGUI), Newtonsoft Json (`com.unity.nuget.newtonsoft-json`), Visual Effect Graph, Unity Test Framework.
- [EDITOR] Create `Assets/_Project/` (folders from `design.md` section 10), the `Test` scene (floor, walls, a ramp, night sky, NavMesh Surface), an empty `Title` and an empty `Palace`; add them to the Build Profile; `Test` opens first.
- [C#] Assembly definitions `Ashes` (runtime), `Ashes.Editor`, `Ashes.Tests.EditMode` so Edit Mode tests run **(derived)**.
- [TOOLS] Choose and install an MCP bridge for the Unity editor so the AI agent can reach the editor (`.mcp.json`); confirm it on both PCs.
- [EDITOR] Tuana: install Unity 6000.3.27f2 with Windows Build Support, clone with Git LFS, open the project; run `Tools/GetLocalLLM.ps1`.
- [TOOLS] `Tools/GetLocalLLM.ps1` downloads into `Assets/StreamingAssets/LLM` (was `ThirdParty/LLM` in the UE era).
- ✅ [WRITE] Task board: GitHub Projects board started (Merve keeps it).

**Deliverable:** `main` opens the Unity project and the `Test` scene plays with no errors on both PCs.
**Verification Gate:** Open the project on both PCs, press Play in the `Test` scene, the Console shows no errors, and the Test Runner runs (0 tests is fine). ✋ Confirm with the user before the next phase.

---

## PHASE 1: Player Movement & Camera
**Objective:** Sahra walks and runs in third person with an orbit camera.
**Depends on:** Phase 0.

**Tasks:**
- [EDITOR] Input Actions asset `IA_Ashes`: action maps Exploration (`Move`, `Look`, `Run`, `Interact`, `OpenJournal`, `Pause`), Conversation, Cutscene, Dance, UI (keys in `technical_design.md` section 5); no jump.
- [C#] `PlayerMovement` on a `CharacterController`: walk 2.2 m/s, run 4.5 m/s (Shift), `IsRunning`, `SetGameplayInputEnabled`; `PlayerInputRouter` enables the action maps.
- [EDITOR] `P_Sahra` with a licensed base model or placeholder capsule + `AC_Sahra` (idle, walk, run).
- [EDITOR] Cinemachine third-person camera (distance 3.5 m, shoulder offset 0.5 m right / 0.6 m up, pitch −60° to +25°, FOV 80°; recorded in `technical_design.md` section 3).

**Deliverable:** `P_Sahra` moving in the `Test` scene.
**Verification Gate:** In Play Mode, W A S D walks at about 2.2 m/s, Shift runs at about 4.5 m/s, mouse orbits the camera, no jump. ✋ Confirm with the user.
**UE era (history):** done 10.11.2026, PR #26.

---

## PHASE 2: Interaction System (E: Talk)
**Objective:** Pressing E near a highlighted character starts a conversation event.
**Depends on:** Phase 1.

**Tasks:**
- [C#] `Interactor` (`Physics.OverlapSphere` on a 0.1 s coroutine, not every frame, radius 2 m, in front of Sahra, nearest wins) + `IInteractable` interface; events `FocusChanged` and `Interacted`.
- [UI] "E: Talk" prompt as a world-space canvas (`UI_InteractPrompt`, placeholder style: Old gold frame, Night plum panel, Moon cream text).
- [EDITOR] Placeholder `P_Zafir` (capsule or mannequin with `TalkableNPC`) in the `Test` scene.

**Deliverable:** E on the placeholder Zafir logs "Start scene: Zafir" to the Console and disables movement.
**Verification Gate:** Walk up to Zafir, prompt appears, E starts the event, walking away hides the prompt. ✋ Confirm with the user.
**UE era (history):** done 10.11.2026, PR #27.

---

## PHASE 3: LLM Provider (Built-in Model + Fallback)
**Objective:** One request to the built-in AI model is answered in the Console; when the model is off or too slow, a fallback line answers instead (decided 10.11.2026: the model ships inside the game, no API key).
**Depends on:** Phase 0 (can run in parallel with Phases 1–2).

**Tasks:**
- [C#] `ILLMProvider`, `OpenAICompatibleLLMProvider` (`UnityWebRequest` with async/await, streamed with `DownloadHandlerScript`, soft limit 6 s, hard limit 20 s in the build / 60 s in the editor, request aborted on timeout so the server stops; built-in server or optional external endpoint), `OfflineLLMProvider` (returns a canned JSON).
- [C#] `LocalModelService` starts / stops the bundled llama-server with `System.Diagnostics.Process` (hidden, free port, killed when the game quits), `SO_AISettings`, AI mode Online / Offline in `GameManager` with automatic fallback; debug menu `Ashes/Debug` (Test LLM, Start / Stop / Status).
- [TOOLS] `Tools/GetLocalLLM.ps1` downloads the pinned llama.cpp b12138 (Vulkan) and Qwen3.5-4B Q4_K_M with SHA-256 checks into git-ignored `Assets/StreamingAssets/LLM` (or `ASHES_LLM_DIR`).
- ✅ Provider and model chosen (10.11.2026): built-in model, free, no key (GDD 8.4).
- [TEST] Speed on the stronger PC (target: first words within 4 s on average in a build); the laptop (RTX 3050 Ti 4 GB) gets 7–12 tokens/s on the GPU, ~9 tokens/s on the CPU (`ASHES_LLM_DEVICE=none`).

**Deliverable:** Test LLM sends Zafir's test prompt and logs the JSON reply; with the model stopped it logs a fallback reply.
**Verification Gate:** Model running → valid JSON reply; Stop the model → fallback reply, no freeze; no internet needed. ✋ Confirm with the user.
**UE era (history):** done 11.11.2026, PR #29.

---

## PHASE 4: Prompt Builder, Validator, Lore Bible and Zafir's Card
**Objective:** Requests are built from the five parts and every reply is validated and clamped.
**Depends on:** Phase 3.

**Tasks:**
- [WRITE] Merve (Tuana reviews): lore bible (~600 words, hand-written); Zafir's character card (with the line on when he turns cold or angry, from the 03.11 test, and `Pronouns`); Chapter 1 scene card with beats and turn limit 11 (all cards drafted in the Master Lore doc).
- [C#] Data classes `CharacterCard`, `SceneCard`, `ClueData`, `FallbackLine`, `OfflineNode`, `BarkData`, `DanceChart`, `CutsceneLine`, `LoreBible` and the ScriptableObjects `SO_Characters`, `SO_Scenes`, `SO_Clues`, `SO_FallbackLines`, `SO_OfflineTrees`, `SO_Barks`, `SO_DanceCharts`, `SO_Cutscenes`, `SO_LoreBible` in `Assets/_Project/Data`.
- [C#] Editor CSV importer: `Assets/_Project/Data/CSV/<Table>.csv` → ScriptableObject (menu `Ashes/Data/Import`), and a data check that reports duplicate ids, references to missing rows and empty required fields (menu `Ashes/Data/Validate`).
- [C#] `PromptBuilder` (card, lore, scene, state words, clue hints, last 8 turns + new line; static prompt parts first so the server can reuse its cache).
- [C#] `ResponseValidator`: JSON parse with Newtonsoft Json (also inside code fences), 1 silent retry, emotion whitelist with fallback, 80-word limit, `off_topic`, spoiler keywords with unlock chapter (regenerate once), safety word list (placeholder), delta clamp, beat / clue ids only; strips `*` and `_`.
- [TEST] Edit Mode tests: valid JSON, broken JSON, unknown emotion, +50 Trust clamped to +8, over-long reply, free-sentence beats, spoiler / safety, prompt order / secrets / history, clue hints.
- [DATA] Merve: Chapter 1 texts word for word (lore bible, Zafir card, `Ch1_ZafirKeyScene` with 11 turns, 6 clues, fallback lines) as CSV, imported into the ScriptableObjects; debug menu Talk to Zafir talks through the real prompt and validator.

**Deliverable:** Console conversation with Zafir through the real prompt; all Edit Mode tests green.
**Verification Gate:** Test Runner → Edit Mode all green; the 5 lines from GDD 12.4 pass again through the model; reply times measured. ✋ Confirm with the user.
**UE era (history):** done 11.–12.11.2026 (8, then 9 Automation tests green), PR #35, played by Merve 13.11.

---

## PHASE 5: Conversation UI + Chapter 1 Zafir Scene
**Objective:** Talking to Zafir in the `Test` scene uses the real conversation screen, online and offline.
**Depends on:** Phases 2 and 4.

**Tasks:**
- [UI] Tuana (style): `UI_Conversation` per `design.md` (dialogue panel, small portraits, hint line, large portrait, 3 reply buttons, 200-character input, Send, turns left) with placeholder portraits, in uGUI + TextMeshPro.
- [C#] Merve: `ConversationView` logic: portrait swap (emotion → `T_Portrait_<Name>_<Emotion>` if it exists, else a placeholder colour), typing indicator ≥ 0.4 s, input cut at 200 with a warning text, 1 / 2 / 3 picks (typed into the empty box or clicked), Send, Leave; the `reply` field shown word by word while the model writes it.
- [C#] Merve: turn counter and simple end at the turn limit (11 for Zafir) in a minimal `SceneDirector` (full Director comes in Phase 7); E on a `TalkableNPC` with a card + scene opens the screen; prompt warm-up when the scene opens; `OfflineLLMProvider` with the fallback pick order.
- [AUDIO] Merve: UI sounds (CC0): click, reply picked, typing, new clue; licenses in `Docs/Production/Licenses.md`.
- [WRITE] Merve: Chapter 1 fallback lines for Zafir (full offline trees and 142 fallback lines are in the Master Lore doc; the tree walker is built in Phase 7).

**Deliverable:** A playable Zafir conversation from E to the 11th turn.
**Verification Gate:** Play online: type, pick suggestions, portrait changes, fallback on timeout. With the model stopped: every turn answers with a fallback line and the scene can still be left. ✋ Confirm with the user.
**UE era (history):** done 11.11.2026 (PR #31); 11-turn scene played by Merve 13.11.

---

## PHASE 6: 🏁 Unity Prototype Gate (Sun 22.11)
**Objective:** Confirm the core loop works in Unity before content.
**Depends on:** Phases 0–5.

**Tasks:**
- Both: play the `Test` scene end to end, online and offline.
- Carry over the 8 fixes from the Unreal playtest of 13.11.2026 (see `PROGRESS.md`): prompt order for speed, scene facts, plainer speech, 3 suggestions, beat-name slips, warm-up, offline choices-only.
- ⚠️ Early warning check (GDD 13.5): do the character's first words take over 4 s on average to appear (measured in a build on Merve's laptop, not in the editor), or under 90% valid JSON? If yes → offline mode becomes the default and the side characters and the Chapter 7 confession use their pre-written trees and lines.
- ⚠️ ~~HDRP check~~ Switched to URP on 18.11.2026 (Merve), so this check became: does the `Test` scene hold 30 fps on the 4 GB laptop with the model running?
- Update this tracker, `PROGRESS.md` and the task board.

**Deliverable:** Signed-off Unity prototype; risk decisions recorded in Notes.
**Verification Gate:** User plays the prototype and confirms. ✋

---

# STAGE 2: FULL GAME (Weeks 3–5 · 23.11 – 13.12)

> Weeks 3–4 build every system and prove it on Chapter 1. Week 5 adds content only.

## PHASE 7: Scene Director & Relationship Values
**Objective:** Every scene ends by goal or by turn limit, and values change within their limits.
**Depends on:** Phase 6.

**Tasks:**
- [C#] Merve: `SceneDirector` state machine: Intro → FreeTalk → Nudge (2 turns left or 3 stalled) → Resolve / ForcedClose → NextChapter; Caught at Suspicion 100.
- [C#] Merve: `NPCBrain` with Trust 20 / Affection 10 (±8), Favor 30 (±6), Suspicion 10 (+10 / −5); unlocks Trust 30, 50, 60 (romance route), Affection 40, 60, Favor 60, Suspicion 100; value-to-word bands for the prompt; route (romance / comrade).
- [C#] Merve: turn limits per scene (Zafir 11, Vashir 7, others 5); forced beats for `Ch6_VashirTrap`; `ClosingRomance` field in `SceneCard` (proposed).
- [C#] Merve: offline mode: `OfflineNode` / `SO_OfflineTrees` tree walker in `OfflineLLMProvider`, `FallbackLine` / `SO_FallbackLines` with the pick order (scene + beat + emotion → clue → scene → any; never the same line twice in a row).
- [DATA] Merve: enter the Master Lore cards, scenes, hint lines, nudge notes, 142 fallback lines and the offline trees as CSV and import them.
- [C#] Merve: log the time to the first words (the GDD 13.5 early warning number).
- [TEST] Edit Mode tests for transitions, thresholds and offline trees (every key-scene path reaches its required beats).

**Deliverable:** The Zafir scene resolves with full or weaker outcome, online and offline; hints instead of numbers.
**Verification Gate:** Reach the goal → Resolve; stall → Nudge; hit the limit → Forced close; with the model stopped the Chapter 1 tree reaches `uneasy_truce`; tests green. ✋ Confirm with the user.

---

## PHASE 8: Open Palace Grey-Box & Day / Night Flow
**Objective:** The whole palace is explorable and a chapter runs Day → Night → Key scene → Next day.
**Depends on:** Phase 7.

**Tasks:**
- [EDITOR] Merve: grey-box (ProBuilder) the Garden of Dusk hub (running fountain) + 5 rooms at about 60 × 30 m in the `Palace` scene (see `level-design.md` sections 3 and 13), the practice room, the servants' passage behind the King's Chamber curtain, the Garden of Dawn, the locked City Gate and the temple path; stairs to the Rooftop; player spawn and checkpoint in the Dancers' Quarters; King's Chamber as a `P_RestrictedZone`; rooms as prefabs; NavMesh Surface baked.
- [EDITOR] Merve: mark hiding spots (curtains, lattice screens, alcoves), eavesdrop stops and chapter spawn points (`NPCSpawnPoint` with chapter and phase) in the grey-box, even before they work.
- [C#] Merve: `DayNightManager` and `GameManager`: chapters 1–7, phases of the day (Day, Night, KeyScene, Ending), checkpoint save at chapter start (`SaveSystem`, JSON), spawn points per chapter and per phase, chapter dressing (moon, lanterns, banners, blossoms); Continue loads the save.
- [C#] Merve: nightfall trigger: when the required clues are found or the player chooses "Go to perform" (*proposed*), a bell rings and the goal line switches to "Perform in the Throne Hall"; lighting switches to night (URP sun Directional Light, a night skybox material, ambient colors and a night Volume profile).

**Deliverable:** Walk the whole palace; Chapter 1 phases advance with placeholder triggers.
**Verification Gate:** Every room except the King's Chamber and the City Gate is reachable; Day → Night → Key scene → in-engine ending → Chapter 2 card works; quit and Continue returns to the checkpoint. ✋ Confirm with the user.

---

## PHASE 9: Clues & Rumor Journal
**Objective:** Talking gives clues, clues open topics and the key scene.
**Depends on:** Phase 8.

**Tasks:**
- [C#] Merve: `ClueData` / `SO_Clues` and `ClueJournal`: accept a clue only if the NPC holds it this chapter; ignore duplicates; "requires clue" links (e.g. Aisha in Chapter 3); gate for the key scene (3 of 6; none in Chapters 6–7); clue → extra suggested reply and prompt hint for later NPCs.
- [C#] Merve: `clues` in the LLM JSON is checked by the validator (Phase 4); offline nodes give clues directly.
- [UI] Tuana (art) + Merve (logic): `UI_RumorJournal` (Tab): chapter question, found clues with speaker, "?" slots, conversation log, memories; "New clue" toast.
- [DATA] Merve: enter the 36 clues from the Master Lore doc (ids `ch<N>_<who>_<what>`, journal text, topic text, prompt hint); Chapter 1 cards for Nura, Aisha, Omar, Tariq, Idris and Ilyas; place Chapter 1 clue holders and ambient NPCs.
- [TEST] Edit Mode tests: rejected unknown clue, duplicate, gate opens at the required count, required-clue link.

**Deliverable:** Chapter 1 day: gather 3 clues, Zafir opens up.
**Verification Gate:** Zafir refuses with 2 clues and talks with 3; journal shows the right entries online and offline. ✋ Confirm with the user.

---

## PHASE 10: Guards, Hiding Spots & Eavesdropping
**Objective:** Patrols make moving around tense, and sneaking earns information.
**Depends on:** Phase 8 (built first in the `Test` scene, then placed in `Palace`).

**Tasks:**
- [C#] Merve: `GuardAI` with a `NavMeshAgent`: waypoint route with timed stops (loop 20–40 s, stops 3–5 s, *proposed*); Patrol → Notice → Patrol; view cone 70° (35° half-angle) / 9 m with a line-of-sight raycast every 0.2 s; no chasing.
- [C#] Merve: `SuspicionMeter`: +12/s running in view, +20/s restricted room in view, −5/s out of view; dance and Vashir add to the same meter; Caught at 100 → restart at checkpoint.
- [C#] Merve: `HidingSpot` (E to enter / leave; Sahra is not seen by guards) and `EavesdropZone` (hear the whole ~10 s exchange unseen → authored clue; seen → exchange stops).
- [UI] Eye icon in `UI_HUD`, hiding-spot prompt; Tuana: hiding-spot glow material.
- [EDITOR] Merve: `P_Guard`, `P_HidingSpot`, `P_EavesdropZone`; Chapter 1: the garden patrol guard and the Guard Post guard who meets him at the lattice screen stop (eavesdrop `ch1_guards_blade`); routes and spots.
- [AUDIO] Merve: footsteps on stone, cloth, guard steps, curtains; the palace ambience loop.

**Deliverable:** Chapter 1 day with guards, one hiding route and one eavesdrop clue.
**Verification Gate:** Run past a guard → Suspicion rises → restart at 100; hide → the guard walks past; eavesdrop → clue added. ✋ Confirm with the user.

---

## PHASE 11: Nightly Dance Minigame
**Objective:** The night performance is a short, readable rhythm game that feeds Favor, Suspicion and clues.
**Depends on:** Phase 6 (built in the `Test` scene; Merve writes the code and picks the song, Tuana makes the chart, the dance animations and `UI_Dance`).

**Tasks:**
- [C#] Merve: `DanceMinigame` + `DanceGrader`: note chart from `SO_DanceCharts` (entry `Night1`...), timing from `AudioSettings.dspTime` with the song started by `AudioSource.PlayScheduled`, Dance action map active, 4 lanes (← ↑ ↓ →, *proposed*), 0.25 s windows, accuracy; > 80% → +10 Favor + reward; 40–80% → nothing; < 40% → +10 Suspicion; pause support.
- [UI] Tuana: `UI_Dance`: lanes, hit feedback, end result with reward or warning.
- [ART] Tuana: Sahra's dance loop and 4 move clips (`AN_`, licensed or Mixamo on the Humanoid rig) in `AC_Sahra`; Merve: Throne Hall audience placement.
- [AUDIO] Merve: Night 1 song (royalty-free), BPM noted, license added; Tuana: chart entry `Night1` (30 s) in sync with the song.
- [DATA] Night 1 reward clue `ch1_nobles_doors` (from the `SO_Barks` dance gossip).
- [TEST] Edit Mode test for grading.

**Deliverable:** Night 1 dance in the Throne Hall.
**Verification Gate:** Play well → Favor hint + reward clue; play badly → Suspicion; notes stay in sync with the music. ✋ Confirm with the user.

---

## PHASE 12: ⚠️ Chapter 1 Complete + Risk Check (Sun 06.12)
**Objective:** Chapter 1 is the full loop, and real numbers decide what stays.
**Depends on:** Phases 9, 10 and 11.

**Tasks:**
- Play Chapter 1 end to end: Day (clues, guards, eavesdrop, Do 1) → Night (dance) → tail Zafir to the fountain and take his knife (Do 2, stealth, Merve 18.11) → Zafir key scene with the knife in Sahra's hand → in-engine ending.
- [C#] Test harness (editor window or debug menu) and first red-team run (50 lines per character: off-topic, jailbreak, spoiler, rude); LLM judge flags spoilers and broken voice.
- Measure tokens per playthrough and average time to the first words.
- Decide: memories + generated Chapter 7 confession in or out; 10 or 5 ambient NPCs.
- ⚠️ Early warnings (GDD 13.5): first words over 4 s on average (build) or under 90% valid JSON → smaller model or shorter replies; side characters fall back to their offline nodes more often. Chapter 2–6 data not entered → apply the cut order. Palace still grey-box → custom models cut.

**Deliverable:** Playable Chapter 1, red-team report, decisions in Notes and `PROGRESS.md`.
**Verification Gate:** User plays Chapter 1 and confirms the loop is fun; decisions confirmed. ✋

---

## PHASE 13: Chapters 2–6 Content
> Rewritten 12.11.2026 for the 7-chapter story. Day-by-day tasks are in `Docs/Production/workplan/index.html`; who is where per chapter is in `level-design.md` sections 4–9.
**Objective:** Chapters 2–6 each have their day (main quest, 2 "do" objectives, 6 clues), night and key scene, and end in-engine.
**Depends on:** Phase 12.

**Tasks:**
- [DATA] Merve: enter Vashir's card and the minor characters' cards; scenes `Ch2_ZafirRehearsal`, `Ch3_VashirAudience`, `Ch3_ZafirFountain`, `Ch4_ZafirKnife`, `Ch5_ZafirRooftop`, `Ch6_VashirTrap`; clues, barks and offline trees for Chapters 2–6 (all in the Master Lore doc).
- [EDITOR] Merve: NPC spawn points per chapter and phase; guard routes per chapter (extra guard at the Dancers' Quarters in Chapter 2, King's Chamber door guard in Chapter 3, City Gate guard at night in Chapter 4, doubled guard in Chapter 5, emptied corridors in Chapter 6); eavesdrop stops; ambient NPC spots; chapter dressing (moon, fewer lanterns in Chapter 3, banners from Chapter 4, plum blossoms in Chapter 5).
- [C#] Merve, Chapter 2: the search at the afternoon bell; 3 knife hiding places (`P_KnifeHidingPlace`, Do 1); Zafir lifts the knife; the closing line depends on the hiding place; Guard Post eavesdrop (Do 2).
- [C#] Merve, Chapter 3: King's Chamber door scouting with Zafir's scripted save (Do 1); Ilyas leaves at the dusk bell (Do 2); Vashir's audience (7 turns, Favor 60 invitation, Suspicion from conversation; the late invitation through Nura below 60); private dance in the King's Chamber; Zafir at the fountain (jealousy beat).
- [C#] Merve, Chapter 4: the anklet replaces the cord on Sahra's model (morning, the king's servant); tail Zafir to the City Gate at the midnight bell (`Follower`, Do 1); find Omar (Do 2); key scene in the practice room with the knife at his throat (Trust 50).
- [C#] Merve, Chapter 5: the king's servant follows Sahra (shake off, corner, fixed 3-line exchange, Do 1); nobles' eavesdrop in the Throne Hall (Do 2); the duet; rooftop key scene (Affection 60 confession); the mended cord replaces the anklet.
- [C#] Merve, Chapter 6: plan checks (servants' passage, City Gate, guard change, Do 1); no key-scene gate; solo dance in the King's Chamber (fixed outcome, Do 2); the trap (`Ch6_VashirTrap`, 7 turns, forced beats, lines saved as Zafir's memories); `TL_Trap` (Tuana) for the fall.
- [C#] Merve: `BarkSpeaker` and `P_AmbientNPC` (about 10, `SO_Barks`).
- [AUDIO] Merve: dance songs for nights 2–6 (33, 36, 39, 42, 45 s), or one song at rising tempo (cut order 3); bells (nightfall, afternoon, dusk, midnight). Tuana: dance charts for nights 2–6.
- [ART] Tuana: looks and portraits for Vashir, Nura, Idris and the 4 minor characters (placeholders first); the anklet and the mended cord.

**Deliverable:** Chapters 1–6 in sequence.
**Verification Gate:** Play Chapters 1–6 online and offline; get caught once on purpose to see the restart; Chapter 6 cannot be lost. ✋ Confirm with the user.

---

## PHASE 14: Cutscene System, 2D Parts + Chapter 7 Spirit Walk
**Objective:** The story plays from Prologue to Epilogue, including the Chapter 7 spirit walk.
**Depends on:** Phase 12 (in parallel with Phase 13).

**Tasks:**
- [C#] Merve: visual-novel cutscene player `CutsceneView` / `UI_Cutscene` (background, speaker, text, Space to advance via the Cutscene action map) reading `SO_Cutscenes`, for the Prologue and the Epilogue (romance and comrade variants); Tuana makes `TL_Prologue` and `TL_Epilogue` (Timeline) for camera moves where needed.
- [C#] Merve: Chapter 7 `SpiritWalkManager` (*proposed name*): hide guards and NPCs, ghost Volume profile, 6 `P_SoulEmber` (fountain, practice room, Throne Hall, City Gate, Rooftop Terrace, King's Chamber; any order), replay the stored player line per chapter, then one confession piece (generated, else pre-written); red → gold after the 6th ember; then the Epilogue.
- [EDITOR] Merve: the ghost palace (Chapter 7 dressing, ember placement, the red glow of the Crimson Zenith over the walls).
- [VFX] Tuana: ghost Volume profile, ash rising, ember VFX (Visual Effect Graph), the red → gold fire.
- [DATA] Merve: enter the Prologue narration (8 lines), Epilogue lines (both routes), 6 ember captions and the 6-piece fallback confession (Master Lore doc).
- [ART] Tuana: 2D backgrounds (Burning Tamra, the palace gate, the Crimson Zenith), AI-assisted concepts finished by hand; chapter card art.
- [TEST] Edit Mode test: the 6 confession pieces always play.

**Deliverable:** Full story path.
**Verification Gate:** Play New Game to Credits offline; Chapter 7 plays all 6 pieces of the pre-written confession with the model stopped. ✋ Confirm with the user.

---

## PHASE 15: HUD, Menus, Chapter Cards
**Objective:** Every screen in `design.md` section 7 exists.
**Depends on:** Phases 13 and 14 (UI after the gameplay it shows).

**Tasks:**
- [UI] Tuana (art) + Merve (wiring): the `Title` scene + `UI_Title` (ember VFX over the dying sun), Settings (text speed, volume, AI mode + status line, **AI speed**: Auto / Graphics card / Balanced / Processor / Off (offline choices only); `ASHES_LLM_DEVICE` stays a developer override; the model starts after the level is loaded so it sees the real free graphics memory; Auto reads the graphics memory from `llama-server --list-devices` and picks all layers on 8 GB+, a split (`GpuLayers` ~20) on about 4 GB, processor when there is no real graphics card; lower graphics quality leaves more room for the AI; Merve 18.11), Pause (Resume, Settings, Restart Chapter, Quit), Chapter card with the chapter question (3 s), Credits.
- [UI] Exploration HUD: goal line with the 2 "do" objectives, day / night tag, eye icon, "E: Talk", hide prompt, "New clue" toast, bark bubble, Chapter 7 ember counter.
- [C#] Merve: `ScreenStack` for menus and screens; views subscribe to C# events, no polling in `Update()`.

**Deliverable:** All screens reachable through the flow.
**Verification Gate:** Walk every arrow in the `design.md` flow chart. ✋ Confirm with the user.

---

## PHASE 16: Memories + Chapter 7 Confession (should have)
**Objective:** Characters remember, and Zafir's Chapter 7 confession quotes the player's own moments.
**Depends on:** Phase 12 decision = keep; Phase 14 (spirit walk).

**Tasks:**
- [C#] Merve: summary call after each key scene (1–2 memories, max 6 per character); memories in the prompt and the Rumor Journal; the Chapter 6 lines saved as Zafir's memories.
- [C#] Merve: generated confession, one piece (1–3 sentences) per soul ember, quoting memories; pre-written 6-piece fallback.

**Deliverable:** Memories visible in the journal; Chapter 7 lines change between runs.
**Verification Gate:** Two different playthroughs give different confession pieces; offline still plays the pre-written confession. ✋ Confirm with the user.

---

## PHASE 17: 🏁 Content Gate + Playtest 1 (Sun 13.12)
**Objective:** Content complete and tested by outsiders.
**Depends on:** Phases 13–15 (16 if kept).

**Tasks:**
- Merve: make a playtest build.
- Playtest with 5 outside players (Tuana leads); watch for: lost players (which clue next? where is the next character?), patrols that feel unfair, the tail and being followed, dance difficulty, conversation pacing, broken replies, how Chapters 6 and 7 land.
- Feature freeze from here: no new features in Stage 3.

**Deliverable:** Playtest notes and a fix list.
**Verification Gate:** Full playthrough online and offline with no blocker. ✋ User sign-off.

---

# STAGE 3: POLISH (Week 6 · 14.12 – 20.12)

## PHASE 18: Art Pass
**Objective:** The palace and portraits look like the GDD.
**Depends on:** Phase 17.

**Tasks:**
- [ART] Tuana: licensed modular palace kit assembled on the grey-box (Merve lights it in URP: moonlight, lanterns); license check for educational and portfolio use.
- [ART] Tuana: final portraits if time (4–6 emotions each, 8 LLM characters), otherwise placeholders stay.
- [VFX] Tuana: fire and ember VFX (Visual Effect Graph); ghost-palace look polish; phoenix-rise VFX for the epilogue (most important effect).
- [EDITOR] Merve: URP lighting pass per chapter (moon, lanterns, the Rose red King's Chamber); level fixes from playtest 1.

**Deliverable:** Art-complete build.
**Verification Gate:** Play the palace; frame rate acceptable on the team's PCs (Game view Stats, Profiler). ✋ Confirm with the user.

## PHASE 19: Audio Pass
**Objective:** Music and SFX in place.
**Depends on:** Phase 17.

**Tasks:**
- [AUDIO] Merve: palace loop (must); romance, ghost-palace and finale loops, Chapter 6 tension music (should); loop seams checked.
- [AUDIO] Merve: fire, blades, crowd (CC0 / CC-BY); licenses in `Docs/Production/Licenses.md`.
- [AUDIO] Merve: volume setting wired to the Audio Mixer `AM_Main` (Master, Music, SFX, UI groups).

**Deliverable:** Sound-complete build.
**Verification Gate:** Listen through every scene; volume slider works. ✋ Confirm with the user.

## PHASE 20: Tuning, Playtest 2, Red-Team Pass

- [ ] 20.12.2026 — Check Sahra’s fitted dresses for swing and clipping while running, stopping and sitting in Palace. Both gowns passed the prefab run test with 15 degrees of alternating tilt. Edit Mode passed 388, Play Mode passed 39 with one skipped.

**Objective:** The game feels right and leaks nothing.
**Depends on:** Phases 18–19.

**Tasks:**
- Merve: tune values, turn limits (Zafir 11, Vashir 7, others 5), hints, clue counts, patrol timing, tail distance and dance difficulty from playtest 1.
- Tuana: second playtest.
- Merve: red-team pass: 0 spoiler leaks, at least 95% valid JSON.
- Both: fixes from playtest 2.

**Deliverable:** Tuned build and red-team report.
**Verification Gate:** Targets met. ✋ Confirm with the user.

## PHASE 21: Credits, Disclosure, Licenses, Prompt Log
**Objective:** Course paperwork complete.
**Depends on:** Phase 20.

**Tasks:**
- Tuana: credits screen: team (Merve Özal, Tuana Tuna), licensed assets, AI-assisted assets and tools; course: Game Design Studio-III.
- Tuana: `Docs/Production/Licenses.md` complete; Merve: prompt log sheet final (`Docs/Production/PromptLog.md` links it); Merve: AI-assisted headers on every C# file; `PROGRESS.md` and the tracker up to date.

**Deliverable:** Paperwork complete.
**Verification Gate:** Reviewer checklist from the pull request template passes. ✋ Confirm with the user.

## PHASE 22: 🏁 Windows Build (Sat 19.12)
**Objective:** A Windows build that always runs.
**Depends on:** Phase 21.

**Tasks:**
- Merve: File → Build Profiles → Windows → Build (Mono by default, IL2CPP if decided) to `Builds/` (git-ignored); `Assets/StreamingAssets/LLM` (llama-server + model) is copied into the build automatically; no API key anywhere; check the model starts and the fallback works if it cannot.
- Merve: test on a PC without Unity installed and without internet.
- Tuana: screenshots and a short gameplay capture for the submission.

**Deliverable:** Final Windows build, tagged release on `main`.
**Verification Gate:** Clean-machine run (no internet) from Title to Credits with the built-in model, including all 6 nights and the Chapter 7 spirit walk; once more with the model folder removed (offline trees and fallback lines). ✋ Final sign-off.

---

# APPENDIX: State-Machine Rules
1. One phase at a time per owner. Finish and verify before starting the next.
2. Commit with Git after every phase that passes its gate (feature branch → pull request → review by the other team member → merge when the `Palace` scene plays). Lock binary assets (models, textures, audio) with `git lfs lock` before editing and unlock after merge; only one person edits the `Palace` scene at a time.
3. If a phase is blocked, mark it `⏸️ BLOCKED`, write why in Notes, and ask the user.
4. Never change finished phases without writing the reason in Notes.
5. If a phase misses its target date by more than one day, apply the cut list in the Scope table before starting the next phase.

---

## Section Status
| Section | Status |
| :-- | :-- |
| Macro-stage map and goals | FILLED (17.11: 6-week plan to 19.12, Unity) |
| Scope for 6 weeks | FILLED (12.11: 7 chapters, offline trees, side characters as LLM; 17.11: URP cut option) |
| Progress tracker | FILLED (17.11: two-person owners, new targets, Phases 0–6 redone in Unity) |
| Stage 1 phases 0–6 | FILLED (17.11: Unity tasks; UE era results kept as history) |
| Stage 2 phases 7–17 | FILLED (12.11: Phases 13, 14 and 16 rewritten for 7 chapters; 17.11: Unity) |
| Stage 3 phases 18–22 | FILLED (17.11: Unity build) |
| Appendix | FILLED |
