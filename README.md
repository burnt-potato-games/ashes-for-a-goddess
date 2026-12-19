# Ashes for a Goddess

> *"Some gods brighten the sky when they are born; others, when they die."*

A third-person narrative RPG / visual novel hybrid by **Burnt Potato Games (BPG)**, built in **Unity 6.3 LTS (C#, URP)** for the course **Game Design Studio-III** and **Game Audio Design**.

An assassin disguised as a dancer sneaks into Sama'zar, the palace of a king who burns a village every year to save a dying sun. You explore the palace, slip past guards, dance every night to keep your cover, and talk to the characters in your own words. They remember what you said: a rival assassin who slowly falls for you, and a king who has been hunting you all along.

---

## Project Overview

| Attribute | Details |
| :--- | :--- |
| **Genre** | Third-person narrative RPG + visual novel; dark fantasy romance |
| **Platform** | Windows PC (Keyboard & Mouse) |
| **Engine** | Unity 6.3 LTS (`6000.3.27f2`), C#, URP *(HDRP until 18.11.2026)* |
| **Play Time** | ~45–60 minutes (proposed): 6 palace chapters (day & night), Chapter 7 spirit walk, 2D Prologue & Epilogue |
| **Players** | Single-player |
| **Rating Target** | Teen |

---

## Team

| Full Name | Student Number | GitHub Username | Role |
| :--- | :--- | :--- | :--- |
| **Merve Özal** | `[240404057]` | `@[mrvozal9]` | Level Designer, Narrative Lead, Programmer, Animation Implementation, Sound Designer, Audio Implementation (level, story & data, gameplay code,ambiance music, audio integration, packaging) |
| **Tuana Tuna** | `[230404043]` | `@[tuanatuna]` | Lead Artist, Character Designer, UI Artist, VFX Artist, Narrative Designer, Sound Designer, Sound Implementation, (art, UI, VFX, background music & SFX music, audio integration, Characters, 2D Animated Cutscenes) |
| **Kayra Cem** | `[230404016]` | `@[KayraCem]` | Additional VFX and animations |

---

## Core Gameplay & Features

- **Court of Whispers:** Each chapter spans a day and a night in an open palace. By day, follow the chapter's guiding question and two "do" objectives, locate dancers, guards, servants, and priests, and collect clues in the **Rumor Journal** (6 per chapter; any 3 unlock the chapter's key conversation with Zafir or Vashir).
- **A Living Palace:** ~10 ambient courtiers, servants, and guards deliver single-line barks that update every chapter, while 8 core characters hold full conversations. The palace transforms across the month—changing moon phases, festival banners, plum blossoms, and heightened guard patrols.
- **Free Conversation (Local LLM):** Type anything (up to 200 characters) or pick one of 3 suggested replies. Characters answer in character via a built-in LLM with structured JSON output, remember what was said, and treat Sahra differently because of it.
- **Stealth & Patrols:** Running in line of sight or entering restricted rooms raises **Suspicion**; hide behind curtains and lattice screens or eavesdrop on guard gossip for extra clues. Tail Zafir (Ch 4) and shake off the king's servant following you (Ch 5). At 100 Suspicion, the chapter restarts from its checkpoint.
- **Nightly Dance Minigame:** Every night Sahra performs a 4-lane rhythm minigame (30 s on Night 1 up to 45 s on Night 6) to keep her cover. A good dance wins the King's Favor and a secret; a clumsy one draws Suspicion.
- **The Spirit Chapter:** After the trap in Chapter 6, Sahra walks the ghostly palace as a spirit and gathers six embers of her soul—each replaying a line the player really said—while Zafir's confession reaches her from the fire.
- **Fixed Story, Personal Romance:** Main events and the ending stay the same; how the romance develops and what characters reveal depends on the player.
- **Grounded Lore & Offline Fallback:** Characters only know a ~600-word lore bible and cannot spoil twists early. The AI model ships inside the game and runs locally on the player's PC (no account, API key, or internet). If it fails or is too slow, pre-written offline dialogue trees and 142 fallback lines take over seamlessly.

---

## Characters

