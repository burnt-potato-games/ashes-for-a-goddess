# Ashes for a Goddess

> *"Some gods brighten the sky when they are born; others, when they die."*

A third-person narrative RPG / visual novel hybrid by **Burnt Potato Games (BPG)**, built in **Unity 6.3 LTS** (C#, URP) for the course *Game Design Studio-III*.

An assassin disguised as a dancer sneaks into Sama'zar, the palace of a king who burns a village every year to save a dying sun. You explore the palace, slip past guards, dance every night to keep your cover, and talk to the characters in your own words. They remember what you said: a rival assassin who slowly falls for you, and a king who has been hunting you all along.

| | |
|---|---|
| **Genre** | Third-person narrative RPG + visual novel; dark fantasy romance |
| **Platform** | Windows PC, keyboard and mouse |
| **Engine** | Unity 6.3 LTS (6000.3.27f2), C#, URP (HDRP until 18.11.2026) |
| **Play time** | About 45–60 minutes (*proposed*): 6 palace chapters, each a day and a night, the Chapter 7 spirit walk and a 2D Prologue and Epilogue |
| **Players** | Single player |
| **Rating target** | Teen |

## The game

- **Court of Whispers.** Each chapter is a day and a night in an open palace. By day, follow the chapter's question and two "do" objectives, find dancers, guards, servants and priests where the chapter puts them, and collect clues in the **Rumor Journal** (6 per chapter); any 3 open the chapter's key conversation with Zafir or Vashir.
- **A living palace.** About 10 courtiers, servants and guards give one line each that changes every chapter; the 8 real characters hold full conversations. The palace changes with the month: moon, banners, plum blossoms, more guards.
- **Free conversation.** Instead of picking from a list, type anything (up to 200 characters), or pick one of 3 suggested replies. Characters answer in character via an LLM with structured JSON output, remember what was said, and treat Sahra differently because of it.
- **Guards.** Patrols watch the halls. Running in view or entering restricted rooms raises Suspicion; hide behind curtains and lattice screens and eavesdrop on guard gossip for extra clues. Tail Zafir through the dark palace (Chapter 4) and shake off the king's servant who follows you (Chapter 5). At 100 Suspicion the chapter restarts from its checkpoint.
- **Nightly dance.** Every night Sahra performs to keep her cover: a short rhythm minigame (30 s on the first night, 45 s on the last). A good dance wins Favor and a secret; a clumsy one draws Suspicion.
- **The spirit chapter.** After the trap in Chapter 6, Sahra walks the empty, ghostly palace as a spirit and gathers six embers of her soul, each replaying a line the player really said, while Zafir's confession reaches her from the fire.
- **Fixed story, personal romance.** Main events and the ending are always the same; how the romance develops and what characters reveal depends on the player.
- **Characters stay in the world.** They only know a hand-written ~600-word lore bible, brush off off-topic questions in character, and can't reveal the twist early.
- **Built-in AI, always playable.** The AI model ships inside the game and runs on the player's PC: no account, no API key, no internet. If it fails or is too slow, pre-written offline dialogue trees and 142 fallback lines answer instead, so the whole game is still playable.

### Characters

| Character | Role |
|---|---|
| **Sahra** (player) | Sole survivor of the village Tamra; the desert's best assassin, disguised as a dancer |
| **Zafir** (LLM, 11 turns) | A dancer in the royal troupe, secretly a blade for hire; rival, ally and romance; calls her "Little Ember" |
| **Vashir** (LLM, 7 turns) | Priest-King of the Dunes, who feeds villages to the Sun Goddess |
| **Nura** (LLM, 5 turns) | Head of the royal dancers |
| **Captain Idris** (LLM, 5 turns) | Captain of the palace guard |
| **Omar, Ilyas, Tariq, Aisha** (LLM, 5 turns) | A palace servant, a temple priest, an off-duty guard and a second dancer, each holding clues |
| **The king's servant** (fixed lines) | Takes Sahra's cord and follows her |
| **Ambient NPCs** (one line) | About 10 courtiers, servants, guards, dancers and priests |

### Story structure

Prologue: Ash (2D) → 1. The Garden of Dusk → 2. The Practice Room → 3. The Private Dance → 4. The King's Favor → 5. Rooftop of Smoke → 6. The Trap → 7. The Pyre (spirit walk) → Epilogue: The Long Flame (2D)

The story spans one month, full moon to full moon, before the Festival of the Long Flame. Chapters 1–7 are played in 3D in the same palace; the main story and the ending are fixed, and the romance or comrade route changes the lines.

### Controls

| Input | Action |
|---|---|
| W A S D | Move |
| Shift | Run (raises Suspicion near guards) |
| Mouse | Orbit camera |
| E | Talk / interact / hide / pick up an ember |
| Type + Enter | Say anything |
| 1 / 2 / 3 | Pick a suggested reply |
| Tab | Rumor Journal (clues, conversation log, memories) |
| ← ↑ ↓ → | Dance keys (proposed) |
| Space | Advance cutscene text |
| Esc | Pause |

## Getting started

### Requirements
- **Unity 6.3 LTS, editor version 6000.3.27f2** (Unity Hub), the same version for both of us, with the **Windows Build Support** module.
- **Visual Studio 2022** (Community) with the "Game development with Unity" workload, or JetBrains Rider, for C#.
- **Git LFS**: install it once with `git lfs install` *before* cloning.
- An MCP bridge for the Unity editor for AI-agent editor access (chosen in Phase 0 of the remake; see `CLAUDE.md`).

### First open
1. `git lfs install`, then `git clone` this repo.
2. In Unity Hub: **Add project from disk**, pick the repository folder, and open it with 6000.3.27f2. The first import takes a few minutes.
3. Run `Tools/GetLocalLLM.ps1` once to download the built-in AI (llama-server + Qwen3.5-4B, about 2.7 GB, into the git-ignored `Assets/StreamingAssets/LLM`). On a PC with 4 GB of VRAM, set the user environment variable `ASHES_LLM_DEVICE=none` to run the AI on the CPU.
4. **Asset packs (not in git, each of us downloads them):**
   - *Toon Deserted Temples* (Unity Asset Store, in your own account): import it from the Package Manager (My Assets) into `Assets/Toon Deserted Temples/`.
   - *Quaternius characters* (free, CC0, https://quaternius.com): download **Universal Base Characters**, **Modular Character Outfits - Fantasy**, **Universal Animation Library** and **Universal Animation Library 2** (the "Standard" zips) into your **Downloads** folder, then in Unity click **Ashes > Characters > Import Quaternius Packs**. It extracts only the Unity parts into `Assets/ThirdParty/Quaternius/`; their `.meta` files are in git, so Sahra's and Zafir's prefabs find them.
5. Open `Assets/_Project/Scenes/Test.unity` and press **Play**.
6. Before you edit a binary asset (model, texture, audio), lock it: `git lfs lock Assets/_Project/...`. Unlock after your pull request is merged.

> **Status (17.11.2026):** The teacher asked us to build the game in Unity, so it is remade in Unity 6.3 LTS with HDRP. The Unity project is created in Phase 0 of the remake on 17.11.2026; until then this repository still holds the Unreal Engine version (10.11–16.11.2026), which stays in Git history. The design, story, data and AI decisions carry over unchanged. See `Docs/PROGRESS.md`.

### AI model and keys
The game needs **no API key**: the AI model is built in (decided 10.11.2026) and starts hidden on `127.0.0.1` with the game. An optional external OpenAI-compatible endpoint can be set in the game's AI settings; if it needs a key, the key is **never** committed, never put in `ProjectSettings/` or a ScriptableObject and never built into the game (environment variable `ASHES_LLM_API_KEY` or `Secrets/llm_key.txt`, git-ignored). Without the model, the game runs in offline mode.

## Project structure

```
Assets/_Project/
  Scripts/         C#: Core, Player, Dialogue, Gameplay, AI, UI, Data
  Tests/           EditMode (and PlayMode) tests
  Data/            Characters, Scenes, Lore, Clues, Dance (ScriptableObjects + CSV)
  Scenes/          Test, Title, Palace
  Cinematics/      Timelines
  Prefabs/  Art/  Audio/  Input/  UI/
Assets/StreamingAssets/LLM/   llama-server and the model (git-ignored)
Packages/  ProjectSettings/   Unity package list and settings (never the API key)
Docs/              gdd.md, design.md, technical_design.md, level-design.md,
                   production_pipeline.md, PROGRESS.md, debug.md, Licenses.md,
                   PromptLog.md, workplan/
Tools/             GetLocalLLM.ps1 (downloads the built-in AI)
```

### Conventions
- C#: PascalCase classes and files, one class per file, interfaces start with `I`; namespaces `Ashes.<Folder>`.
- Assets: `P_` prefabs, `M_` materials, `T_` textures, `SO_` ScriptableObjects, `UI_` UI documents and prefabs, `VFX_` effects, `TL_` Timelines, `AN_` animation clips, `AC_` Animator Controllers (full list in `Docs/design.md` section 9).
- Every AI-assisted C# file starts with: `// AI-assisted: <tool>, <date>, <what>. Reviewed by <name>.`
- No `Update()` unless something must run every frame; use events and coroutines.

### Branching
- `main` always opens and runs.
- Work on `feature/<name>-<task>` branches, open a pull request, the other team member reviews, and merge only when the `Palace` scene plays.
- Scenes and prefabs are text (Force Text serialization) and merge with Unity Smart Merge; models, textures, audio, video and fonts are stored with **Git LFS** (see `.gitattributes`) and are lockable.
- Only one person edits the `Palace` scene at a time; build rooms as prefabs so we can work on different rooms at once.

## Planning
- Work plan (day by day, 09.11 – 20.12.2026, final build Sat 19.12): `Docs/workplan/index.html`
- Phases and tracker: `Docs/production_pipeline.md` (Phase N = GitHub issue #N+2)
- Task board: GitHub Projects (kept by Merve)
- Story, cards, clues, barks and lines: the team's Master Lore document (single source for all game text)

## Team

| Member | Role |
|---|---|
| Merve Özal | Team Lead, Level Designer, Narrative Lead, Lead Programmer, Audio Designer (level, story and data, all gameplay code, music and sound, packaging) |
| Tuana Tuna | Lead Artist, UI Artist, VFX Artist, Narrative Designer (art, UI, VFX, dance charts and animations, cutscenes, credits, playtests; reviews the writing) |

## AI disclosure
This project uses AI tools during development (see the GDD's AI Tool Plan and `Docs/PromptLog.md`). The in-game characters are powered by a built-in LLM (Qwen3.5-4B via llama.cpp). The story, twist, lore bible and key lines are the team's own; game-data lines (cards, clues, barks, fallback lines, offline trees) were drafted with Claude from the team's story and are reviewed and rewritten by the team. This repository's setup, planning documents and parts of the code were drafted with Claude and reviewed by the team (see the AI-assisted headers).

## Working with Codex

Claude and Codex use the same gameplay rules and branch/LFS workflow. Codex reads `AGENTS.md`, which points to `CLAUDE.md`, `SKILL.md` and the project design documents. Keep shared decisions in those documents rather than in private chat history.
