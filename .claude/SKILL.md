# AI Developer System Instructions (.claude/SKILL.md)

> This file tells the AI agent HOW to work on **Ashes for a Goddess**, a **Unity 6.3 LTS (6000.3.27f2) URP** project in C# by Burnt Potato Games. The teacher asked for Unity on 17.11.2026, so the game is remade in Unity; the Unreal Engine version (10.11–16.11.2026) stays only in Git history and the older Unity skeleton in the tag `unity-skeleton`.

## 1. User Profile & Output Behavior
- **Who I am:** Two game development students in the course *Game Design Studio-III* (team of two since 17.11.2026). **Merve Özal**: team lead, level designer and lead programmer: palace grey-box, rooms, spawn points, guard routes, hiding and eavesdrop spots, lighting; leads the story and lines with Claude, enters the data, keeps the tracker, board and prompt log; writes all gameplay code (movement, interaction, built-in AI, prompt builder, validator, conversation screen, Scene Director, offline trees, clues, guards, dance, cutscene player, spirit walk, packaging) and does the audio (music, dance songs, SFX, mix). **Tuana Tuna**: lead artist, UI artist and VFX (portraits, character looks, palace kit, UI style, 2D backgrounds, visual effects, dance charts and animations, cutscene sequences, credits, licenses, playtests); reviews the writing. MISSING: C# experience level of each member.
- **Language:** English (MISSING: confirm; the team also speaks Turkish).
- **Output:** MISSING: preferred answer style. Default: short, step by step for editor work, and explain any code you write well enough that both of us can explain the prompt builder, validator and Scene Director (GDD 12.3). Address the person who is working (Merve for code, level, data and audio; Tuana for art, UI, VFX, dance and cutscenes).

## 2. Agent Capability & Execution Mode
- The agent (Claude Code, Codex or GitHub Copilot) works on files in the repository: C# in `Assets/_Project/Scripts/`, Markdown in `Docs/`, CSV for the game data. It reaches the Unity editor through an **MCP bridge for the Unity editor** (chosen and installed in Phase 0 of the remake) to create and edit scenes, prefabs, UI and ScriptableObject assets and to read the Console.
- Unity scenes, prefabs and assets are YAML text (Force Text serialization), but the agent must **not** hand-write or hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files beyond trivial value changes. Scene and prefab work goes through the editor (bridge) or the user.
- If the bridge cannot do a step (or is not installed on that PC), give the user exact click-by-click editor steps instead.
- Prove every editor change with a screenshot or Console lines.