| Character | Role |
| :--- | :--- |
| **Sahra (Player)** | Sole survivor of the burned village Tamra; the desert's best assassin, disguised as a dancer. |
| **Zafir** *(LLM, 11 turns)* | A dancer in the royal troupe and secretly a blade for hire; rival, ally, and romance; calls her *"Little Ember."* |
| **Vashir** *(LLM, 7 turns)* | Priest-King of the Dunes, who feeds villages to the dying Sun Goddess. |
| **Nura** *(LLM, 5 turns)* | Head of the royal dancers. |
| **Captain Idris** *(LLM, 5 turns)* | Captain of the palace guard. |
| **Omar, Ilyas, Tariq, Aisha** *(LLM, 5 turns)* | A palace servant, a temple priest, an off-duty guard, and a second dancer, each holding clues. |
| **The King's Servant** *(Fixed lines)* | Takes Sahra's cord and follows her. |
| **Ambient NPCs** *(One-line barks)* | ~10 courtiers, servants, guards, dancers, and priests reacting per chapter. |

---

## Story Structure

`Prologue: Ash (2D)` → `1. The Garden of Dusk` → `2. The Practice Room` → `3. The Private Dance` → `4. The King's Favor` → `5. Rooftop of Smoke` → `6. The Trap` → `7. The Pyre (Spirit Walk)` → `Epilogue: The Long Flame (2D)`

The story spans one lunar month (full moon to full moon) before the **Festival of the Long Flame**. Chapters 1–7 play in 3D inside the palace; the main story and ending are fixed, while dialogue shifts between the romance and comrade routes.

---

## Controls

| Input | Action |
| :--- | :--- |
| `W` `A` `S` `D` | Move |
| `Shift` | Run *(raises Suspicion near guards)* |
| `Mouse` | Orbit camera |
| `E` | Talk / interact / hide / pick up an ember |
| `Type` + `Enter` | Say anything in conversation |
| `1` / `2` / `3` | Pick a suggested reply |
| `Tab` | Rumor Journal *(clues, conversation log, memories)* |
| `M` | Palace Map |
| `←` `↑` `↓` `→` | Dance keys *(proposed)* |
| `Space` | Advance cutscene text |
| `Esc` | Pause |

---

## Getting Started

### Requirements
- **Unity 6.3 LTS** (`6000.3.27f2`) via Unity Hub with the **Windows Build Support** module.
- **Visual Studio 2022 (Community)** with *"Game development with Unity"* (or JetBrains Rider).
- **Git LFS:** Run `git lfs install` once before cloning.
- An MCP bridge for Unity Editor AI-agent access (configured in Phase 0; see `CLAUDE.md`).

