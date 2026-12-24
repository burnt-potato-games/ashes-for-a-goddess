# Ashes for a Goddess

> *"Some gods brighten the sky when they are born; others, when they die."*

A third-person narrative RPG / visual novel hybrid by **Burnt Potato Games (BPG)**, built in **Unity 6.3 LTS (C#, URP)** for the course **Game Design Studio-III** and **Game Audio Design**.

An assassin disguised as a dancer sneaks into Sama'zar, the palace of a king who burns a village every year to save a dying sun. You explore the palace, slip past guards, dance every night to keep your cover, and talk to the characters in your own words. They remember what you said: a rival assassin who slowly falls for you, and a king who has been hunting you all along.

[Game Audio Design Gameplay Video With Audio Annotations](https://drive.google.com/file/d/1jXBqBX7Au0jT9XGMuN9ThjwizRMAUaZm/view?usp=sharing)

[Build Link](https://drive.google.com/file/d/1X82DRFL27fh3ENfVT_O8nbCriTVXr7jo/view?usp=drive_link)
[Gameplay Video](https://drive.google.com/file/d/1lXE8bu2kzWqsWkn8sWsDyKK_SicMNQCT/view?usp=drive_link)
[Trailer Video](https://drive.google.com/file/d/10vbTD01BiMB_3MOk3ycp0lneCUXRqK_4/view)
[Prompt Log](https://docs.google.com/spreadsheets/d/1D1uqRMgC_2E4n-PsOUjiOAxivMPjW9H0ComF00bLa40/edit?gid=959349171#gid=959349171)
[Task Board](https://github.com/users/mrvozl9/projects/1/views/1)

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
| **Tuana Tuna** | `[230404043]` | `@[tuanatuna]` | Lead Artist, Character Designer, UI Artist, Narrative Designer, Sound Designer, Sound Implementation, (art, UI, background music & SFX music, audio integration, Characters, 2D Animated Cutscenes) |
| **Kayra Cem Gökmen** | `[230404016]` | `@[KayraCem]` |  VFX and Animations (Water Interaction, Wind and Sand VFX, NPC Animation Additions|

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

## Playtesting

We held a playtest session with our Game Audio class instructor and other teams from the class. Their feedback led to these changes:

| Date | Players | What was played | What we changed |
| :--- | :--- | :--- | :--- |
| 18.12.2026 | Deniz Hoca, Game Audio class instructor | Windows build (Ashes-1218) | Jump and crouch animations; bridges and invisible walls at water edges |
| 18.12.2026 | Another team in the Game Audio class | Windows build (Ashes-1218) | Map opens on Sahra's current area with Desert and Palace pages; role names for everyday speakers; fire lighting corrected |
| 18.12.2026 | Another team in the Game Audio class | Windows build (Ashes-1218) | Gold name labels on talkable characters (Zafir in red); fullscreen option; brighter default exposure; lamps switched off in daylight |

---

## AI Disclosure

This project uses AI tools during development and runtime (logged in `Docs/Production/Licenses.md` and `Docs/Production/PromptLog.md`):
- **In-Game AI:** Character dialogue runs locally via `Qwen3.5-4B` (`llama.cpp`).
- **Development Assistance:** The story, twist, lore bible, and key scenes are the team's own; secondary game lines, docs, and code scaffolding were drafted with **Claude** and reviewed/edited by the team.
- **Audio Generation:** Music loops, dance songs, and SFX are generated via **ElevenLabs** and **Stable Audio** under permitted terms, edited in Audacity, and documented in `Docs/Production/Licenses.md`.

---

## Sound Design & Sound List

### Audio Direction ("Sand · Shimmer · Gold")
All music, stingers, and bells are written in **D Hijaz (Phrygian dominant)** so cues layer without clashing. The score blends desert-epic drones, wind-blown sand, oud, qanun, ney flute, and frame drums with recurring character leitmotifs—a breathy wordless female vocal for Sahra (*Ember theme*), soft male humming for Zafir (*Harvest song*), low male choir hums for Vashir (*Wrong blessing*), and low brass swells for the dying sun (*Long Flame*). Gameplay features spatial 3D palace ambience, barefoot vs. armored guard footsteps, heartbeat stealth drones, dance songs whose tempo rises night by night (90–124 BPM), Celestial UI chimes, and wordless character murmurs.

The mastered sound set (`Sounds_Mastered_09-12`, 09.12.2026) holds **237 WAV files** for about **120 different sounds**. All files share one tone curve and one reverb hall (the "Sama'zar" sound). Every sound, its trigger and its source are listed below.

### Course Audio Requirements

| Requirement | How *Ashes for a Goddess* meets it | Status |
| :--- | :--- | :--- |
| At least one own recording used in the game | Two shore ambience loops and three footstep sets | Implemented |
| At least 15 different sounds | About 120 different sounds in 237 files (music, ambience, foley, SFX, UI, voices) | Met |
| At least 4 trigger types | UI click, key press / interaction, movement (footsteps), distance (3D loops), entering an area (ambience beds), game state (suspicion, caught, night survived, dance results) | Met (6 types) |
| All four categories: ambience, foley, SFX, UI | Ambience: 18 beds + 8 world loops. Foley: 35 (steps, armour, doors, cloth, knife). SFX: 77 (magic, transitions, clues, stealth, dance, voices). Music: 18. UI: 81 | Met |
| Audio Mixer with Music, SFX and Ambience groups; every AudioSource routed | Mixer `AM_Main` (`Assets/_Project/Audio/Resources/Mixer/`): Master → **Music**, **SFX**, **Ambience**, **UI**, **Voice**. `GameAudio` routes the sources it creates; `AudioMixing` sweeps each scene for any AudioSource without a group and routes it (loops and `amb` sounds → Ambience) | Met |
| At least one sound with variation | `SoundBank` picks a random take (`_01`, `_02`, … `_Alt01`) and never the same take twice in a row. Footsteps also get a random volume (0.94–1.0); each NPC voice gets its own fixed pitch (0.94–1.06) | Met |
| Correct 2D / 3D settings | World sounds are mono and 3D (`spatialBlend = 1`, linear roll-off: one-shots 2–25 m, fire 1.5–12 m, fountain 1.5–16 m). Music, dance songs, ambience beds and UI are stereo and 2D (`spatialBlend = 0`) | Met |
| Source documentation | Project links identify local files. They do not establish authorship or permission to reuse a sound. | 17 sound rows have incomplete credits or permissions |

### Audio File Rules

| Rule | Our files | Status |
| :--- | :--- | :--- |
| WAV, 48 kHz, 16-bit | All 237 files | Met |
| Normalized to about −1 dB | Peaks under −1 dB; fire crackle loops peak at about −0.5 dB | Met (fire loops slightly hotter) |
| Mono in the world, stereo for music and ambience beds | Mono: steps, foley, doors, knife, fire, fountain, voices. Stereo: music, ambience, UI, magic | Met |
| No silence at the start | One-shots trimmed to start at 0 ms | Met |
| No fades on loops | Loops have no fade-in or fade-out; their ends are crossfaded into their starts (music 0.5 s, ambience and fire 2 s) | Met |
| Names `category_object_action_01.wav`, lower case, no spaces, no Turkish characters | No spaces or Turkish characters, and takes are numbered `_01`. The names use the project's `S_` PascalCase convention (`S_Step_Sahra_Sand_01.wav`), which `SoundBank` loads by name | To do: rename to lower case, with the code change |

### Trigger Types

| Trigger | Used by |
| :--- | :--- |
| **UI click** | Menus, conversation, journal, map, pause menu |
| **Key press / interaction** | `Tab` journal, `M` map, `Esc` pause, `E` talk / hide / pick up, `Enter` send, `Space` advance text, dance arrow keys |
| **Movement** | Footsteps (walk and run sets per surface), armour, silk, anklet bells |
| **Distance (3D)** | Fire, fountain, ember and guard sounds get louder as Sahra comes closer |
| **Entering an area** | Ambience beds fade in when Sahra enters a room or the garden; restricted rooms play a warning |
| **Game state** | Suspicion rising / clearing, caught, day → night, night survived, chapter start and end, dance results, death |

### Sound List

#### Own Recordings – Shore

We recorded these sounds ourselves and edited them into 14 WAV clips in [Shore_HandmadeSFX](Assets/_Project/Audio/Resources/Shore_HandmadeSFX/). Each footstep sound has four variations.

| Sound | WAV files | In-game trigger | Source | Recorded by | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Wind | `Wind_Loop.wav` | Loops outdoors | Own recording | Merve Özal | Implemented |
| Ripples and surf | `Ripples_Surf_Loop.wav` | Fades in while Sahra wades | Own recording | Merve Özal | Implemented |
| Water footsteps | `Water_Step_01.wav`–`04.wav` | Plays with each step in water | Own recording | Merve Özal | Implemented |
| Sand footsteps | `Sand_Step_01.wav`–`04.wav` | Fades out as Sahra’s feet dry after leaving the water | Own recording | Merve Özal | Implemented |
| Pebble footsteps | `Pebble_Step_01.wav`–`04.wav` | Plays when villagers and pilgrims walk on sand | Own recording | Tuana Tuna | Implemented |

**Columns:** *Takes* = number of files (the game picks one at random). *Group* = Audio Mixer group. *Source* = a link, or the AI tool and prompt. **EL-M** = ElevenLabs Music, **EL-SFX** = ElevenLabs Sound Effects, **SA** = Stable Audio. Prompts marked *(PDF)* come from the ElevenLabs prompt sheet of 11.12.2026; the others from `Docs/Design/sound-list.md`.

**ElevenLabs Music endings (added to every prompt marked PDF):**
- *Background music:* `dark cinematic Middle Eastern desert fantasy, deep sub-bass drones, distant low throat-singing-like textures, oud, ney flute, qanun, frame drums, sparse and spacious, mysterious and grand` + `instrumental only, no vocals, seamless loop: no intro, no fade-in, no ending, no fade-out, the last bar flows straight back into the first, steady tempo throughout, cinematic game soundtrack mixed for background under dialogue`
- *Dance songs:* `instrumental only, no vocals, starts immediately on the first downbeat with drums, no intro, no tempo changes, constant BPM, strong clear darbuka and frame drum beat on every beat, rhythm-game friendly, Middle Eastern belly dance style, oud, qanun, ney, dark fantasy palace`
- *Footsteps (EL-SFX, 0.5 s, prompt influence 70–80 %):* `single footstep only, one impact at the very start, no second step, no reverb, no music, close mic, clean`

#### Music (2D, stereo, group Music, −20 LUFS; dance songs −16 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Music_Menu` | 2 (`_Alt01` 78 s, `_Alt02` 30 s) | Loop | Game state: title screen | EL-M *(PDF)*: "slow solemn main theme for a title screen, a lone ney flute melody over a warm low drone, hint of a distant female choir pad, sacred fire and a dying sun, 60 BPM" |
| `S_Music_PalaceDay` | 1 | 29 s loop | Game state: day exploration | EL-M *(PDF)*: "calm sunlit palace courtyard, gentle oud and qanun patterns, soft hand percussion, curious but uneasy undertone, 80 BPM, D Phrygian dominant" |
| `S_Music_HallRehearsal` | 1 | 80 s loop | Daytime rehearsal in the Hall of Dancers | [Original 96 BPM instrumental](Assets/_Project/Audio/Resources/Music/01_Music/S_Music_HallRehearsal.wav), composed and synthesized with Codex and NumPy on 21.12.2026. No external samples. |
| `S_Music_PalaceDay_Ch4` | 1 | 29 s loop | Game state: day, Chapter 4 | EL-M *(PDF)*: "festive royal court preparing for a celebration, brighter oud and riq tambourine, light hand claps, still a cold tension underneath, 92 BPM" |
| `S_Music_PalaceNight` | 1 | 29 s loop | Game state: night exploration | EL-M *(PDF)*: "quiet palace at night under the moon, slow low strings and soft ney, crickets-like shimmer, lonely and secretive, 66 BPM" |
| `S_Music_Stealth` | 1 | 29 s loop | Game state: tailing Zafir / evading the servant | EL-M *(PDF)*: "tense sneaking music, muted pulsing low drum, pizzicato strings, short plucked oud stabs, held breath feeling, 100 BPM" |
| `S_Music_Tension` | 1 (`_Alt01`) | 29 s loop | Game state: suspicion closing in | EL-M *(PDF)*: "rising danger, low ostinato strings, heartbeat-like frame drum, dissonant swells, suspicion closing in, 100 BPM" |
| `S_Music_Journal` | 1 | 29 s loop | Key press: `Tab` opens the Rumor Journal | EL-M *(PDF)*: "soft reflective puzzle-solving music, delicate qanun arpeggios, warm pads, thoughtful and intimate, 72 BPM" |
| `S_Music_Vashir` | 1 | 29 s loop | Game state: Vashir audiences, Ch 6 trap | EL-M *(PDF)*: "theme of a cruel god-king, slow heavy low brass and deep drums, ominous choir pad, regal and menacing, 60 BPM" |
| `S_Music_GhostPalace` | 1 (`_Alt01`) | 78 s loop | Game state: Chapter 7 spirit walk | EL-M *(PDF)*: "ghostly spirit walk through a burned palace, airy reversed textures, faint distant choir, glassy bells, ethereal and grieving, free slow tempo" |
| `S_Music_Lib_DarkSahara` | 1 | 78 s loop | Spare track | Library track: [Project WAV](Assets/_Project/Audio/Resources/Music/01_Music/S_Music_Lib_DarkSahara.wav) — original creator and licence undocumented |
| `S_Music_Lib_ArabicOud` | 1 | 30 s loop | Spare track | Library track: [Project WAV](Assets/_Project/Audio/Resources/Music/01_Music/S_Music_Lib_ArabicOud.wav) — original creator and licence undocumented |
| `S_Music_Lib_MysteriousMotif` | 1 | 10 s | Spare sting | Library track: [Project WAV](Assets/_Project/Audio/Resources/Music/01_Music/S_Music_Lib_MysteriousMotif.wav) — original creator and licence undocumented |
| `S_Dance_Night1` | 1 | 30 s | Game state: Night 1 dance | EL-M *(PDF)*: "90 BPM, mysterious and cautious first performance in a dusky garden, sparse, hypnotic, building slowly" |
| `S_Dance_Night3` | 1 | 30 s | Game state: Night 3 dance | EL-M *(PDF)*: "100 BPM, seductive private dance for a dangerous king, slow sensual groove, low strings, candlelit" |
| `S_Dance_Night5` | 1 | 46 s | Game state: Night 5 dance | EL-M *(PDF)*: "116 BPM, romantic duet dance between two dancers, intertwined oud and ney melodies, passionate" |
| `S_Dance_Night6` | 1 | 49 s | Game state: Night 6 dance | EL-M *(PDF)*: "124 BPM, frantic ominous final dance before a trap, driving drums, rising dissonance, fire and danger" |
| `S_Dance_OneSong` | 1 | 49 s | Game state: any night without its own song | [Stable Audio design prompt](Docs/Design/sound-list.md#L257) for a 49 s court dance at 104 BPM. The final track's origin is undocumented. |

#### Ambience (2D beds, stereo, group Ambience, −28 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Amb_DesertWind_Far` | 4 (`_01`–`_03` + base) | 46–90 s loop | Entering an area: outdoors | [Desert wind 1](https://pixabay.com/sound-effects/nature-desert-wind-1-350398/) (Pixabay, TanwerAman) + SA: "Distant desert wind ambience, soft endless wind over dunes, fine sand grains hissing over stone, deep low rumble, no music, no voice, seamless loop" |
| `S_Amb_Wind_Soft` | 1 | 6 s | Entering an area: outdoors (gust layer) | [Desert wind 1](https://pixabay.com/sound-effects/nature-desert-wind-1-350398/) (Pixabay, TanwerAman) |
| `S_Amb_MysticDesert` | 1 | 12 s | Game state: magic moments | [Project WAV](Assets/_Project/Audio/Resources/UI/03_Ambience_Wind_Desert/S_Amb_MysticDesert_Loop_01.wav) — original creator and licence undocumented |
| `S_Amb_AtmosphericTexture` | 1 | 31 s loop | General bed | No matching WAV under this name in the project audio folder. Original source unknown. |
| `S_Amb_Garden_Day` | 2 (base + `_Alt01`) | 88–90 s loop | Entering an area: garden by day | SA: "Hot palace courtyard by day, dry wind, sand hiss, a few distant birds, far voices of servants, cloth flapping, no music, seamless loop" |
| `S_Amb_Garden_Night` | 1 | 88 s loop | Entering an area: garden at night | SA: "Palace garden at dusk ambience, gentle warm wind, leaves rustling, crickets, distant murmuring court, soft sand blowing over stone paths, no music, seamless loop" |
| `S_Amb_Garden_Night_Lib` | 1 | 90 s loop | Entering an area: garden at night (alternative) | Library recording: No matching WAV under this name in the project audio folder. Original source unknown. |
| `S_Amb_ThroneHall_Court` | 2 (base + `_Alt01`) | 21–84 s loop | Entering an area: Throne Hall | SA: "Large stone throne hall with a royal court, low polite crowd murmur with no clear words, robes rustling, fire bowls crackling, echo of footsteps, no music, seamless loop" |
| `S_Amb_DancersQuarters` | 1 | 84 s loop | Entering an area: dancers' quarters | SA: "Quiet women's quarters ambience, soft room tone, distant women chatting and laughing softly, small bells now and then, silk rustling, oil lamp hiss, no music, seamless loop" |
| `S_Amb_GuardPost` | 1 (`_Alt01`) | 78 s loop | Entering an area: guard post | SA: "Guard post at a palace gate at night, brazier crackling, armor clinking, men talking low far away, a horse snorting in the distance, desert wind outside the walls, no music, seamless loop" |
| `S_Amb_Rooftop` | 1 (`_Alt01`) | 46 s loop | Entering an area: rooftops (Ch 5) | SA: "Palace rooftop at night, strong desert wind, smoke and fire crackle far below, faint city sounds far away, sand blowing across the stone, no music, seamless loop" |
| `S_Amb_Prologue_Fire` | 1 (`_Alt01`) | 90 s loop | Game state: Prologue | SA: "Village burning at night, big fire roar, wooden beams cracking and collapsing, wind, distant people crying out softly (not graphic), no music, seamless loop" |
| `S_Amb_Ch7_Ghost` | 1 (`_Alt01`) | 31 s loop | Game state: Chapter 7 | SA: "Ghostly muffled ambience, as if underwater, ash wind drifting upward, distant festival crowd and fire heard through walls, faint reversed whispers, no music, seamless loop" |
| `S_Crowd_Murmur_Court` | 1 | 23 s loop | Entering an area: near the court | SA: "Royal court crowd walla in a stone hall, polite low murmuring men and women, no clear words, seamless loop, no music" |
| `S_Crowd_Murmur_Small` | 1 (`_Alt01`) | 23 s loop | Entering an area: small groups | EL-SFX: "Two or three people chatting quietly nearby, indistinct murmur, no clear words, seamless loop, no music" |

#### World Loops (3D, mono, group Ambience, −28 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Fire_Brazier` | 2 | 60 s loop | Distance (3D): braziers, 1.5–12 m | [Fire Crackling](https://pixabay.com/sound-effects/film-special-effects-fire-crackling-528620/) (Pixabay, SoundReality), [Burning Fire Sound Effects](https://youtu.be/UEWObQ5fBsA) (YouTube, EditingAssets) |
| `S_Fire_Lantern` | 1 (`_Alt01`) | 60 s loop | Distance (3D): lanterns and torches | [Fire Crackling](https://pixabay.com/sound-effects/film-special-effects-fire-crackling-528620/) (Pixabay, SoundReality) + EL-SFX: "Small oil lantern flame, soft flicker and tiny crackle, close, no music, seamless loop" |
| `S_Fountain_Loop` | 4 | 48–60 s loop | Distance (3D): courtyard fountain, 1.5–16 m | [waterfall](https://pixabay.com/sound-effects/nature-waterfall-176958/) (Pixabay, eisenkern1982), [Lake Waves 1](https://pixabay.com/sound-effects/nature-lake-waves-1-411720/) (Pixabay, u_xg7ssi08yr) |
| `S_Sand_Gust` | 1 (`_Alt01`) | 6 s | Distance (3D): sand patches and doorways | [Sand Transition](https://pixabay.com/sound-effects/sand-transition-451861/) (Pixabay, DRAGON-STUDIO) |

#### Foley (3D, mono, group SFX; footsteps −24 LUFS, other foley −22 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Step_Sahra_Stone_Walk` | 2 | 4–18 s | Movement: Sahra walks on marble | EL-SFX *(PDF)*: "barefoot female dancer stepping softly on smooth polished marble floor, light heel then toe, gentle" |
| `S_Step_Sahra_Stone_Run` | 1 | 4 s | Movement: Sahra runs on marble | EL-SFX *(PDF)*: "barefoot female dancer running step on polished marble floor, quick firm slap of bare foot" |
| `S_Step_Sahra_Sand` | 2 | 6–8 s | Movement: Sahra walks on sand | [Sand walk](https://pixabay.com/sound-effects/film-special-effects-sand-walk-106366/) (Pixabay, DasDeer / Freesound), [Sand Step](https://pixabay.com/sound-effects/film-special-effects-sand-step-95801/) (Pixabay, Lukeo135 / Freesound) |
| `S_Step_Sahra_Sand_Run` | 1 | 3 s | Movement: Sahra runs on sand | [Sand Step](https://pixabay.com/sound-effects/film-special-effects-sand-step-95801/) (Pixabay, Lukeo135 / Freesound) |
| `S_Step_Sahra_Stairs` | 1 | 8 s | Movement: stairs | [Stone Steps](https://pixabay.com/sound-effects/film-special-effects-stone-steps-6748/) (Pixabay, Phil25 / Freesound) |
| `S_Step_Sahra_Dance` | 1 | 15 s | Game state: dance footwork | [Project folder](Assets/_Project/Audio/Resources/UI/06_Footsteps_Foley) — original creator and licence undocumented |
| `S_Anklet_Jingle` | 1 (`_Alt01`) | 3 s | Movement: layer on Sahra's steps | EL-SFX *(PDF)*: "tiny brass anklet bells jingling once as a barefoot dancer steps, delicate, no footstep sound" |
| `S_Step_Guard_Stone` | 3 | 7–60 s | Movement + distance (3D): guard patrols | [Lone Guard Walking on Wet Stone Street](https://pixabay.com/sound-effects/people-lone-guard-walking-on-wet-stone-street-victorian-era-night-ambience-577602/) (Pixabay, Chrysalyn, AI generated), [St3 - Footstep sfx](https://pixabay.com/sound-effects/film-special-effects-st3-footstep-sfx-323056/) (Pixabay, Yarzur_ofc) |
| `S_Step_Guard_Wood` | 1 | 21 s | Movement: guards on wooden floors | [Project folder](Assets/_Project/Audio/Resources/UI/06_Footsteps_Foley) — original creator and licence undocumented |
| `S_Guard_Armor` | 2 | 22–23 s | Movement: guard armour layer | EL-SFX: "Light scale armor and belt buckles clinking with one step, spear shaft tap, no music, no voice" |
| `S_Door_Knock` | 1 | 2 s | Game state: a visitor at Sahra's door | EL-SFX: "Three polite knocks on a heavy wooden door, stone hall echo, no music, no voice" |
| `S_Door_OpenClose` | 1 | 4 s | Interaction (`E`): door | [Close Door](https://pixabay.com/sound-effects/household-close-door-382723/) (Pixabay, DRAGON-STUDIO) + EL-SFX: "Heavy wooden door opening and closing in a stone palace, soft creak, no music" |
| `S_Door_Shut` | 1 | 0.5 s | Interaction (`E`): door closes | [Close Door](https://pixabay.com/sound-effects/household-close-door-382723/) (Pixabay, DRAGON-STUDIO) |
| `S_Door_Unlock_Open` | 1 | 1.4 s | Interaction (`E`): locked door opens | EL-SFX: "Heavy palace double door unlocking and swinging open slowly, iron latch clank, deep hinge creak, no music" |
| `S_Door_Locked` | 1 (`_Alt01`) | 0.5 s | Interaction (`E`): door is locked | EL-SFX: "Heavy ornate wooden double door tried but locked, brass handle rattle, firm clunk, no music" |
| `S_Wardrobe_Open` | 1 (`_Alt01`) | 4 s | Interaction (`E`): wardrobe | EL-SFX: "Carved wooden wardrobe doors opening, soft creak, silk garments brushing, no music" |
| `S_Cloth_Silk` | 1 | 16 s | Movement: Sahra turns and stops | EL-SFX: "Soft silk dancer's skirt and veil rustling with a turn, light, close, no music, no voice" |
| `S_Outfit_Change` | 2 | 1–7 s | Interaction (`E`): change outfit | EL-SFX: "Quick change of silk clothes, fabric swishing and folding, small bells and jewelry clinking, a soft golden shimmer at the end, no music, no voice" |
| `S_Hide_Enter` | 1 | 2 s | Interaction (`E`): hide behind a curtain | EL-SFX: "Quickly slipping behind a heavy curtain, cloth rustle, a short held breath, close, no music" |
| `S_Hide_Exit` | 1 (`_Alt01`) | 16 s | Interaction (`E`): leave the hiding spot | EL-SFX: "Stepping out from behind a curtain, cloth rustle, soft exhale, close, no music" |
| `S_Knife_Draw` | 1 | 0.4 s | Game state: knife at Zafir's throat (Ch 4), the trap (Ch 6) | [Knife Draw](https://pixabay.com/sound-effects/film-special-effects-knife-draw-48223/) (Pixabay, neilsher / Freesound) |
| `S_Knife_Steal` | 1 | 2 s | Interaction (`E`): steal the knife | [taking out knife](https://pixabay.com/sound-effects/film-special-effects-taking-out-knife-217793/) (Pixabay, u_dtbxmnju4i) |
| `S_Knife_Hide` | 2 (`_Alt01`, `_Alt02`) | 0.2–1 s | Interaction (`E`): hide the knife | EL-SFX: "Hiding a small dagger, cloth wrapping around metal, a soft wooden or stone placement thud, quiet, no music, no voice" |
| `S_Knife_Folding` | 1 | 0.2 s | Interaction: folding knife | [Project folder](Assets/_Project/Audio/Resources/UI/10_Knife_Fight) — original creator and licence undocumented |
| `S_Knife_Scrape` | 1 | 1 s | Game state: blade scrape | [Project folder](Assets/_Project/Audio/Resources/UI/10_Knife_Fight) — original creator and licence undocumented |
| `S_Knife_Drop` | 1 | 0.9 s | Game state: knife dropped | [Project folder](Assets/_Project/Audio/Resources/UI/10_Knife_Fight) — original creator and licence undocumented |
| `S_Blade_Hit` | 2 | 0.7–1.7 s | Game state: the trap (Ch 6) | EL-SFX: "Dull muffled blade strike through cloth, not gory, a sharp breath, cinematic and restrained, no music" |

#### SFX: Magic, Bells, Clues and Transitions (2D, stereo, group SFX, −18 LUFS; loops −24 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Bell_Afternoon` | 1 | 0.5 s | Game state: afternoon | [Bell](https://pixabay.com/sound-effects/film-special-effects-bell-98033/) (Pixabay, SamsterBirdies / Freesound) + EL-SFX: "A single light high brass bell strike, short golden ring, in D, no music" |
| `S_Bell_Dusk` | 1 (`_Alt01`) | 6 s | Game state: dusk | EL-SFX: "A lighter brass temple bell struck twice, warm golden ring with shimmer, open air, in D, no music" |
| `S_Bell_Nightfall` | 1 | 6 s | Game state: nightfall, plays from the Throne Hall | EL-SFX: "One deep bronze temple bell struck once, huge resonant golden tone with a long shimmering tail, distant desert palace, in D, no music" |
| `S_Bell_Midnight` | 1 | 7 s | Game state: midnight | EL-SFX: "A very deep slow bronze bell struck three times, dark and solemn, long tails, night air, in D, no music" |
| `S_Bells_Copper` / `S_Bells_Dreamy` / `S_Bells_Lib` | 3 | 3–6 s | Accent bells | [Bell](https://pixabay.com/sound-effects/film-special-effects-bell-98033/) (Pixabay) — the notes do not identify which of the three bells uses this sample or credit the remaining clips |
| `S_Shine` | 5 | 1–3 s | Game state: glints and highlights | [Shine 10](https://pixabay.com/sound-effects/film-special-effects-shine-10-268906/), [Shine 11](https://pixabay.com/sound-effects/film-special-effects-shine-11-268907/) (Pixabay, BenKirb), [Magic Sound Effects](https://youtu.be/O5Y1QGG0q90) (YouTube, 2MirrorsDialogue) |
| `S_Magic_Glow` | 1 | 4 s | Game state: divine glow | [Magic Sound Effects](https://youtu.be/O5Y1QGG0q90) (YouTube, 2MirrorsDialogue) — reuse permission undocumented |
| `S_Ember_Idle` | 1 (`_Alt01`, mono 3D) | 60 s loop | Distance (3D): embers in Ch 7 | [FIRE EMBERS RISING](https://youtu.be/xgzT_RmIEOQ) (YouTube, FIRE4K) + EL-SFX: "Soft glowing hum, warm ember crackle and a high shimmering tone, magical, seamless loop, no music, no voice" |
| `S_Ember_Pickup` | 1 (`_Alt01`) | 3 s | Interaction (`E`): pick up an ember | EL-SFX: "Warm magical chime with a fire whoosh, a breathy female voice note blooming and fading, golden sparkles rising, in D, no words" |
| `S_Fire_RedToGold` | 1 (`_Alt01`) | 30 s | Game state: the pyre turns gold | EL-SFX: "Huge magical swell, fire roar rising and turning into bright golden bell shimmer and choir-like pad, in D, triumphant, no words" |
| `S_Phoenix_Rise` | 1 (`_Alt01`) | 44 s | Game state: the goddess rises | EL-SFX: "Mighty fire roar bursting upward, great wings beating, a fierce high bird cry, golden shimmering sparks, epic, no music" |
| `S_Clue_New` | 3 | 2–4 s | Game state: a clue enters the journal | EL-SFX: "Bright magical discovery chime, a crotale and glass shimmer rising, quick parchment rustle, golden and satisfying, no music, no voice" + [Magic Chime](https://youtu.be/JO9i8FbseK8) (YouTube, Sound Library) |
| `S_Question_New` | 1 (`_Alt01`) | 4 s | Game state: new question | EL-SFX: "Deeper mysterious chime, a low bell and a rising shimmer, a question hanging in the air, in D, no music, no voice" |
| `S_Secret_Overheard` | 1 (`_Alt01`) | 8 s | Game state: secret overheard | EL-SFX: "Secretive soft chime, a whisper of wind and a low glass tone, intriguing, no music, no voice" |
| `S_Objective_Done` | 1 (`_Alt01`) | 2 s | Game state: objective done | EL-SFX: "Warm short success sound, soft brass bell and golden sparkle, no music, no voice" |
| `S_Favor_King` | 1 (`_Alt01`) | 4 s | Game state: King's Favor won | EL-SFX: "Regal golden reward sound, a warm low brass swell and bright bells, a little sun-like shimmer, no music, no voice" |
| `S_Chapter_Card` | 1 (`_Alt01`) | 2 s | Game state: chapter title card | EL-SFX: "Low frame drum hit and a whoosh of fire and sand, short golden shimmer, no voice" |
| `S_Motion_Opening` | 3 | 2 s | Game state: game opens | EL-SFX: "Cinematic opening swell, deep desert wind rising, fine sand hiss growing into a golden shimmer of crotales and glass, low brass bloom at the end, sparkling embers, in D, no voice" |
| `S_Motion_Opening_Loop` | 2 | 2 s loop | Game state: title idle | EL-SFX: "Soft breathing golden shimmer loop, gentle glass and crotale glints, faint wind, very calm, seamless loop, no music, no voice" |
| `S_Motion_Loading_Loop` | 2 | 2 s loop | Game state: loading | EL-SFX: "Swirling sand and golden dust circling slowly, soft granular whoosh, faint shimmering chimes, hypnotic, seamless loop, no music, no voice" |
| `S_Motion_Loading_Burst` | 1 (`_Alt01`) | 3 s | Game state: loading done | EL-SFX: "Bright burst of golden dust, soft whoosh opening into shimmering bell sparkle, short and magical, no music, no voice" |
| `S_Motion_AstrolabeIris` | 1 (`_Alt01`) | 3 s | Game state: astrolabe wipe | EL-SFX: "Heavy brass astrolabe rings turning and closing, mechanical metal click and soft grinding, golden shimmer, then a gentle opening whoosh, no music, no voice" |
| `S_Motion_Eclipse` | 1 | 114 s | Game state: day → night | [The Solar Eclipse Sound Effect.](https://youtu.be/cIGcypJCRvs) (YouTube, Greater htraE) + EL-SFX: "Cinematic eclipse, the sun goes dark, deep low drone falling in pitch, wind dies away, sand hiss fading, a low gong bloom, then a cold silvery shimmer of night, no music, no voice" |
| `S_Motion_EmberBurn` | 2 | 30–44 s | Game state: chapter transition, restart | EL-SFX: "Paper and parchment catching fire and burning away, fast ember crackle and whoosh, glowing sparks rising, ends in a soft warm swell, no music, no voice" |
| `S_Night_Seal` | 1 (`_Alt01`) | 5 s | Game state: night survived | EL-SFX: "Heavy wax seal stamped down hard, deep thud with a golden sparkle burst, no music, no voice" |
| `S_Spirit_Wake` | 1 (`_Alt01`) | 14 s | Game state: Chapter 7 starts | EL-SFX: "Ethereal awakening, a reversed swell, breath of wind, ash rising, soft glass shimmer, ghostly, no voice" |
| `S_Death_Silence` | 1 (`_Alt01`) | 8 s | Game state: Sahra dies (Ch 6) | EL-SFX: "Sudden muffled silence as hearing fades, a long ringing tone, distant wind, heartbeat slowing to stop, no music, no voice" |
| `S_Stinger_ChapterReveal` | 1 (`_Alt01`) | 6 s | Game state: chapter starts | EL-SFX: "Cinematic title reveal, low frame drum hit and deep brass swell, bright golden shimmer bursts, rising crotales, ink-like whoosh, choir-like pad settles warmly, fades out, in D, no voice" |
| `S_Stinger_ChapterEnd` | 1 (`_Alt01`) | 7 s | Game state: chapter ends | EL-SFX: "Gentle closing sting, warm low brass and a soft bell in D, sand and wind fading, calm and final, no voice" |

#### SFX: Stealth and Suspicion (2D, stereo, group SFX, −18 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Restricted_Enter` | 1 (`_Alt01`) | 2 s | Entering an area: restricted room | EL-SFX: "Short dark warning tone, low rose-red feeling, a soft gong with a reverse swell, no music, no voice" |
| `S_Suspicion_Rise` | 2 | 2–4 s | Game state: a guard sees Sahra; pitch rises with Suspicion | EL-SFX: "Low tense rising drone with a soft heartbeat pulse and sand hiss, uneasy, seamless loop, no music, no voice" + [Suspense Sound Effect 1](https://youtu.be/sXpkRwOipKc) (YouTube, Sound Effects) |
| `S_Suspicion_Watched` | 1 (`_Alt01`) | 32 s loop | Game state: being watched | EL-SFX: "Slow deep heartbeat, muffled, with a faint shimmering tension tone, seamless loop, no music, no voice" + [( suspicious suspens ) sound effect](https://youtu.be/8VVuDkS6VJQ) (YouTube, Sound effects) |
| `S_Suspicion_Clear` | 1 (`_Alt01`) | 1.5 s | Game state: Suspicion clears | EL-SFX: "Soft relief release, falling airy whoosh and gentle shimmer fading, no music, no voice" |
| `S_Stinger_Caught` | 2 | 6–21 s | Game state: Suspicion reaches 100 | EL-SFX: "Sudden harsh stinger, big taiko and frame drum hit with a low brass blast, metal scrape, dark reverse swell before it, sand storm burst, alarming, no voice" + [Suspense - Sound Effect (HD)](https://youtu.be/QEjxSLTe5_M) (YouTube, Gaming Sound FX) |

#### SFX: Dance Minigame (2D, stereo, group SFX, −20 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Dance_Board_In` | 1 (`_Alt01`) | 1 s | Game state: note board appears | EL-SFX: "Golden stage reveal, a soft rising shimmer, four quick crystal pops in sequence, no music, no voice" |
| `S_Dance_Countdown` | 1 (`_Alt01`) | 0.5 s | Game state: countdown | EL-SFX: "Single crisp frame drum tap, dry and clear, no music, no voice" |
| `S_Dance_Hit_Perfect` | 2 (base 16.5 s, `_Alt01` 0.8 s) | 0.8 s | Key press: perfect hit | EL-SFX: "Single bright brass finger cymbal (zill) strike with a golden shimmer tail, very short, no music, no voice" |
| `S_Dance_Hit_Good` | 2 | 0.8 s | Key press: good hit | EL-SFX: "Single soft finger cymbal tap, gentle, short, no music, no voice" |
| `S_Dance_Miss` | 1 (`_Alt01`) | 0.6 s | Key press: missed note | EL-SFX: "Soft dull muffled thump with a little sand scatter, quiet, very short, no music, no voice" |
| `S_Dance_Pause` | 1 (`_Alt01`) | 2 s | Key press: `Esc` during the dance | EL-SFX: "Short tape-stop like falling shimmer, soft, no music, no voice" |
| `S_Dance_Result_Good` | 2 | 5–6 s | Game state: score above 80 % | [Applause](https://pixabay.com/sound-effects/people-applause-383901/) (Pixabay, vvqne), [Crowd Applause](https://pixabay.com/sound-effects/people-crowd-applause-113728/) (Pixabay, u_1s41v2luip) |
| `S_Dance_Result_Mid` | 2 | 5–20 s | Game state: middling score | [Applause](https://pixabay.com/sound-effects/people-applause-236785/) (Pixabay, Driken5482), [Applause - sound effect](https://pixabay.com/sound-effects/film-special-effects-applause-sound-effect-521104/) (Pixabay, PWLPL, AI generated) |
| `S_Dance_Result_Bad` | 3 | 2–3 s | Game state: low score | EL-SFX: "Awkward silence in a court, uneasy murmurs, a cough, two or three slow claps, no music" |

#### SFX: Voices and Reactions (3D, mono, group Voice, −22 LUFS)

| Clip | Takes | Length | Trigger | Source |
| :--- | :--- | :--- | :--- | :--- |
| `S_Voice_Male_Talking` | 1 | 11 s | Game state: a man speaks (murmur under the text) | No matching WAV under this name in the project audio folder. Original source unknown. |
| `S_Bark_Murmur_Male` | 1 (`_Alt01`) | 11 s | Game state: ambient bark | EL-SFX: "Short thoughtful male murmur "hm" or "mm", no words, close, no music" |
| `S_Voice_Cartoon_Talking` | 1 | 10 s | Game state: talking murmur | [Cartoon Talking Sound Effect (#2)](https://youtu.be/iAMazkjnPXo) (YouTube, Sound Effect Database) |
| `S_Voice_Female_Chuckle` / `_Laugh` / `_Sigh` | 3 | 2–3 s | Game state: reactions in conversation | [Project folder](Assets/_Project/Audio/Resources/UI/07_Voices_Crowd) — original creator and licence undocumented |
| `S_Voice_Guard_Notice` | 2 | 0.6–0.7 s | Game state: a guard notices Sahra | EL-SFX: "Suspicious male guard grunt "hm?", alert, no words, close, no music" |
| `S_Voice_Huh_Surprised` / `_Offended` / `_Relief` | 3 | 4–8 s | Game state: reactions in conversation | [Project folder](Assets/_Project/Audio/Resources/UI/16_Huh_Reactions) — original creator and licence undocumented |

#### UI (2D, stereo, group UI, −22 LUFS)

| Clip | Takes | Length | Trigger | Source (all EL-SFX) |
| :--- | :--- | :--- | :--- | :--- |
| `S_UI_Hover` | 2 | 1–2 s | UI click: focus moves to a button | "Very short soft tick, a tiny brass bell touch with faint shimmer, quiet, no music, no voice" |
| `S_UI_Confirm` | 2 | 3 s | UI click: select | "Short clear brass finger cymbal strike with a golden shimmer tail, pleasant, in D, no music, no voice" |
| `S_UI_Back` | 1 | 1.4 s | UI click: cancel / back | "Short soft lower brass tap with a gentle downward shimmer, no music, no voice" |
| `S_UI_Locked` | 2 | 0.2–0.6 s | UI click: disabled button | "Muted dull wooden thud, short, no music, no voice" |
| `S_UI_Quit_Confirm` | 2 | 3 s | UI click: quit | "Soft low gong touch with sand fading, calm, no music, no voice" |
| `S_UI_Toggle` | 2 | 2 s | UI click: settings toggle | "Small soft metal latch click with a tiny shimmer, no music, no voice" |
| `S_UI_Slider` | 2 | 2 s | UI click: settings slider | "Tiny soft glass tick, very short, no music, no voice" |
| `S_UI_KeyHint_Click` | 2 | 1–2 s | Key press: key hint | "Small soft stone button click, very short, no music, no voice" |
| `S_UI_Conversation_Open` | 2 | 1 s | Interaction (`E`): start a conversation | "Soft silk curtain swish opening with a low warm drum touch, no music, no voice" |
| `S_UI_Conversation_Close` | 2 | 2 s | UI click: end a conversation | "Soft silk curtain swish closing, no music, no voice" |
| `S_UI_Typing` | 3 | 1.3 s | Key press: typing a reply | "Single soft quill pen tap on parchment, tiny, no music, no voice" |
| `S_UI_Send` | 3 | 2 s | Key press: `Enter` sends | "Quick paper whoosh with a soft golden shimmer, no music, no voice" |
| `S_UI_ReplyWord` | 2 | 1.4 s | Game state: reply text appears word by word | "Extremely tiny soft tick like a grain of sand on glass, no music, no voice" |
| `S_UI_Thinking_Loop` | 2 | 1.4 s loop | Game state: character is thinking (LLM) | "Very soft slow sand trickle with a faint breathing shimmer, seamless loop, no music, no voice" |
| `S_UI_Text_Advance` | 1 (`_Alt01`) | 1.4 s | Key press: `Space` advances text | "Soft parchment flick with a tiny ember crackle, short, no music, no voice" |
| `S_Notice_In` | 1 | 1 s | Game state: notice slides in | "Soft silky whoosh from right to left with a faint golden shimmer, short, no music, no voice" |
| `S_Notice_Badge` | 2 | 2 s | Game state: notice badge pops | "Tiny crystal pop followed by a burst of delicate glittering sparkles, no music, no voice" |
| `S_Notice_Dissolve` | 1 | 2 s | Game state: notice fades | "Soft golden dust dissolving, granular sand-like sparkle fading away, no music, no voice" |
| `S_Goal_Announce` | 1 | 6 s | Game state: new goal line | "A thin golden line drawn with a soft shimmering sweep, then a gentle rising glass tone, no music, no voice" |
| `S_UI_Pause_Open` | 2 | 2 s | Key press: `Esc` | "Deep soft swell as everything goes quiet, a golden crescent sliding in with a silky whoosh and shimmer, no music, no voice" |
| `S_UI_Pause_Close` | 2 | 1.4 s | Key press: `Esc` again | "Reverse silky whoosh outward, shimmer fading, sound returning, no music, no voice" |
| `S_UI_Crescent_Hover` | 1 | 0.8 s | UI click: pause menu item | "Tiny delicate crystal glint with a soft shimmer, very short and quiet, no music, no voice" |
| `S_UI_Crescent_Hover_Danger` | 3 | 2 s | UI click: Quit item | "Tiny low glass glint with a slightly darker tone, very short, no music, no voice" |
| `S_UI_Page` | 2 | 2 s | UI click: page turn | "Soft parchment page turning with a light golden shimmer, short, no music, no voice" |
| `S_UI_Astrolabe_Needle` | 2 | 1–2 s | UI click: astrolabe needle | "Brass astrolabe needle swinging and settling with a soft metallic tick and a golden shimmer, no music, no voice" |
| `S_UI_Astrolabe_Rings` | 3 | 3 s | Game state: paused | "Very slow turning brass rings, faint soft mechanical whir and tiny ticks, distant shimmer, seamless loop, no music, no voice" |
| `S_UI_Map_Open` | 3 | 1.4 s | Key press: `M` | "Old parchment map unrolled quickly, paper crackle and a soft sand trickle, a golden shimmer, no music, no voice" |
| `S_UI_Map_Close` | 2 | 2 s | Key press: `M` again | "Parchment map rolled up, paper rustle, soft thud, no music, no voice" |
| `S_UI_Map_Pin_Hover` | 2 | 1.4 s | UI click: map pin | "Tiny bright golden tick with shimmer, very short, no music, no voice" |
| `S_UI_Map_Pin_Sealed` | 2 | 0.2–0.5 s | UI click: sealed pin | "Muted dull wax tap with a small parchment flick, very short, no music, no voice" |
| `S_UI_Map_YouAreHere` | 2 | 2 s | Game state: map shows Sahra | "Soft warm ember glow sound, gentle rising shimmer, no music, no voice" |
| `S_UI_Journal_Open` | 3 | 1.2–1.4 s | Key press: `Tab` | "Heavy leather-bound book opening, spine creak, pages fanning, a soft golden shimmer, no music, no voice" |
| `S_UI_Journal_Close` | 2 | 0.3–0.9 s | Key press: `Tab` again | "Heavy leather book closing with a soft thump, no music, no voice" |
| `S_UI_Journal_Tab` | 1 | 0.7 s | UI click: journal tab | "Small soft leather tab click with a faint shimmer, very short, no music, no voice" |
| `S_UI_Journal_Scroll` | 1 | 1 s | UI click: scroll | "Very soft paper slide, tiny, no music, no voice" |
| `S_UI_Journal_Letter` | 2 | 1.4 s | UI click: open a letter | "Old torn parchment letter turned over, crisp paper rustle, no music, no voice" |
| `S_UI_Journal_NewSeal` | 2 | 5–6 s | Game state: new journal entry | "Warm wax seal pressed onto parchment, soft squish and thud, a tiny shimmer, no music, no voice" |
| `S_Reveal_Horizon` | 1 | 2 s | Game state: chapter reveal | "Thin bright line drawn across the sky, soft rising shimmer sweep, no music, no voice" |
| `S_Reveal_Stars` | 3 | 0.6–1.4 s | Game state: chapter reveal | "Three tiny crystal star pops in a row, sparkling, no music, no voice" |
| `S_Reveal_Title` | 1 | 2 s | Game state: chapter reveal | "Low frame drum hit with a warm brass swell and soft sand wind, no voice" |
| `S_Night_Dim` | 1 | 1.4 s | Game state: night survived | "Soft downward whoosh as the world goes quiet, muffled, no music, no voice" |
| `S_Night_Glow` | 3 | 9 s | Game state: night survived | "Soft warm glowing hum with faint shimmer, seamless loop, no music, no voice" |

#### ElevenLabs Remake Prompts (11.12.2026, not yet in the mastered set)

These prompts from the ElevenLabs prompt sheet are for files that are not in `Sounds_Mastered_09-12` yet. Any file under `Assets/_Project/Audio/Resources/Merve/` replaces the sound of the same name.

| Clip | Tool | Settings | Prompt |
| :--- | :--- | :--- | :--- |
| `S_Music_Romance` | EL-M | 1:30 | "forbidden tender romance between two dancers, slow warm oud and cello duet, bittersweet and longing, 70 BPM" |
| `S_Music_Finale` | EL-M | 2:00, may end (not a loop) | "climactic pyre finale, huge drums building, soaring ney and choir, tragic and triumphant, a goddess rising from fire, 90 BPM, may build up and end (not a loop)" |
| `S_Dance_Night2` | EL-M | 1:00 | "96 BPM, playful competitive rehearsal, call and response between oud and drums, teasing" |
| `S_Dance_Night4` | EL-M | 1:00 | "108 BPM, grand festive court celebration, full percussion, riq and claps, bright but cold" |
| `S_Step_Sahra_Carpet_Walk_01`…`06` | EL-SFX | 0.5 s | "barefoot step on a thick woven wool rug, very soft muffled thud, no click" |
| `S_Step_Sahra_Carpet_Run_01`…`06` | EL-SFX | 0.5 s | "barefoot running step on a thick wool rug, soft heavy muffled thump" |
| `S_Step_Guard_Sand_01`…`06` | EL-SFX | 0.5 s | "heavy leather boot step on packed desert sand with a faint jingle of chain armor" |
| `S_Step_Male_Stone_01`…`06` | EL-SFX | 0.5 s | "man in leather sandals stepping on stone floor, soft scuff" |
| `S_Step_Female_Stone_01`…`06` | EL-SFX | 0.5 s | "woman in soft cloth slippers stepping on stone floor, light quiet pat" |

**Murmurs (EL-SFX, 2.5 s, 3 takes per character).** Each prompt ends with: `one single person murmuring unintelligible wordless speech, soft mumbled syllables with natural intonation, no real words, no other people, no music, no reverb, close mic`

| Clip | Prompt start |
| :--- | :--- |
| `S_Voice_Zafir_01`…`03` | "young man in his twenties, warm smooth baritone, playful teasing tone," |
| `S_Voice_Vashir_01`…`03` | "older king, deep slow resonant bass voice, calm and cold, regal," |
| `S_Voice_Idris_01`…`03` | "middle-aged man, low gruff serious voice, guarded and terse," |
| `S_Voice_Omar_01`…`03` | "young male servant, light quick nervous tenor voice, eager," |
| `S_Voice_Ilyas_01`…`03` | "gentle male priest, soft calm hushed voice, reverent," |
| `S_Voice_Tariq_01`…`03` | "rough male soldier, blunt clipped low voice, bored," |
| `S_Voice_Nura_01`…`03` | "woman in her thirties, warm low alto voice, wry and sharp," |
| `S_Voice_Aisha_01`…`03` | "young woman, bright sweet voice with a sharp edge," |
| `S_Voice_Sahra_01`…`03` (only if Sahra should murmur) | "young woman, soft low secretive voice, careful," |
| `S_Voice_MaleGeneric_A_01`…`03` | "ordinary adult man, neutral medium voice," |
| `S_Voice_MaleGeneric_B_01`…`03` | "older man, slightly hoarse low voice," |
| `S_Voice_FemaleGeneric_A_01`…`03` | "ordinary adult woman, neutral clear voice," |
| `S_Voice_FemaleGeneric_B_01`…`03` | "young servant girl, soft light quick voice," |

#### Character Voice Lines (ElevenLabs; 3D, mono, group Voice, −22 LUFS)

The nine speaking characters have their own voice lines, generated with **ElevenLabs**. They were added on 11.12.2026 and 14.12.2026 and are in `Assets/_Project/Audio/Resources/Sound/Voice Lines/<Character>/`. Each line has two takes. In `voice_omar_line_03_02.wav`, `03` identifies the line and `02` identifies the take.

**How the game uses them:** `SoundBank` loads the files of each character as `S_Voice_<Name>`. When a character speaks, `GameAudio.SpeakLines` plays a take that fits the length of the text line, never the same take twice in a row, at most 8 % faster or slower, with a short breath before the next take and a fade when the line ends. The main cast plays exactly as generated. Every other NPC borrows one cast voice of their gender (women: Nura, Aisha; men: Idris, Ilyas, Omar, Tariq) at a fixed pitch 6–12 % higher or lower, always the same for the same person.

| Clip (in game) | Files | Takes | Trigger | Voice direction | Source |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `S_Voice_Sahra` | `voice_sahra_line_01_01.wav` … `voice_sahra_line_05_02.wav` | 10 (5 lines × 2) | Game state: Sahra speaks in a conversation | Young woman, soft low voice — secretive, quiet, careful | [ElevenLabs prompts](#sahra-voice-lines) |
| `S_Voice_Zafir` | `voice_zafir_line_01_01.wav` … `voice_zafir_line_05_02.wav` | 10 (5 lines × 2) | Game state: Zafir speaks | 20s, warm smooth baritone — flirty, sexy, slightly mocking | [ElevenLabs prompts](#zafir-voice-lines) |
| `S_Voice_Vashir` | `voice_vashir_line_01_01.wav` … `voice_vashir_line_05_02.wav` | 10 (5 lines × 2) | Game state: Vashir speaks | Older king, deep slow bass — cold, calm, regal | [ElevenLabs prompts](#vashir-voice-lines) |
| `S_Voice_Nura` | `voice_nura_line_01_01.wav` … `voice_nura_line_04_02.wav` | 8 (4 lines × 2) | Game state: Nura speaks (also lent to female NPCs) | Woman in her 30s, warm low alto — wry, sharp, composed | [ElevenLabs prompts](#nura-voice-lines) |
| `S_Voice_Aisha` | `voice_aisha_line_01_01.wav` … `voice_aisha_line_03_02.wav` | 6 (3 lines × 2) | Game state: Aisha speaks (also lent to female NPCs) | Young woman, bright clear voice — sweet with a sharp edge | [ElevenLabs prompts](#aisha-voice-lines) |
| `S_Voice_Idris` | `voice_idris_line_01_01.wav` … `voice_idris_line_03_02.wav` | 6 (3 lines × 2) | Game state: Captain Idris speaks (also lent to male NPCs) | Middle-aged man, low gruff voice — guarded, terse, serious | [ElevenLabs prompts](#ıdris-voice-lines) |
| `S_Voice_Ilyas` | `voice_ilyas_line_01_01.wav` … `voice_ilyas_line_03_02.wav` | 6 (3 lines × 2) | Game state: Ilyas speaks (also lent to male NPCs) | Gentle male priest, soft hushed voice — calm, reverent | [ElevenLabs prompts](#ılyas-voice-lines) |
| `S_Voice_Omar` | `voice_omar_line_01_01.wav` … `voice_omar_line_03_02.wav` | 6 (3 lines × 2) | Game state: Omar speaks (also lent to male NPCs) | Young male servant, quick nervous tenor — eager, polite | [ElevenLabs prompts](#omar-voice-lines) |
| `S_Voice_Tariq` | `voice_tariq_line_01_01.wav` … `voice_tariq_line_03_02.wav` | 6 (3 lines × 2) | Game state: Tariq speaks (also lent to male NPCs) | Rough male soldier, blunt clipped voice — tired, bored | [ElevenLabs prompts](#tariq-voice-lines) |

##### ElevenLabs voice prompts

We used five prompts per character in ElevenLabs. The table counts the takes in the Unity project. It includes 34 of the 45 lines, with two takes per included line (68 files).

###### Zafir voice lines

- **01** `Mmh... kesh-nara velen, oru tesh-ka maru?`
- **02** `Heh... sennu-ra talim, vash ket-ori, na?`
- **03** `Tali-ven, miru-kesh... sa-voru net-ka.`
- **04** `Oh, khem-aru velen? Sora-ti... meru-na.`
- **05** `Vash-keten, oru-sa... talim-ra, heh.`

###### Vashir voice lines

- **01** `Khem-aru... seten-va korash.`
- **02** `Nef-ra talis, orun-kesh ma-tu.`
- **03** `Vash-keten... sora-nu, mer-at.`
- **04** `Oru-van, sennu-ka... ket-ori.`
- **05** `Talis-meru... khem-va, net-aru.`

###### Idris voice lines

- **01** `Tesh-kor. Meru-na vash.`
- **02** `Kalen-tu, sora-kesh... net.`
- **03** `Oru-van, ket-ash maru.`
- **04** `Sennu-kor. Vash-ti, meru-na.`
- **05** `Ket-ori, talis-va... khem.`

###### Omar voice lines

- **01** `Oh, sennu-ka! Velen-ti, oru-kesh ma-ra!`
- **02** `Tali-ven, kesh-oru, na-seten ti!`
- **03** `Ah—meru-kesh! Sa-tali, vora-net!`
- **04** `Velen-sa, oru-ti! Kesh-nara, ma-tu!`
- **05** `Sora-kesh, tali-ven... ah, net-ka!`

###### Ilyas voice lines

- **01** `Sora-len... miru-va, ket-esh na.`
- **02** `Amon-ra, velen-tu... sennu-ka.`
- **03** `Talis-meru, orun-va, pesh-na.`
- **04** `Miru-kesh... sora-ti, velen-na.`
- **05** `Khem-oru, talis-va... sennu-len.`

###### Tariq voice lines

- **01** `Kesh-na. Oru-ten, vash.`
- **02** `Meru-kor, tali-sa... net.`
- **03** `Sennu-va, ket-ori.`
- **04** `Tesh-na, oru-kor... vash-ti.`
- **05** `Kalen-sa. Meru-ti, kesh.`

###### Nura voice lines

- **01** `Velen-sa, oru-kesh... tali-na maru.`
- **02** `Sennu-ra, ket-ash, meru-ti.`
- **03** `Ah, kesh-oru? Talis-na, vora.`
- **04** `Miru-ven, sora-kesh... net-aru, na?`
- **05** `Tali-sa, khem-ori... velen-tu.`

###### Aisha voice lines

- **01** `Tali-kesh! Sennu-ra, velen-ti ma-ru!`
- **02** `Oru-na, kesh-talim, vash-ori!`
- **03** `Miru-sa, ket-elen, na-vora!`
- **04** `Sennu-ti, velen-ka... oru-na, ha!`
- **05** `Kesh-tali, sora-ven, miru-ka!`

###### Sahra voice lines

- **01** `Sennu... kesh-va, oru-talim.`
- **02** `Miru-na, ket-esh... vora-ti.`
- **03** `Talis-oru, sora-na... kesh.`
- **04** `Velen-ti... miru-kesh, sora-va.`
- **05** `Kesh-oru... tali-na, net-sa.`

All 68 voice takes are mono WAV files (48 kHz, 16-bit PCM). We trimmed leading silence and normalized each take to −1 dBFS. The [voice files](Assets/_Project/Audio/Resources/Sound/Voice%20Lines/) use lowercase names with separate line and take numbers.

### Credits & Licences (Audio)

| Source | Sounds | Creators | Licence |
| :--- | :--- | :--- | :--- |
| Own recordings | Wind, surf and footsteps (14 WAV files) | Merve Özal (wind, surf, sand and water steps), Tuana Tuna (pebble steps) | Original team recordings |
| [Pixabay](https://pixabay.com/sound-effects/) | 20 sounds: sand and stone steps, guard steps, door, knife, desert wind, sand gust, waterfall and lake waves, fire crackling, bell, shine, applause | DasDeer, Lukeo135, Phil25, SamsterBirdies, neilsher (via Freesound); Yarzur_ofc, Chrysalyn, DRAGON-STUDIO, u_dtbxmnju4i, TanwerAman, eisenkern1982, u_xg7ssi08yr, SoundReality, BenKirb, vvqne, PWLPL, Driken5482, u_1s41v2luip | [Pixabay Content License](https://pixabay.com/service/license-summary/) (free to use, no attribution required; credited anyway) |
| YouTube | 9 clips: fire, embers, magic, chime, suspense ×3, cartoon talking, solar eclipse | EditingAssets, FIRE4K, 2MirrorsDialogue, Sound Library, Sound Effects, Sound effects, Gaming Sound FX, Sound Effect Database, Greater htraE | Reuse permissions undocumented. Check each video's licence or obtain permission before release. |
| ElevenLabs (Sound Effects, Music and voices) | Music, dance songs, footsteps, murmurs, character voice lines (68 takes), UI, magic, stingers | Generated by Tuana Tuna and Merve Özal | Terms of the ElevenLabs plan used (AI-generated, disclosed) |
| Stable Audio | Ambience beds, crowd walla | Generated by Tuana Tuna | Terms of the Stable Audio plan used (AI-generated, disclosed) |
| Made in code | `S_Moon_Appear`, `S_Title_Appear`, `S_Sun_Rise`, `S_Title_Drop`, `S_Gate_Light` | Team (C# generator written with Claude Code) | Own work |

All edits (trim, loop, level, EQ) were done in Audacity. The full per-file list with paths is kept in `Docs/Production/Licenses.md`, and the full prompt list in `Docs/Design/sound-list.md`.


<details>
<summary>Original core sound plan (historical priorities and statuses)</summary>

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

</details>