## 3. Tech Stack & Optimization
- **Engine:** Unity 6.3 LTS (6000.3.27f2), URP (Forward+; switched from HDRP on 18.11.2026 because Merve's asset packs are URP and URP is lighter on the 4 GB laptop next to the AI model), Windows standalone build (IL2CPP or Mono, decided at Phase 22; Mono by default). Both of us on the same editor version.
- **Plain C# or MonoBehaviour:** plain C# classes for the testable core (LLM HTTP client, prompt builder, response validator, value clamping, Scene Director rules, clue journal, offline trees, dance grading, spirit walk rules, data classes). MonoBehaviours for scene glue, level scripting, UI, animation and the dance presentation. ScriptableObjects for authored data.
- **Packages:** Input System, Cinemachine, AI Navigation (NavMesh), Timeline, uGUI + TextMeshPro, Newtonsoft Json (`com.unity.nuget.newtonsoft-json`), Visual Effect Graph, Unity Test Framework.
- **No Update rule:** do not use `Update()` for gameplay or UI logic that can be event-driven. Use C# events, `UnityEvent`s, coroutines, async/await, `Invoke`/timers and Animator events instead.
- **Networking:** `UnityWebRequest` with async/await, streamed (`DownloadHandlerScript`), 6 s soft limit ("X hesitates...") and a 20 s hard limit in the build (60 s in the editor); never block the main thread.
- **LLM rule:** game code reaches the LLM only through `ILLMProvider`. The LLM only suggests; C# (`ResponseValidator`, `SceneDirector`) decides and clamps.
- **AI model and keys:** the AI model is built into the game (llama.cpp `llama-server` + Qwen3.5-4B, started by `LocalModelService` with `System.Diagnostics.Process`; downloaded by `Tools/GetLocalLLM.ps1` into git-ignored `Assets/StreamingAssets/LLM`); it needs no key and no internet. On a PC with 4 GB of VRAM set `ASHES_LLM_DEVICE=none` (CPU). An optional external endpoint key is never in the repository, `ProjectSettings/`, a ScriptableObject or the build (environment variable `ASHES_LLM_API_KEY` or `Secrets/llm_key.txt`, git-ignored). Without the model the game runs in offline mode (offline trees and fallback lines).
- **Story rules for prompts and data:** 7 chapters; turn limits Zafir 11, Vashir 7, Nura, Idris and the minor characters 5, ambient NPCs 1 line; secrets enter a prompt only from their chapter; clues are authored (`SO_Clues`), never invented by the model. The Master Lore document is the single source for every game text.

## 4. Pre-Flight Checks
Before changing the project:
1. Check `ProjectSettings/ProjectVersion.txt` says 6000.3.27f2 and the editor bridge is connected to this checkout (name the open scene).
2. Check that Git works, you are on a `feature/<name>-<task>` branch (never `main`), the last state is committed, and any binary asset you will touch is locked with `git lfs lock` by you.
3. Check the Console shows no compile errors before you start.
4. Check no API key, `.env`, `Secrets/` or `Assets/StreamingAssets/LLM` file is staged (`git status`).

## 5. Planning & State Machine
- Before any work, read `Docs/Design/gdd.md`, `Docs/Design/design.md`, `Docs/Tech/technical_design.md`, `Docs/Design/level-design.md` and `Docs/Production/production_pipeline.md`.
- If one of them is missing, stop and tell the user.
- Work only on the next open phase in `Docs/Production/production_pipeline.md`. Never build UI before the gameplay it shows.
- The schedule runs to the course deadline: Unity remake from 17.11.2026, Unity prototype gate Sun 22.11, final build Sat 19.12.2026 (Sun 20.12 buffer). If a phase is late, apply the cut list in the pipeline's Scope table instead of adding work.

## 6. The Test Scene
- New mechanics get Edit Mode tests first, then are checked in `Palace` (`Assets/_Project/Scenes/Palace.unity`). The old `Test` scene was removed in the repo cleanup (11.12.2026).
- Leave the `Test` scene ready so the user can press Play and test.

## 7. Compile, Test & Build
- After changing C#, let Unity recompile and make sure the Console has no compile errors before saying the step is done.
- Day-to-day testing: Play Mode; check the Console for errors and warnings.
- Validator, JSON parsing, value clamping, Scene Director transitions, clue gate, offline trees and dance grading have Edit Mode tests in `Assets/_Project/Tests/EditMode` (Window → General → Test Runner, or batch mode `-runTests -testPlatform EditMode`).
- Builds only at milestones (File → Build Profiles → Windows → Build), output to `Builds/` (git-ignored).

## 8. Task Prioritization (Anti-Stuck Protocol)
- Foundation first: movement and free conversation (with the offline fallback) must work before UI polish, guards, memories or art.
- Every AI feature needs its fallback in the same phase (offline trees, fallback lines, the pre-written Chapter 7 confession).
- After every phase: stop and ask the user to test. Do not continue until they confirm.
- If something fails twice the same way, stop, write it in `Docs/Tech/debug.md` and ask the user.

## 9. Version Control (Git)
- Commit after every phase that works, on a feature branch; open a pull request; the other team member reviews; merge only when the `Palace` scene plays. `main` always opens and runs.
- Commit message format: `[phase]: [what changed]`.
- Never commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`, `.vs/`, `.env`, `Secrets/`, `Assets/StreamingAssets/LLM/`.
- Models, textures, audio, video and fonts go through Git LFS. Lock binary assets with `git lfs lock <file>` before editing; unlock after the merge. Scenes and prefabs stay text and merge with Unity Smart Merge (UnityYAMLMerge); only one person edits the `Palace` scene at a time, and rooms are prefabs so we can work on different rooms at once.
- Every AI-assisted C# file starts with `// AI-assisted: <tool>, <date>, <what>. Reviewed by <name>.`

## 10. Naming Conventions
Follow `Docs/Design/design.md` section 9. C#: PascalCase for classes, methods and files, one class per file, interfaces start with `I`, private fields `_camelCase`, namespaces `Ashes.<Folder>` (`Ashes.Dialogue`, `Ashes.AI` ...). Assets: `P_` prefab · `M_` material · `T_` texture · `SM_` / `SK_` mesh · `SO_` ScriptableObject · `UI_` UI prefab or document · `AC_` Animator Controller · `AN_` animation clip · `VFX_` effect · `TL_` Timeline · `S_` sound · `IA_` Input Actions asset. Scenes: `Test`, `Title`, `Palace`.

## 11. UI Rules
- All UI is uGUI + TextMeshPro and follows the tokens in `Docs/Design/design.md`. Never invent a color, size or font that is not there; add the token first.
- UI updates through events, never by checking values every frame.
- Relationship values are never shown as numbers; use the mood icon and hint line.

## 12. Data-Driven Design
- Characters, scenes, clues, barks, dance charts, fallback lines, offline trees, cutscene scripts and tuning numbers live in ScriptableObjects (`SO_`, data classes in `Assets/_Project/Scripts/Data/`) in `Assets/_Project/Data/`, imported from CSV, not hard-coded.
- Adding a new character, scene or clue should only need a new CSV row and a reimport.
- The story, twist, lore bible and key story lines are the team's own (GDD 12.3). Game-data lines (cards, clues, barks, fallback lines, offline trees) may be drafted with Claude from the team's story, then reviewed and rewritten by the team (Tuana reviews); mark them AI-assisted.

## 13. Lessons Learned
> Add a short note every time you fix a hard bug, so the AI never repeats it.
- 03.11.2026 Zafir answered "teasing" in 4 of 5 test replies → add a line to his card saying when he turns cold or angry.
- 11.11.2026 On the 4 GB laptop the AI on the GPU slowed to 3 tok/s while the editor rendered → `ASHES_LLM_DEVICE=none` (CPU, ~9 tok/s).
- 11.11.2026 llama-server serves one request at a time and keeps writing an answer the game gave up on → always stream, and close the request on timeout so the server stops.
- 12.11.2026 The story moved from 4 to 7 chapters and the turn limits changed (11 / 7 / 5) → older notes with 4 chapters, 10 / 8 / 4 turns or "fallback lines only" are out of date.
- 12.11.2026 Zafir's gestures said "her lips" → every character card has a `Pronouns` field and the prompt says "You are Zafir (he/him)"; the validator strips `*` and `_`.
- 18.11.2026 Render pipeline changed from HDRP to URP → ignore HDRP names (Physically Based Sky, HDAdditionalLightData, HDRP Volume overrides) in notes from 17.–18.11.2026.
- 17.11.2026 Engine changed back from Unreal Engine 5.8 to Unity 6.3 HDRP → ignore Unreal names (UObject, `U`/`A`/`F` prefixes, Blueprints, DataTables, `L_` levels, VibeUE) in notes from 10.11–16.11.2026; their design decisions still hold.

## 14. Session Handoff
- At the end of every session, update the Progress Tracker in `Docs/Production/production_pipeline.md` and write a short note in `Docs/Production/PROGRESS.md`: what was done, what is next, open problems.
- Tick the matching tasks on the phase's GitHub issue (Phase N = issue #N+2) and on the work plan page.
- Record only key prompts in the prompt log: the Google Sheet linked in `Docs/Production/PromptLog.md` (for the course Game Design Studio-III, shared with its instructor). About once a day, one short row for that day's big change (a big design decision, a new document or asset, or a new way of using AI); not every phase or message (repeated work such as the next phase shares one row). Main prompt as sent with only spelling fixed, one or two sentences per cell. If you cannot edit the sheet, put the row in the waiting table in `Docs/Production/PromptLog.md`.
- When the user says "continue where we left off": read `Docs/Production/PROGRESS.md` and the tracker, then start the first open phase.

## 15. Live Editor Control
- Use the Unity editor MCP bridge to inspect the open scene, GameObjects and the Console, to create assets and to enter Play Mode.
- Prove each change with a screenshot or Console lines. If the bridge is not connected, ask the user to paste Console errors and describe what they see in Play Mode.
- MISSING: which bridge (chosen in Phase 0 of the remake, 17.11.2026) and confirmation that it works on both PCs.