### First Open
1. Run `git lfs install`, then `git clone` this repository.
2. In **Unity Hub**, select **Add project from disk**, choose the repo folder, and open it with `6000.3.27f2`.
3. Run `Tools/GetLocalLLM.ps1` once to download the built-in AI (`llama-server` + `Qwen3.5-4B`, ~2.7 GB, into git-ignored `Assets/StreamingAssets/LLM/`). On PCs with 4 GB VRAM, set the user environment variable `ASHES_LLM_DEVICE=none` to run on CPU.
4. Import external asset packs (not in Git):
   - **Toon Deserted Temples** (Unity Asset Store): Import via Package Manager (*My Assets*) into `Assets/Toon Deserted Temples/`.
   - **Quaternius Characters** (CC0, [quaternius.com](https://quaternius.com)): Download *Universal Base Characters*, *Modular Character Outfits - Fantasy*, *Universal Animation Library*, and *Universal Animation Library 2* ("Standard" zips) into Downloads, then in Unity click `Ashes > Characters > Import Quaternius Packs`.
5. Open `Assets/_Project/Scenes/Title.unity` and press **Play**.
6. Lock binary assets before editing (`git lfs lock Assets/_Project/...`) and unlock after merging your pull request.

> **Status (17.11.2026):** Remade in **Unity 6.3 LTS** per instructor feedback (earlier Unreal Engine prototype from 10.11–16.11.2026 remains in Git history). All design, story, data, and AI architecture carry over. See `Docs/Production/PROGRESS.md`.

### AI Model & Keys
No API key is required; the AI model is built in and launches locally on `127.0.0.1`. An optional external OpenAI-compatible endpoint can be set in AI Settings via the git-ignored `ASHES_LLM_API_KEY` environment variable or `Secrets/llm_key.txt`. Without a model, the game runs in offline mode.

---

## Project Structure & Workflow

- **Folders:** `Assets/_Project/` (`Scripts/`, `Tests/`, `Data/`, `Scenes/`, `Cinematics/`, `Prefabs/`, `Art/`, `Audio/`, `Input/`, `UI/`), `Docs/` (`Design/gdd.md`, `Design/design.md`, `Tech/technical_design.md`, `Design/level-design.md`, `Production/production_pipeline.md`, `Production/PROGRESS.md`, `Production/Licenses.md`, `Production/PromptLog.md`, `Design/sound-list.md`), `Tools/GetLocalLLM.ps1`.
- **Conventions:** `PascalCase` C# classes (namespace `Ashes.<Folder>`), event/coroutine-driven logic over `Update()`, asset prefixes (`P_`, `M_`, `T_`, `SO_`, `UI_`, `VFX_`, `TL_`, `AN_`, `AC_`, `S_`), and `// AI-assisted:` headers on AI-drafted code.
- **Branching:** `main` always opens and runs. Work on `feature/<name>-<task>` branches, review via Pull Requests, lock LFS binary files when editing, and only edit `Palace.unity` one person at a time.

---

## AI Disclosure

This project uses AI tools during development and runtime (logged in `Docs/Production/Licenses.md` and `Docs/Production/PromptLog.md`):
- **In-Game AI:** Character dialogue runs locally via `Qwen3.5-4B` (`llama.cpp`).
- **Development Assistance:** The story, twist, lore bible, and key scenes are the team's own; secondary game lines, docs, and code scaffolding were drafted with **Claude** and reviewed/edited by the team.
- **Audio Generation:** Music loops, dance songs, and SFX are generated via **ElevenLabs** and **Stable Audio** under permitted terms, edited in Audacity, and documented in `Docs/Production/Licenses.md`.

---

## Sound Design & Sound List

### Audio Direction ("Sand · Shimmer · Gold")
All music, stingers, and bells are written in **D Hijaz (Phrygian dominant)** so cues layer without clashing. The score blends desert-epic drones, wind-blown sand, oud, qanun, ney flute, and frame drums with recurring character leitmotifs—a breathy wordless female vocal for Sahra (*Ember theme*), soft male humming for Zafir (*Harvest song*), low male choir hums for Vashir (*Wrong blessing*), and low brass swells for the dying sun (*Long Flame*). Gameplay features spatial 3D palace ambience, barefoot vs. armored guard footsteps, heartbeat stealth drones, 6 scaling dance tracks (100–126 BPM), Celestial UI chimes, and wordless character murmurs.

### Core Sound List (Must-Have `M` & Key `S` Clips)
*(Full 225-clip breakdown, variations, and prompts are maintained in `Docs/Design/sound-list.md`.)*

| Clip Name | Group | Trigger / Usage | Length | Prio | Tool | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `S_Music_Menu` | Music (2D) | Title screen loop (60 BPM) | 80 s (Loop) | **M** | Stable Audio | Planned |
| `S_Music_PalaceDay` | Music (2D) | Daytime palace exploration, Ch 1–5 (72 BPM) | 80 s (Loop) | **M** | Stable Audio | Planned |
| `S_Music_PalaceNight` | Music (2D) | Nighttime exploration before dance (60 BPM) | 80 s (Loop) | S | Stable Audio | Planned |
| `S_Music_Stealth` | Music (2D) | Tailing Zafir / evading servant (90 BPM) | 64 s (Loop) | S | Stable Audio | Planned |
| `S_Music_Romance` | Music (2D) | Zafir key scenes, rehearsal, rooftop (60 BPM) | 96 s (Loop) | S | ElevenLabs Music | Planned |
| `S_Music_Vashir` | Music (2D) | Vashir audiences & Ch 6 trap (60 BPM) | 80 s (Loop) | S | Stable Audio | Planned |
| `S_Music_GhostPalace` | Music (2D) | Chapter 7 spirit walk ambient score | 120 s (Loop) | S | Stable Audio | Planned |
| `S_Music_Finale` | Music (2D) | Final ember transformation & Epilogue | 120 s | S | ElevenLabs Music | Planned |
| `S_Dance_Night1` | Music (2D) | Night 1 rhythm minigame (100 BPM) | 30 s | **M** | Stable Audio | Planned |
| `S_Dance_Night2`–`6` | Music (2D) | Nights 2–6 rhythm tracks (90–126 BPM) | 33–45 s | S | Stable Audio | Planned |
| `S_Motion_Eclipse` | UI / Stinger | Day-to-night eclipse transition | 6 s | **M** | ElevenLabs SFX | Planned |
| `S_Motion_EmberBurn` | UI / Stinger | Chapter transition & restart burn | 4 s | **M** | ElevenLabs SFX | Planned |
| `S_Stinger_ChapterReveal` | UI / Stinger | Chapter title card reveal | 7 s | **M** | ElevenLabs SFX | Planned |
| `S_Stinger_Caught` | UI / Stinger | Suspicion reaches 100 (caught) | 3 s | **M** | ElevenLabs SFX | Planned |
| `S_Amb_DesertWind_Far` | SFX (2D) | Continuous outdoor desert wind bed | 90 s (Loop) | **M** | Stable Audio | Planned |
| `S_Amb_Garden_Night` | SFX (2D) | Garden of Dusk hub ambience | 90 s (Loop) | **M** | Stable Audio | Planned |
| `S_Amb_ThroneHall_Court` | SFX (2D) | Daytime Throne Hall royal court bed | 90 s (Loop) | **M** | Stable Audio | Planned |
| `S_Crowd_Murmur_Court` | SFX (3D) | Royal court walla near nobles | 60 s (Loop) | **M** | Stable Audio | Planned |
| `S_Fountain_Loop` | SFX (3D) | Central courtyard fountain landmark | 20 s (Loop) | **M** | ElevenLabs SFX | Planned |
| `S_Fire_Brazier` | SFX (3D) | Palace braziers and fire bowls | 15 s (Loop) | **M** | ElevenLabs SFX | Planned |
| `S_Step_Sahra_Stone_Walk` | SFX (3D) | Sahra barefoot walk (6 variations) | 0.5 s | **M** | ElevenLabs SFX | Planned |
| `S_Step_Sahra_Stone_Run` | SFX (3D) | Sahra barefoot run (6 variations) | 0.5 s | **M** | ElevenLabs SFX | Planned |
| `S_Step_Guard_Stone` | SFX (3D) | Armored guard patrol boots (6 variations) | 0.5 s | **M** | ElevenLabs SFX | Planned |
| `S_Suspicion_Rise` | SFX (2D) | Rising tension drone when spotted by guard | 4 s (Loop) | **M** | ElevenLabs SFX | Planned |
| `S_Bell_Nightfall` | SFX (3D) | Bronze temple bell summoning to dance | 8 s | **M** | ElevenLabs SFX | Planned |
| `S_Clue_New` | SFX (2D) | New clue added to Rumor Journal | 1.5 s | **M** | ElevenLabs SFX | Planned |
| `S_Dance_Hit_Perfect` | SFX (2D) | Brass finger cymbal (`zill`) on Perfect hit | 0.4 s | **M** | ElevenLabs SFX | Planned |
| `S_Dance_Miss` | SFX (2D) | Muffled thump on missed dance note | 0.3 s | **M** | ElevenLabs SFX | Planned |
| `S_Dance_Result_Good` | SFX (2D) | Royal court applause (>80% dance score) | 5 s | **M** | ElevenLabs SFX | Planned |
| `S_UI_Crescent_Hover` | UI (2D) | Pause menu crescent gem hover glint | 0.4 s | **M** | ElevenLabs SFX | Planned |
| `S_UI_Hover` / `Confirm` / `Back` | UI (2D) | Core menu navigation ticks & shimmers | 0.2–0.5 s | **M** | ElevenLabs SFX | Planned |
