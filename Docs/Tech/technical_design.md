# Ashes for a Goddess · Technical Design Document (technical_design.md)

> **Canonical design source:** `gdd.md`. This document turns the GDD into a concrete Unity / C# architecture. **Where this document and the GDD disagree, the GDD wins** and this document must be corrected.
> **Engine target:** Unity 6.3 LTS (6000.3.27f2), URP (Forward+; HDRP until 18.11.2026), C#, Windows standalone.
> **Course:** Game Design Studio-III. **Team (17.11.2026):** Merve Özal (level design, story and data, all gameplay code, audio, packaging) and Tuana Tuna (art, UI appearance, VFX, dance charts and animations, cutscene sequences, credits, licenses, playtests; reviews the writing).
> **Companion documents:** `level-design.md` (where things are) and `production_pipeline.md` (build order). Game data texts: the Master Lore document (single source for lore, cards, clues, barks, fallback lines and offline trees).

**Status legend:** `✅ Built` · `🟡 Partial` · `🔲 Not started` · `♻️ Built but must change`

**Source legend:** class names and their jobs come from GDD Figure 6 (Main scripts). Items marked **(derived)** are architecture details this document adds to make the GDD buildable; they are not in the GDD and can be changed freely.

**Gameplay (10.11–12.11.2026):** 7 chapters plus a 2D Prologue and Epilogue. Chapters 1–6 are each a day (main quest, 2 "do" objectives, clues into the Rumor Journal while avoiding guards, with hiding spots and eavesdropping) and a night (dance minigame to keep Sahra's cover), then a key conversation and an in-engine ending. Chapter 6 (the trap) has a fixed outcome; Chapter 7 is a spirit walk with 6 soul embers and a 6-piece generated confession. About 10 ambient NPCs give one bark each. Clues, guards and the dance are must-haves. See `gdd.md` 1 Mechanics 1–10.

**Project state (17.11.2026):** the teacher asked for Unity, so the game is remade in **Unity 6.3 LTS** (HDRP at first; **URP since 18.11.2026**, see the decision table). The Unity project is created in Phase 0 of the remake (17.11.2026); until then no Unity code exists and every "Current state" below is 🔲 for the Unity version. The Unreal Engine 5.8 version (10.11–16.11.2026: Phases 0–5 built, PRs #27, #29, #30, #31) stays in Git history; its logic (providers, prompt builder, validator, minimal Scene Director, fallback pick order, row data) is ported to C#, and its numbers and decisions carry over unchanged. Notes "(UE era)" say what existed there.

---

## 0. Meta & Conventions

### 0.1 How to read this document
Every system section uses the same structure: **GDD basis → Architecture → Class spec → Numbers & formulas → Current state → Required work.**

### 0.2 Naming Conventions
- **C# code:** PascalCase classes, methods and files, one class per file, interfaces start with `I`, private fields `_camelCase`, namespaces `Ashes.<Folder>` (`Ashes.Core`, `Ashes.Player`, `Ashes.Dialogue`, `Ashes.Gameplay`, `Ashes.AI`, `Ashes.UI`, `Ashes.Data`, `Ashes.Tests`).
- **Assets (full list in `design.md` section 9):** `P_` prefab, `UI_` UI prefab, `SO_` ScriptableObject asset, `M_` material, `SG_` Shader Graph, `T_` texture, `SM_` / `SK_` static / skinned mesh, `AC_` Animator Controller, `AN_` animation clip, `AM_` Avatar Mask **(derived)**, `VFX_` Visual Effect Graph, `TL_` Timeline **(derived)**, `IA_` Input Actions asset, `S_` sound, `F_` TextMeshPro font asset.
- **Scenes:** `Test`, `Title`, `Palace` (in `Assets/_Project/Scenes/`).
- **Data row ids:** scenes `Ch<N>_<Character><Scene>` (e.g. `Ch1_ZafirKeyScene`); clues `ch<N>_<who>_<what>` (e.g. `ch1_nura_disappears`); beats in snake case (e.g. `uneasy_truce`).
- **AI-assisted header:** every AI-assisted C# file starts with `// AI-assisted: <tool>, <date>, <what>. Reviewed by <name>.`; the reviewer name is written only when someone really reviewed it ("Reviewed by: pending" until then).

### 0.3 Tools & workflow
- **Plain C# or MonoBehaviour:** plain C# classes for the testable core: LLM HTTP client, prompt builder, response validator, value clamping, Scene Director state machine, clue journal, offline trees, dance grading, spirit walk rules, data classes (all covered by Edit Mode tests). MonoBehaviours for scene glue, level scripting, UI (uGUI + TextMeshPro), animation, guard behavior and the dance presentation. ScriptableObjects for authored data, imported from CSV.
- **AI agent:** Claude Code or Codex in the repository; an MCP bridge for the Unity editor (chosen in Phase 0 of the remake) for scenes, prefabs, ScriptableObjects and the Console; GitHub Copilot in the IDE for C#. The agent never hand-writes `.unity`, `.prefab`, `.asset` or `.meta` YAML beyond small, checked value changes.
- **Version control:** Git + Git LFS. Force Text serialization and visible meta files, so scenes and prefabs are text and merge with Unity Smart Merge (UnityYAMLMerge); models, textures, audio, video and fonts are in LFS and locked with `git lfs lock` before editing. Only one person edits the `Palace` scene at a time; rooms are prefabs so we can work on different rooms at once **(derived)**. `main` always opens and runs; feature branches `feature/<name>-<task>`, pull request, review by the other team member, merge only when the `Palace` scene plays. Never commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`, `.vs/` or `Assets/StreamingAssets/LLM/`.
- **Who touches what (17.11.2026):** Merve owns `Assets/_Project/Scripts/`, `Assets/_Project/Tests/`, `Assets/_Project/Data/` (data entry), the `Palace` scene, spawn points, routes, lighting and `Assets/_Project/Audio/`; Tuana owns `Assets/_Project/Art/`, the UI prefabs' look (`UI_`), VFX (`VFX_`), dance charts and animations, Timelines (`TL_`), `UI_Credits` and `Docs/Production/Licenses.md`.

---

## 1. Project Architecture

### 1.1 Folder layout
```
Assets/_Project/
  Scripts/
    Core/        GameManager, SaveSystem, AshesSaveData, DayNightManager, SpiritWalkManager
    Player/      PlayerMovement, PlayerInputRouter, CameraRig, Interactor, IInteractable
    Dialogue/    SceneDirector, NPCBrain, PromptBuilder, ResponseValidator,
                 ILLMProvider, OpenAICompatibleLLMProvider, OfflineLLMProvider, LocalModelService, AISettings
    Gameplay/    TalkableNPC, ClueJournal, SuspicionMeter, HidingSpot, EavesdropZone, RestrictedZone,
                 DanceMinigame, DanceGrader, BarkSpeaker, Follower, SoulEmber, NPCSpawnPoint
    AI/          GuardAI
    UI/          ConversationView, HUDView, RumorJournalView, DanceView, CutsceneView, ScreenStack
    Data/        CharacterCard, SceneCard, ClueData, FallbackLine, OfflineNode, BarkData, DanceChart,
                 CutsceneLine, LoreBible, ExplorationSettings, ConversationSettings, Enums, CsvImporter (editor)
  Tests/
    EditMode/    validator, prompt builder, clamps, Scene Director, clue gate, offline trees, dance grading, spirit walk
    PlayMode/    (where needed) interaction, guards, scene flow
  Data/          SO_Characters, SO_Scenes, SO_Clues, SO_Barks, SO_DanceCharts, SO_FallbackLines, SO_OfflineTrees,
                 SO_Cutscenes, SO_LoreBible, SO_ExplorationSettings, SO_ConversationSettings, CSV/ (source tables)
  Scenes/        Test, Title, Palace
  Prefabs/       P_Sahra, P_Zafir, P_Vashir, P_Nura, P_Idris, P_Omar, P_Ilyas, P_Tariq, P_Aisha,
                 P_KingsServant, P_AmbientNPC, P_Guard, P_HidingSpot, P_EavesdropZone, P_RestrictedZone,
                 P_NPCSpawnPoint, P_SoulEmber, P_KnifeHidingPlace, room prefabs
  UI/            UI_Title, UI_Settings, UI_HUD, UI_Conversation, UI_RumorJournal, UI_Dance, UI_ChapterCard,
                 UI_Pause, UI_Cutscene, UI_Credits, UI_InteractPrompt
  Input/         IA_Ashes (action maps Exploration, Conversation, Cutscene, Dance, UI)
  Cinematics/    TL_Prologue, TL_Trap, TL_Epilogue
  Art/           Meshes, Materials, Textures, Portraits, VFX, Animations
  Audio/         Music, SFX, Mixer (AM_Main)
Assets/StreamingAssets/LLM/  (git-ignored) built-in AI: llama-server + GGUF model, downloaded by Tools/GetLocalLLM.ps1; shipped in the build
Packages/  ProjectSettings/  (committed; never hold an API key)
Docs/
Secrets/     (git-ignored) only for an optional external endpoint key; the built-in AI needs no key
```

### 1.2 Core classes
Three layers (GDD Figure 6). Gameplay sends the chapter to Conversation AI; Conversation AI sends what to show to Presentation. Game code reaches the LLM only through `ILLMProvider`.

| Class | Kind | Responsibility |
| :-- | :-- | :-- |
| `GameManager` | MonoBehaviour (DontDestroyOnLoad) | Rules: win (end of epilogue), lose (Suspicion 100 → restart chapter at checkpoint; no lose in Chapters 6 and 7); current chapter, AI mode (Online / Offline), relationship values, memories, Sahra's lines per chapter (for Chapter 7) across scene loads; `RequestReply` always answers (model or fallback) |
| `PlayerInputRouter` | MonoBehaviour | Input System action maps (Exploration, Conversation, Cutscene, Dance, UI), UI focus, pause |
| `PlayerMovement` → `P_Sahra` | MonoBehaviour + `CharacterController` | Walk / run, hide state, dance animations, ankle item (cord / anklet / mended cord) |
| `CameraRig` **(derived)** | MonoBehaviour + Cinemachine | Third-person orbit camera over the right shoulder |
| `Interactor` | MonoBehaviour (on the player) | Finds the highlighted character or object; E starts a conversation, a bark, enters a hiding spot or uses an object |
| `IInteractable` | C# interface | Prompt text, can-interact, interact, focus on / off; implemented by talkable characters, ambient NPCs, hiding spots, the knife hiding places, plan-check objects (Chapter 6) and soul embers **(derived)** |
| `TalkableNPC` → `P_Zafir`, `P_Vashir`, `P_Nura`, `P_Idris`, `P_Omar`, `P_Ilyas`, `P_Tariq`, `P_Aisha` | MonoBehaviour + `IInteractable` | Display name, character id, scene id, "E: Talk" prompt (`UI_InteractPrompt` in world space); starts the scene on E |
| `P_KingsServant` | `TalkableNPC` (`UsesLLM = false`) | Takes the cord in Chapter 4 (in-engine), follows Sahra in Chapter 5 (`Follower`), fixed 3-line exchange when cornered |
| `P_AmbientNPC` | `TalkableNPC` (`UsesLLM = false`) + `BarkSpeaker` | One bark per chapter from `SO_Barks`, then turns away |
| `SceneDirector` | plain C# state machine + MonoBehaviour host | Conversation FSM: intro, free talk, nudge, resolve, forced close, caught; accepts beats and clues; StartScene / SubmitLine / PickSuggestion / EndScene, 1 retry then fallback, turn limit, prompt warm-up; events `LinePosted`, `ReplyReady`, `ThinkingChanged`, `TurnsChanged`, `SceneEnded` (minimal version ported from the UE era Phase 5) |
| `NPCBrain` | MonoBehaviour (one per LLM character) | Character card, relationship values, memories |
| `PromptBuilder` | static class | Assembles card, lore, scene, state, clue hints and turns into one request |
| `ILLMProvider` | C# interface | `OpenAICompatibleLLMProvider` (built-in llama-server, or an optional external OpenAI-compatible endpoint such as Ollama) and `OfflineLLMProvider` (offline trees and fallback lines) |
| `LocalModelService` | MonoBehaviour (DontDestroyOnLoad) | Starts the bundled llama-server hidden on 127.0.0.1 with `System.Diagnostics.Process` (free port, killed on `OnApplicationQuit` and with a Windows job object so it dies with the game), polls `/health`, reports Ready / Failed **(derived)** |
| `AISettings` | ScriptableObject (`SO_AISettings`) | Model folder (`ASHES_LLM_DIR` overrides), model file, port, context, device, GPU layers, timeouts, optional external endpoint; per-PC device override: user environment variable `ASHES_LLM_DEVICE` (e.g. `none` = CPU only; never committed) **(derived)** |
| `ResponseValidator` | static class | JSON, lore, spoiler, safety checks; clamps value changes; checks claimed beat and clue ids |
| `ClueJournal` | plain C# class (held by `GameManager`) | Found clues per chapter, topic unlocks, key-scene gate (3 of 6); feeds the Rumor Journal |
| `DayNightManager` | MonoBehaviour (in `Palace`) | Chapter phases Day → Night → KeyScene → Ending; nightfall trigger, lighting, NPC spawns per chapter and phase, the palace's look per chapter (moon, lanterns, banners, blossoms, Chapter 7 ghost look) |
| `SpiritWalkManager` (*proposed name*) | MonoBehaviour + plain C# rules | Chapter 7: 6 soul embers, memory replay, one confession piece per ember (generated, else pre-written), red → gold at the end |
| `DanceMinigame` + `DanceGrader` | MonoBehaviour + plain C# | Nightly rhythm game timing (MonoBehaviour) and grading (plain C#); result → Favor, Suspicion, reward clue |
| `HidingSpot` / `EavesdropZone` → `P_HidingSpot` / `P_EavesdropZone` | MonoBehaviour (trigger collider) | Invisible-to-guards spots; timed overheard exchanges that award clues |
| `SuspicionMeter` **(derived)** | MonoBehaviour (on the player) | One Suspicion value fed by guards, Vashir and the dance; Caught at 100; disabled in Chapters 6 and 7 |
| `BarkSpeaker` **(derived)** | MonoBehaviour | Picks the bark row for the current chapter; shows it as a one-line bubble for 3 s (*proposed*) |
| `Follower` **(derived)** | MonoBehaviour + `NavMeshAgent` | Chapter 4: Zafir's tail path with look-back points; Chapter 5: the king's servant follows Sahra and loses her when line of sight breaks for about 3 s (*proposed*) |
| `GuardAI` → `P_Guard` | MonoBehaviour + `NavMeshAgent` | Patrol and notice with a view-cone check and a line-of-sight raycast |
| `SoulEmber` → `P_SoulEmber` | MonoBehaviour + `IInteractable` | Chapter 7 pickup; tells `SpiritWalkManager` which chapter's memory to replay |
| `HUDView`, `ConversationView`, `RumorJournalView`, `DanceView` | MonoBehaviour (uGUI + TextMeshPro) | Presentation; portrait swap by emotion inside `ConversationView` (fields as in the UE era widget: name, dialogue scroll and text, thinking text, turns text, 3 reply buttons, input box, send and leave buttons, portrait, emotion text) |

---

## 2. Core Types & Data
### 2.1 Enums
| Enum | Values | Used by |
| :-- | :-- | :-- |
| Chapter number **(derived)** | `int` 0–8 (0 Prologue, 1–7 chapters, 8 Epilogue) in the data classes; a `ChapterId` enum is optional | `GameManager`, `SceneDirector`, `SO_*` |
| `DirectorState` | Intro, FreeTalk, Nudge, Resolve, ForcedClose, Caught, NextChapter | `SceneDirector` |
| Emotions (per card, `string[]` in `CharacterCard`) | Zafir: neutral, teasing, tender, jealous, cold, angry. Vashir: serene, curious, pleased, suspicious, wrathful. Nura: neutral, amused, sharp, wary, sad. Idris: neutral, stern, wary, troubled. Minor characters: per card (Master Lore, Character Cards) | `NPCBrain`, `ResponseValidator`, `ConversationView` |
| `GuardState` | Patrol, Notice (simplified: no chase; Caught comes from the Suspicion value) | `GuardAI` |
| `DayPhase` | Day, Night, KeyScene, Ending | `DayNightManager`, `GameManager` |
| `DanceGrade` | Great (> 80%), Fine (40–80%), Poor (< 40%) | `DanceGrader` |
| `AIMode` | Online, Offline | `GameManager`, `UI_Settings` |
| `RoomId` **(derived)** | DancersQuarters, GardenOfDusk, GuardPost, CityGate, ThroneHall, KingsChamber, RooftopTerrace | `DayNightManager`, `RestrictedZone`, `NPCSpawnPoint` |
| `ClueSource` | Talk, Eavesdrop, Do, DanceReward | `ClueData`, `ClueJournal` |
| `Route` **(derived)** | Romance, Comrade (from Zafir's Affection) | closing lines, Chapter 7, Epilogue |

### 2.2 Data classes & ScriptableObjects
> Data classes live in `Assets/_Project/Scripts/Data/` as `[Serializable]` C# classes held in lists inside ScriptableObjects (`SO_` assets in `Assets/_Project/Data/`), imported from CSV by an editor importer, so adding a row only needs a new CSV line and a reimport. Texts come from the Master Lore document; Merve enters them. (UE era: the same fields existed as `F...Row` structs in DataTables; field names carry over.)

| Class / Asset | Fields | Rows | Used by |
| :-- | :-- | :-- | :-- |
| `CharacterCard` / `SO_Characters` | DisplayName, Pronouns, Voice, Wants, Fears, SpeechRules, Knows, MustNotSay, Secrets (`ChapterSecret`: chapter, text), Emotions, FallbackEmotion, TurnLimit, Values (`RelationshipValueDef`), SpoilerKeywords (`SpoilerKeyword`: keyword + UnlockChapter, 0 = never), UsesLLM | 8 LLM characters (Zafir, Vashir, Nura, Idris, Omar, Ilyas, Tariq, Aisha) + the king's servant (UsesLLM false) | `NPCBrain`, `PromptBuilder`, `ResponseValidator` |
| `RelationshipValueDef` | Name (Trust / Affection / Favor / Suspicion), start, max increase per turn, max decrease per turn, thresholds with unlock ids | — | `NPCBrain`, `ResponseValidator` |
| `SceneCard` / `SO_Scenes` | Chapter, Place, Time, GoalText, Beats (`BeatDef`: id, rule, required), TurnLimit, Characters, Opener, ClosingFull, ClosingWeaker; **proposed new field** `ClosingRomance` (route line) | 8: `Ch1_ZafirKeyScene`, `Ch2_ZafirRehearsal`, `Ch3_VashirAudience`, `Ch3_ZafirFountain`, `Ch4_ZafirKnife`, `Ch5_ZafirRooftop`, `Ch6_VashirTrap`, `Ch7_ZafirConfession`; plus a short general scene per chapter for the side characters (*proposed*) | `SceneDirector`, `PromptBuilder` |
| `ChapterData` / `SO_Chapters` **(derived, proposed)** | Chapter, title, verse, question, required clue count (3; 0 in Chapters 6–7), Do 1 and Do 2 text, dance chart id, key scene ids, moon | 7 | `ClueJournal`, `DayNightManager`, `HUDView`, `UI_ChapterCard` |
| `LoreBible` / `SO_LoreBible` | ~600-word text | 1 | `PromptBuilder` |
| `LLMResponse` | `reply`, `emotion`, `gesture`, one `<value>_delta` per relationship value of the card (Zafir: `trust_delta`, `affection_delta`; Vashir: `favor_delta`, `suspicion_delta`), `beats[]`, `suggestions[3]`, `off_topic`, `clues[]`; parsed by `ResponseValidator` with Newtonsoft Json (`JObject`, generic deltas), stored as a `Deltas` dictionary | — | `ResponseValidator`, `SceneDirector` |
| `Memory` | Character, text, chapter, player line (for Chapter 7) | max 6 per character | `NPCBrain`, `SpiritWalkManager` |
| `FallbackLine` / `SO_FallbackLines` | Character, Type (`Content` = offline answer, `Hesitate` = evasive line for online failures), Scene or "any", Beat, Emotion, Clue (later), Line with [gestures], AIAssisted; pick = character, scene, pushed beat else "any", current emotion preferred, no repeat in a row. Data (UE era): 7 Content rows (Chapter 1) + 54 evasive rows for 8 characters | 142 (Zafir 53, Vashir 22, side characters 67) | `OfflineLLMProvider` |
| `OfflineNode` / `SO_OfflineTrees` | Scene, node id, 3 replies (text, next node, value changes, beats, clues), character line, emotion, stand-in line when a beat rule fails | 7 key-scene trees + 34 side-character nodes (24 clue, 10 small talk) + 12 topic and repeat-visit lines | `OfflineLLMProvider` |
| `BarkData` / `SO_Barks` (new 11.11) | NPC, chapter, line; eavesdrop rows: speakers, lines, clue id; dance gossip rows: line, clue id | 60 barks (10 ambient NPCs × Chapters 1–6) + 7 eavesdrops + 3 dance-reward gossips | `BarkSpeaker`, `EavesdropZone`, `DanceMinigame` |
| `CutsceneLine` / `SO_Cutscenes` | Part, background, speaker, line, route | Prologue (8 lines), Epilogue (romance and comrade variants), 6 ember captions, the 6-piece fallback confession | `CutsceneView`, `SpiritWalkManager` |
| `ClueData` / `SO_Clues` | Id, chapter, holder (character id or source object), source (`ClueSource`), journal text, topic text (suggested reply), prompt hint, requires clue (e.g. `ch3_aisha_one_lie` needs `ch3_guards_sent_away`); the holder's prompt gets the hints of its talk clues | 36 (6 per palace chapter) | `ClueJournal`, `PromptBuilder`, `ResponseValidator` |
| `DanceChart` / `SO_DanceCharts` | Night, song (`AudioClip`), BPM, tempo multiplier, length 30–45 s, notes (beat, lane 1–4), reward clue, FixedOutcome | 6 (30, 33, 36, 39, 42, 45 s) | `DanceMinigame` |
| `SO_ExplorationSettings` | Walk 2.2 m/s, run 4.5 m/s, cone 70° / 9 m, +12/s run, +20/s restricted, −5/s out of view, patrol loop 20–40 s, stops 3–5 s, eavesdrop ~10 s, follower lose time 3 s (proposed) | 1 | `PlayerMovement`, `GuardAI`, `EavesdropZone`, `Follower` |
| `SO_ConversationSettings` | 200 chars, 3 suggestions, 80 words, 6 s soft limit, 20 s hard limit in the build (60 s in the editor), 0.4 s typing, last 8 turns, 6 memories | 1 | `ConversationView`, `PromptBuilder`, providers |

---

## 3. Player System
- **GDD basis:** 2 Controls, 2 Camera, 1 Mechanics 5 (Exploration).
- **Architecture:** `PlayerMovement` (MonoBehaviour on `P_Sahra`) moves a `CharacterController` relative to the camera; `CameraRig` drives a Cinemachine third-person camera (Cinemachine Third Person Follow + Orbit input) **(derived)**; `Interactor` and `SuspicionMeter` sit on the same prefab; the Animator Controller is `AC_Sahra`. Input comes from `IA_Ashes` (Exploration map) through `PlayerInputRouter`. Movement reads input through Input System callbacks and moves in `Update` only while there is input (movement is one of the few things that must run every frame).
- **Class spec:** `PlayerMovement`: `WalkSpeed = 2.2f`, `RunSpeed = 4.5f` (m/s), `IsRunning` (read by guards), `IsHidden`, `SetGameplayInputEnabled(bool)` (off during conversations, cutscenes, the dance and pause). `Interactor`: `Physics.OverlapSphere` on a 0.1 s coroutine (not every frame), detection radius **2 m** (decided 10.11.2026, Phase 2), only targets in front of Sahra (dot ≥ 0), nearest wins; current target, events `FocusChanged` and `Interacted`; E (`Interact` action) calls `TryInteract()`. Interactables implement `IInteractable` (`GetInteractPrompt`, `CanInteract`, `Interact`, `SetInteractionFocus`). Chapter 7: `P_Sahra` switches to a spirit material (Tuana) and the `SuspicionMeter` is off.
- **Movement values:** walk 2.2 m/s, run 4.5 m/s (hold Left Shift). Jump: none (no jump action). Gravity: −9.81 m/s² applied by `PlayerMovement`. Turn rate 540°/s, rotate toward the movement direction.
- **Camera values (decided 10.11.2026, Phase 1; converted from the UE era):** camera distance 3.5 m, shoulder offset (0.5 m right, 0.6 m up), damping on (about 0.1 s, matching the UE camera lag speed 12), collision radius 0.12 m, FOV 80°; pitch limits −60° (look down) to +25° (look up); mouse Y as in the UE era (move the mouse up = look up).
- **Current state:** 🔲 Not started in Unity (UE era: ✅ Phases 1–2).
- **Required work:** movement, camera and interaction (remake Phases 1–2, Merve); hide state (Phase 10), ankle item swap (Phase 13), spirit look (Phase 14).

---

## 4. Conversation System (Free Conversation)
- **GDD basis:** 1 Mechanics 1, 2 Mechanics 1, 8.1.
- **Architecture:** `Interactor` → `SceneDirector.StartScene(sceneId)` → per turn: `ConversationView` gets text → `PromptBuilder.Build(card, lore, scene, state, clue hints, last 8 turns, line)` → `ILLMProvider.SendAsync(request, onToken, ct)` (6 s soft limit) → `ResponseValidator.Validate` → `SceneDirector.ApplyTurn` → `ConversationView` shows the reply and swaps the portrait.
- **Class spec:** `ILLMProvider.SendAsync(LLMRequest request, Action<string> onToken, CancellationToken ct) → Task<LLMResult>`. `OpenAICompatibleLLMProvider`: `UnityWebRequest` POST to `<BaseUrl>/chat/completions` (OpenAI-compatible JSON) with a streaming `DownloadHandlerScript` (server-sent events), soft limit `RequestTimeoutSeconds` = 6 s (hesitation shown, still waiting), hard limit `HardTimeoutSeconds` = 20 s in the build and `EditorHardTimeoutSeconds` = 60 s in the editor (slow development PCs); on timeout the request is aborted so the server stops writing; `response_format: json_object`, thinking off (`chat_template_kwargs.enable_thinking = false`), callbacks on the main thread. Built-in model: `BaseUrl = http://127.0.0.1:<port>/v1`, no API key. `OfflineLLMProvider`: offline tree node or fallback line in the same JSON (see 4.7). `GameManager.RequestReply` always answers: model reply, or the offline answer on timeout / error / model not ready. Debug: a developer console or editor menu `Ashes/Debug` with Test LLM, Start / Stop / Status of the model, Talk to Zafir and Scene Say / Pick / End (replaces the UE console commands) **(derived)**. `ResponseValidator.Validate(string json, ValidationContext context) → ValidationResult` (parse with Newtonsoft Json, known emotion, ≤ 80 words, off-topic, spoiler keywords, safety word list, clamp deltas, beat and clue ids).
- **Numbers & formulas:** 200 characters input; 3 suggestions; 1–4 sentences / 80 words; first words of the reply on screen within 4 s on average (decided 13.11.2026; measured in a build, not the editor; the GDD 13.5 early warning uses this number): the provider receives the answer token by token, and `ConversationView` shows the `reply` field word by word while it arrives (`reply` is the first field the model writes); the finished JSON still passes `ResponseValidator`, and if it fails (spoiler, safety word, broken JSON) the shown words are replaced by the regenerated or fallback line; 6 s soft limit; 1 silent retry on broken JSON; regenerate once on spoiler; 3 unsafe inputs close the scene; typing indicator ≥ 0.4 s; portrait change ≤ 1 s. **Turn limits (decided 12.11.2026):** Zafir 11, Vashir 7 (Chapter 3 audience and Chapter 6 trap), Nura, Idris and the minor characters 5 at most, ambient NPCs 1 line (no conversation), Chapter 7 no turns.
- **Current state:** 🔲 Not started in Unity. UE era (11.11.2026): providers (Phase 3), prompt builder, validator, row data, 8 tests green, conversation screen and minimal Scene Director (Phase 5); this logic is ported to C#.
- **Required work:** port providers, prompt builder, validator and the minimal Scene Director with Edit Mode tests (remake Phases 3–5, Merve); enter the Master Lore cards and scene rows (Merve); turn limits per row (11 / 7 / 5); side-character scenes; romance closing line (`ClosingRomance`, Merve).

## 4.1 Relationship Values System
- **GDD basis:** 1 Mechanics 2, 2 Mechanics 2.
- **Architecture:** `NPCBrain` holds the values; `SceneDirector` applies the validated deltas and raises threshold events. Only Zafir and Vashir have values; the other characters give clues.
- **Class spec:** `ApplyDelta(name, delta)`, `GetWord(name)` (for the prompt, e.g. "Trust: wary"; word bands *proposed*: 0–19 cold, 20–39 wary, 40–59 warming, 60–79 close, 80–100 devoted), event `ThresholdReached(id)`, `GetRoute()` (Romance when Affection ≥ 60 at the end of Chapter 5, *proposed*).
- **Numbers & formulas:** `New = Mathf.Clamp(Current + Mathf.Clamp(Delta, -MaxDown, +MaxUp), 0, 100)`. Zafir: Trust start 20 (±8), Affection start 10 (±8). Vashir: Favor start 30 (±6), Suspicion start 10 (+10 / −5). **Unlocks:** Trust 30 → one true thing (Chapter 2); Trust 50 → admits he hunts Vashir (Chapter 4); Trust 60 on the romance route → his village; Affection 40 → jealousy shows (Chapter 3); Affection 60 → the rooftop confession (Chapter 5); Favor 60 → the invitation (Chapter 3); Suspicion 100 → caught.
- **Current state:** 🔲 Not started in Unity (UE era: clamping and applying done in Phases 4–5; thresholds, words and hints not yet).
- **Required work:** clamping (port), threshold events, word bands in the prompt, hint lines (GDD: "Zafir looks at you a moment too long."; list per change in the Master Lore doc), route, Edit Mode tests.

## 4.2 Scene Director System
- **GDD basis:** 1 Mechanics 3, 2 Mechanics 3, Figure 3.
- **Architecture:** FSM in `SceneDirector` (plain C#): Intro (authored opener) → FreeTalk → Nudge (2 turns left or 3 stalled turns; adds a steering note to the prompt) → FreeTalk; all required beats met → Resolve (full closing line, or the romance closing on that route) → NextChapter (save, in-engine ending); turn limit → ForcedClose (weaker closing line; the Director sets the required beats so the story goes on) → NextChapter; Suspicion 100 → Caught → restart chapter. Chapter 6: `vashir_names_her` and `contract_revealed` are forced by the Director at set turns (fixed outcome) and every player line is saved as Zafir's memory. Chapter 3 below Favor 60: the invitation comes later through Nura (scripted).
- **Class spec:** `StartScene`, `ApplyTurn(ValidationResult)`, `AcceptBeat(id)` (checks the beat's rule), `AcceptClue(id)` (only if the speaker holds it this chapter), `ForceBeat(id)`, events `SceneResolved(bool full)`, `Caught`.
- **Numbers & formulas:** turn limits Zafir 11, Vashir 7, others 5; nudge at limit − 2 or 3 turns without a new beat; 1–3 beats per scene.
- **Current state:** 🔲 Not started in Unity (UE era: minimal version in Phase 5: start, turns, simple end at the limit).
- **Required work (Phase 7, Merve):** full FSM, beat rules per scene, nudge notes per scene (Master Lore, Scene Cards), forced beats for Chapter 6, Edit Mode tests for transitions.

## 4.3 Memory System (should have)
- **GDD basis:** 1 Mechanics 4, 2 Mechanics 4.
- **Architecture:** after `SceneResolved`, one summary call through `ILLMProvider` writes 1–2 memories per character into `NPCBrain` (kept in `GameManager` across scenes); memories go into the prompt state, the Rumor Journal, the Chapter 7 embers (one player line per chapter) and Zafir's confession. The game also keeps one notable player line per chapter without the LLM (the longest line in the key scene, *proposed*) so the embers always have something to replay.
- **Numbers & formulas:** 6 kept per character (oldest dropped); 1–2 per scene; last 8 turns in full.
- **Current state:** 🔲 Not started.
- **Required work (Phase 16, Merve):** summary prompt, storage, journal display, player-line keeper, confession calls. If the summary call fails: keep the stored player line and skip the memory (*proposed*).

## 4.4 Exploration, Guards and Suspicion System (must have)
- **GDD basis:** 1 Mechanics 5 and 8, 2 Mechanics 5, 4 AI.
- **Architecture:** `SuspicionMeter` sums Suspicion from guard sight, Vashir's `suspicion_delta` and a Poor dance. Restricted rooms are `P_RestrictedZone` trigger boxes (the King's Chamber, off while Sahra is invited). `GuardAI` moves a `NavMeshAgent` along a waypoint list with timed waits; every 0.2 s (coroutine) it checks whether Sahra is inside its view cone and visible (angle check + `Physics.Raycast`); while she is seen, it stops and faces her (Notice). `HidingSpot` sets `IsHidden`, and guards ignore a hidden Sahra. `EavesdropZone` (trigger box beside a hiding spot) plays an authored exchange from `SO_Barks` (~10 s) and awards a clue if Sahra stays in it unseen until the end. **New stealth (11.11):** Chapter 4 tail (`Follower` on Zafir: scripted path, 3 look-back points; being seen restarts the tail), Chapter 5 being followed (`Follower` on the king's servant, 6–10 m; loses Sahra after about 3 s out of sight).
- **Numbers & formulas:** sight 70° total (35° half-angle), radius 9 m, lose sight 10 m **(derived)**; +12/s running in view; +20/s restricted room in view; −5/s out of view (1 s coroutine, not every frame); +10 for a Poor dance; 100 = caught. Patrol loop 20–40 s, stops 3–5 s (proposed). Weapon seen: +20/s (*proposed*, same as restricted). Guards per chapter: see `level-design.md` 13 (1 garden patrol + Guard Post; extra guards in Chapters 2, 4 and 5; none in Chapter 7).
- **Current state:** 🔲 Not started.
- **Required work (Phase 10, Merve):** guard prefab and routes, NavMesh Surface, view-cone check, restricted zones, hiding spots, eavesdrop zones, follower, eye icon events, checkpoint restart, Edit Mode test for the meter.

## 4.4b Clues and Rumor Journal (must have)
- **GDD basis:** 1 Mechanics 6, 2 Mechanics 6.
- **Architecture:** clues come from four sources: LLM replies (`clues[]`, accepted only if the NPC holds that clue this chapter in `SO_Clues`), offline trees, eavesdrop zones and "do" objectives, and dance rewards. `ClueJournal` stores them, adds topic replies and prompt hints, checks "requires clue" links and opens the key scene at the required count; event `ClueAdded` drives the toast and `RumorJournalView`.
- **Numbers & formulas:** 6 clues per palace chapter (36 in all), any 3 open the key scene (none needed in Chapters 6 and 7), 1–3 per NPC, toast 2 s (proposed).
- **Current state:** 🔲 Not started.
- **Required work (Phase 9, Merve):** `SO_Clues` (36 rows), `ClueJournal`, journal UI (look by Tuana), Edit Mode tests (unknown clue, duplicate, gate, required-clue link).

## 4.5 Nightly Dance Minigame (must have)
- **GDD basis:** 1 Mechanics 7, 2 Mechanics 7.
- **Architecture:** `DanceMinigame` reads a `SO_DanceCharts` entry per night; timing from `AudioSettings.dspTime` captured when the song is scheduled with `AudioSource.PlayScheduled`, so notes stay in sync with the music **(derived)**; Dance action map input; `DanceView` draws the 4 lanes; `DanceGrader` (plain C#) grades the hits; result → Vashir's Favor, `SuspicionMeter`, `ClueJournal` (reward clue). `DayNightManager` starts it at nightfall: Throne Hall (Chapters 1, 2, 4), King's Chamber (Chapter 3 private dance, Chapter 6 solo dance with a fixed outcome), Throne Hall duet with Zafir (Chapter 5).
- **Numbers & formulas:** 4 lanes ← ↑ ↓ → (proposed), 0.25 s windows, 30 s on night 1 rising by 3 s per night to 45 s on night 6, tempo +10% per night; > 80% → +10 Favor + reward clue; 40–80% → nothing; < 40% → +10 Suspicion. Chapter 6: no reward and no Suspicion.
- **Current state:** 🔲 Not started.
- **Required work (Phase 11, Merve code and songs; Tuana charts and dance animations):** `DanceMinigame`, `DanceGrader`, 6 chart entries, `UI_Dance`, Sahra's dance clips (`AN_`), Edit Mode test for grading.

## 4.5b Day / Night Chapter Flow (must have)
- **Architecture:** `DayNightManager` per chapter: Day (main quest, 2 "do" objectives, investigate) → nightfall when the required clues are found or the player chooses "Go to perform" (proposed) → Night (dance) → KeyScene (Scene Director) → in-engine ending → chapter card → next chapter. Switches the lighting (URP sun Directional Light, day and night skybox materials and ambient colors, and a night Volume profile blended in), the moon, the goal line, the `NPCSpawnPoint` set (by chapter and phase, e.g. `Ch3 Day` / `Ch3 Night`) and chapter-tagged dressing (banners from Chapter 4, plum blossoms in Chapter 5, fewer lanterns in Chapter 3). Chapter 7 starts `SpiritWalkManager` instead.
- **Current state:** 🔲 Not started.
- **Required work (Phase 8, Merve: code, lighting and spawn points):** phase state, day and night lighting setups, spawn sets, chapter dressing, save at chapter start.

## 4.6 Cutscenes and In-Engine Endings
- **GDD basis:** 3 Themes (Prologue, Epilogue), 1 Gameplay Walkthrough.
- **Architecture:** 2D visual-novel cutscenes as `UI_Cutscene` (2D background, speaker, text, Space to advance) driven by `CutsceneView` and `SO_Cutscenes`, for the Prologue and the Epilogue only. Every chapter ends in-engine with a short moment where the player keeps control (e.g. Chapter 1: walking back with the knife); `TL_Trap` is a Timeline in the `Palace` scene for the Chapter 6 fall (guards stepping out, the fall, low camera, Cinemachine shots). Epilogue lines change with the route and memories.
- **Current state:** 🔲 Not started.
- **Required work (Phases 14–15, Merve cutscene player; Tuana Timelines and 2D backgrounds):** `CutsceneView`, `SO_Cutscenes` rows, 3 2D backgrounds, `TL_Trap`, `TL_Prologue`, `TL_Epilogue`.

## 4.7 Offline Mode: Trees and Fallback Lines (must have, decided 12.11)
- **GDD basis:** 8.1, Pillar 4 (always playable).
- **Architecture:** `OfflineLLMProvider` answers whenever the model is not ready, times out, fails twice or the player picks Offline in Settings. In a key scene it walks `SO_OfflineTrees` (each node: character line, emotion, 3 replies with value changes, beats, clues and the next node; a stand-in line when a beat's rule fails, e.g. Trust below 30 for `one_true_thing`). If the player typed free text, the closest of the node's 3 replies is chosen by keyword match (*proposed*); otherwise a fallback line is picked from `SO_FallbackLines`.
- **Fallback pick order:** scene + beat + emotion → clue → scene → any line of that character; never the same line twice in a row.
- **Numbers & formulas:** 142 fallback lines; 7 key-scene trees (Chapter 7 uses the pre-written confession); 34 side-character nodes (24 clue nodes = every talk clue, 10 small talk) + 12 topic and repeat-visit lines.
- **Current state:** 🔲 Not started in Unity (UE era: the provider returned a fallback line by the pick order; the tables are written in the Master Lore doc (12.11), and 61 fallback rows were entered).
- **Required work (Phase 7, Merve; Merve enters data):** data classes, tree walker, pick order, Edit Mode tests (every key-scene path reaches its required beats; no repeat).

## 4.8 Living Palace: Barks and the King's Servant (should have → must for Chapter 5)
- **GDD basis:** 1 Mechanics 9, 4 AI.
- **Architecture:** about 10 `P_AmbientNPC` at chapter-tagged spawn points; E plays the chapter's bark from `SO_Barks` (one line, then they turn away); some barks point at real characters. `P_KingsServant` has fixed lines (no LLM): takes the cord in the Chapter 4 morning, follows Sahra in Chapter 5, gives `ch5_servant_cord_stolen` when cornered (3-line exchange), absent in Chapter 6.
- **Current state:** 🔲 Not started.
- **Required work (Phase 13, Merve):** `BarkSpeaker`, `SO_Barks` (60 + 7 + 3 rows), ambient spawn points, servant logic.

## 4.9 Chapter 7 Spirit Walk (must have)
- **GDD basis:** 1 Mechanics 10, 3 Theme 8.
- **Architecture:** `SpiritWalkManager` (*proposed name*) hides all guards and NPCs, turns on the ghost Volume profile (desaturated, blurred, ash rising as `VFX_Ash`; Tuana) and the red glow of the Crimson Zenith, and spawns 6 `P_SoulEmber` (fountain, practice room, Throne Hall, City Gate, Rooftop Terrace, King's Chamber; any order). On pickup: show that chapter's stored player line over a blurred glimpse (`SO_Cutscenes` caption), then request one confession piece from Zafir (scene `Ch7_ZafirConfession`, 1–3 sentences, quoting memories); if the model fails, play the matching piece of the pre-written 6-piece confession. After the 6th ember: the glow turns from red to gold, then the Epilogue.
- **Numbers & formulas:** 6 embers, 6 pieces, no guards, no fail state, no turn limit.
- **Current state:** 🔲 Not started.
- **Required work (Phase 14, Merve; Tuana VFX):** manager, ember prefab, ghost Volume profile, confession calls with fallback, Edit Mode test (6 pieces always play).

---

## 5. Input
> Input System package. One Input Actions asset `IA_Ashes` with one action map per mode; `PlayerInputRouter` enables and disables the maps.

| Action | Action map | Bound to |
| :-- | :-- | :-- |
| `Move` (Value, Vector2) | Exploration | W A S D |
| `Look` (Value, Vector2) | Exploration | Mouse delta |
| `Run` (Button, hold) | Exploration | Left Shift |
| `Interact` (Button) | Exploration | E (talk, bark, interact, enter / leave hiding spot, pick up ember) |
| `OpenJournal` (Button) | Exploration, Conversation | Tab |
| `Pause` (Button) | all maps | Esc |
| `Submit` (Button) | Conversation | Enter |
| `PickReply1` / `2` / `3` (Button) | Conversation | 1 / 2 / 3 |
| `Advance` (Button) | Cutscene | Space |
| `DanceLane1–4` (Button) | Dance | ← ↑ ↓ → (proposed) |
| Jump | none | Not in the game |

Text entry uses a TextMeshPro Input Field; the Exploration map is disabled while typing so W A S D do not move Sahra **(derived)**.

---

## 6. AI
- **States:** Guards: Patrol → Notice → Patrol (simplified from the GDD's Patrol → Notice → Investigate → Alert; no chasing). Followers (Zafir's tail, the king's servant): scripted path / follow on the NavMesh. Conversation: Scene Director states (section 4.2). Emotions: per-character emotion tag → portrait in `ConversationView`.
- **Perception:** sight only: 70° total (35° half-angle), 9 m radius, line of sight by `Physics.Raycast` against a walls layer mask, checked every 0.2 s in a coroutine **(derived)**; blind to hidden Sahra. No hearing (proposed). Notice duration: the guard stops while he sees Sahra and returns to the route 2 s after losing sight (*proposed*).
- **Classes:** `GuardAI` (MonoBehaviour + `NavMeshAgent`), `P_Guard` (with a patrol route of waypoint Transforms), `Follower`, NavMesh Surface (AI Navigation package) baked for the `Palace` scene; `SceneDirector`.
- **Ambient NPCs:** no LLM; stand or walk short loops; one bark each.
- **Current state:** 🔲 Not started.
- **Required work:** guard prefab, patrol behavior, patrol routes per chapter (`level-design.md`), follower, suspicion hook.

---

## 7. UI System
- **UI:** uGUI + TextMeshPro (follow `design.md` tokens): `UI_Title`, `UI_Settings`, `UI_HUD` (goal line, 2 "do" objectives, eye icon, time-of-day tag, Chapter 7 ember counter), `UI_Conversation`, `UI_ChapterCard`, `UI_RumorJournal`, `UI_Dance`, `UI_Pause`, `UI_Cutscene`, `UI_Credits`, `UI_InteractPrompt`, bark bubble.
- **How UI gets data:** C# events from `SceneDirector`, `NPCBrain`, `ClueJournal`, `SuspicionMeter`, `DayNightManager` and `SpiritWalkManager`; views subscribe in `OnEnable` and unsubscribe in `OnDisable`; no polling in `Update()`.
- **Current state:** 🔲 Not started in Unity (UE era: interact prompt and conversation screen with a placeholder style).
- **Required work:** `ScreenStack` (Merve), final conversation style (Tuana), then HUD, journal, dance and menus.

---

## 8. Save & Progress
- **What is saved:** current chapter (checkpoint), relationship values, found clues, memories, the stored player line per chapter (for Chapter 7), the Chapter 2 hiding place (for the closing line), settings (text speed, volume, AI mode). The full conversation log is kept for the current chapter only (*proposed*).
- **When:** at the start of each chapter (checkpoint, Figure 3 "Next chapter: save") and each time a clue is found (Merve 23.11.2026: Continue keeps the day's clues; Caught still restarts from the chapter-start checkpoint).
- **Class:** `SaveSystem` writes `AshesSaveData` as JSON (Newtonsoft Json) to `Application.persistentDataPath/save.json`; settings in a separate `settings.json` **(derived)**.

---

## 9. Audio (Merve)
- **Story videos and dialogue (19–20.12.2026)**. Each story MP4 carries one stereo track with narration, music and effects. `StoryVideo` sends it through Voice. `MusicDirector` stops both crossfade sources and `GameAudio` skips timed cues while that track plays. The separate music and cues remain available for silent clips. Music targets 32% of normal gain during full conversations and 72% during short chat scenes or named speech. It returns to the current gameplay target when dialogue ends.
- **Mixer (built 15.12.2026):** one Audio Mixer `Resources/Mixer/AM_Main` (made by Ashes > Audio > Build Main Mixer) with the groups Music, SFX, Ambience, UI and Voice under Master, each with an exposed volume (`MusicVolume`, `SFXVolume`, `AmbienceVolume`, `UIVolume`, `VoiceVolume`, `MasterVolume`). `AudioMixing` routes every AudioSource to a group: `GameAudio`, `MusicDirector`, `WorldLoops` and the dance song route their own voices, and a sweep every 2 s routes any other source (decor loops, bells). The Settings sliders set the groups (Music; Sound effects for SFX, Ambience and UI; Voices); the master volume stays on the AudioListener. The Play Mode test `TitleToPalacePlayModeTests` fails if any AudioSource has no group. Dance songs are separate clips per night (the tempo rise is in the songs), scheduled with `AudioSource.PlayScheduled` for the dance timing.
- **Who plays which sound**. Animation Events on Sahra's and the guards' clips trigger footsteps on stone. Lanterns and braziers play fire sounds, and the garden fountain loops. `DayNightManager` handles the nightfall and midnight bells. UI prefabs play interface sounds. `MusicDirector` selects the gameplay score according to location, chapter and conversation.

---

## 10. Performance Rules
- Avoid `Update()` for gameplay and UI logic. Use C# events, `UnityEvent`s, coroutines, async/await and Animator events. `Update()` is allowed only where something must run every frame: player movement while there is input, camera input, and the dance lane rendering.
- Every HTTP request is async (soft limit 6 s, hard limit 20 s in the build) and never blocks the main thread.
- Turn limits keep the number of LLM calls per playthrough fixed (about 11 × 6 Zafir + 7 × 2 Vashir + side talks + 6 confession pieces); measure tokens per playthrough once the conversation works.
- The built-in model shares the GPU with the game; on 4 GB VRAM PCs it runs on the CPU (`ASHES_LLM_DEVICE=none`).
- URP quality: the URP asset `PC_RPAsset` (Forward+) in `Assets/_Project/Settings/URP` on every quality level, with a lighter level for the 4 GB laptop (lower shadow distance and resolution, render scale 0.85, no SSAO) **(derived)**; post-processing in one Global Volume (`VP_Global`: ACES tonemapping, light bloom); frame-rate target 60 fps on the stronger PC and 30 fps on the laptop (*proposed*); minimum PC spec MISSING (both team PCs must run it).

---

## 11. Testing
- **Test scene:** `Test` (every new mechanic is tested here first), then `Palace`.
- **How each mechanic is tested:**
  - Validator, JSON parsing, clamping, Scene Director transitions, clue gate, offline trees, dance grading, spirit walk pieces: Edit Mode tests (Unity Test Framework) in `Assets/_Project/Tests/EditMode`, run from Window → General → Test Runner or in batch mode with `-runTests -testPlatform EditMode`.
  - LLM characters: test harness (the `Ashes/Debug` menu) that sends scripted player lines; red-team 50 lines per character (off-topic, jailbreak, spoiler, rude); LLM judge flags spoilers and broken voice; read every flagged reply + 20 random. Targets: 0 spoiler leaks, 95% valid JSON.
  - No internet: the built-in model needs none; play every chapter offline. Offline mode: stop the model (Stop in the debug menu) and check every scene still completes through the trees.
  - Movement, guards, UI: Play Mode in the `Test` scene, then a full run of `Palace`.
  - Playtests (led by Tuana): 5 outside players after First playable (week of 07.12.2026), second playtest after Content complete (week of 14.12.2026).

---

## 12. Open Decisions
| Question | Options | Decision |
| :-- | :-- | :-- |
| Engine | Unity 6.3 / Unreal Engine 5.8 | **Unity 6.3 LTS** (teacher asked for Unity, 17.11.2026). Unreal Engine 5.8 was used 10.11–16.11.2026 and stays in Git history |
| Render pipeline | HDRP / URP | **URP** (Merve, 18.11.2026): her asset packs are URP, and URP leaves more graphics memory for the built-in AI on the 4 GB laptop. Switched with `Ashes > Setup > Switch to URP` (URP 17.3, Forward+); HDRP was used 17.–18.11.2026 |
| Plain C# vs MonoBehaviour split | All MonoBehaviour / plain C# core + MonoBehaviour glue | Plain C# core + MonoBehaviour glue (section 0.3) |
| Timeout | 6 s (GDD text) / 5 s (Figure 2) | 6 s soft limit in the game (text wins); hard limit 20 s in the build, 60 s in the editor (12.11.2026) |
| LLM provider and model | Hosted API / free cloud tier / AI model shipped inside the game | **Built-in model shipped with the game** (decided 10.11.2026 with Merve: free, no account, no key, no internet; players download nothing else): llama.cpp `llama-server` b12138 (Vulkan, MIT) + Qwen3.5-4B Q4_K_M GGUF (Apache 2.0, 2.7 GB), in `Assets/StreamingAssets/LLM`. Optional external OpenAI-compatible endpoint (Ollama / cloud) as a setting. MISSING: speed check on the stronger PC (laptop: ~20 s per reply on the CPU; target first words within 4 s) |
| Full offline dialogue trees (`SO_OfflineTrees`) | Write a pre-written tree per scene / only fallback lines | **Decided 12.11.2026: full trees** for all 7 key scenes and every side character's clue, plus 142 fallback lines (Master Lore doc) |
| Editor access for the AI agent | An MCP bridge for the Unity editor / user does editor work | Chosen and installed in Phase 0 of the remake (17.11.2026); MISSING: which bridge, and that it works on both PCs |
| Side characters (Nura, Idris, Omar, Ilyas, Tariq, Aisha) as LLM | LLM / pre-written | **Decided 11.11.2026: all LLM characters** (5 turns), with offline nodes for every clue |
| Turn limits | 10 / 8 / 4 (old) / new | **Decided 12.11.2026:** Zafir 11, Vashir 7, others 5, ambient 1 line |
| Dance minigame | Minigame / cutscene | Minigame every night (10.11) |
| Guard patrols | Full FSM / simple patrol + perception | Simple patrol + perception + hiding spots, no chasing (10.11) |
| Nightfall trigger | Required clues found / player chooses / timer | Clues found or player chooses (proposed) |
| Vashir JSON fields | `favor_delta`, `suspicion_delta` | **Decided 11.11.2026:** one `<value>_delta` per value of the card |
| Romance closing line | New `ClosingRomance` field / reuse ClosingFull | Proposed 12.11.2026: new field in `SceneCard` (Merve) |
| Chapter 7 class name | `SpiritWalkManager` / other | Proposed (12.11.2026, renamed for Unity 17.11.2026) |
| Build backend | Mono / IL2CPP | Mono by default; decided at Phase 22 |

---

## Section Status
| Section | Status |
| :-- | :-- |
| 0. Meta & Conventions | FILLED (17.11: Unity names, two-person ownership) |
| 1. Project Architecture | FILLED (17.11: Unity folder layout and classes) |
| 2. Core Types & Data | FILLED (17.11: data classes and SO_ assets; SO_Barks, SO_OfflineTrees, 142 fallback lines, 36 clues, 6 dance charts) |
| 3. Player System | FILLED (17.11: values in metres, Cinemachine) |
| 4. Mechanic systems (4–4.9) | FILLED (*proposed* values marked) |
| 5. Input | FILLED (Input System; dance keys proposed) |
| 6. AI | FILLED (NavMeshAgent + view cone; Notice duration proposed) |
| 7. UI System | FILLED (uGUI + TextMeshPro) |
| 8. Save & Progress | FILLED (derived; confirm) |
| 9. Audio | FILLED (derived) |
| 10. Performance | FILLED (MISSING: minimum PC spec) |
| 11. Testing | FILLED |
| 12. Open Decisions | FILLED (MISSING: speed on the stronger PC, editor bridge) |
