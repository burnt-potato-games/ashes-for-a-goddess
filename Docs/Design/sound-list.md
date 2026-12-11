# Ashes for a Goddess · Sound List and AI Prompts (sound-list.md)

> **Version 2, 06.12.2026** (Tuana, with Claude). Replaces the 04.12 draft. Built from every system in `Assets/_Project/Scripts` (exploration, stealth, dance, conversation, Celestial UI kit, chapter flow, cutscenes), `gdd.md` sections 2–6, `level-design.md`, `technical_design.md` section 9 and `design.md` section 5.
> Audio is **Merve's** area (Phase 19, Audio pass, due Tue 15.12). Tuana generates sounds with **ElevenLabs** and **Stable Audio** from the prompts below; Merve accepts, cuts or changes them and hooks them up.
> **Names** follow `design.md`: audio clips start with `S_`. Mixer `AM_Main` with groups **Music**, **SFX** (ambience goes here too) and **UI** under Master (`technical_design.md` 9).
> **Priority:** **M** = must (the build sounds empty without it), **S** = should, **C** = could (only if time).
> **Loop** = must loop without a click at the seam. **3D** = positional, on an object in the scene; **2D** = flat (music, UI, room beds).
> **Tool:** **SA** = Stable Audio, **EL-SFX** = ElevenLabs Sound Effects, **EL-M** = ElevenLabs Music.
> **Source rule (GDD):** AI audio only if the tool's terms allow our use. Every file gets a row in `Docs/Production/Licenses.md` and is named in the AI disclosure on the Credits screen.

---

## 0. Quick start (how to use this list)

1. Start with the **M** rows. Section 18 lists them all: they are the smallest set for a build that doesn't feel silent.
2. Copy the **prompt** of a row exactly as written into the tool from the **Tool** column, and set the length from the **Sec** column. Section 2 gives the settings for each site.
3. Generate 3–4 takes. Keep the best one, or keep 2–4 takes when the row asks for **variations** (footsteps, hits, murmurs).
4. Rename the file to the **Clip** name (e.g. `S_Bell_Nightfall.wav`). Trim it, fix the loop seam and level it (section 17).
5. Put it in `Assets/_Project/Audio/Music` or `Assets/_Project/Audio/SFX` and add its row to `Docs/Production/Licenses.md`.
6. Tick it off in the per-chapter checklist (section 16).

---

## 1. Sound direction: Sand · Shimmer · Gold

### 1.1 What inspires us (in words a tool understands)

**Desert-epic film ambience (the "Dune" feeling).** Huge, slow and physical sound:
- deep sub-bass drones that swell and sink like dunes;
- wind carrying sand that hisses over stone;
- granular, glittering textures;
- bowed metal, singing bowls and low throat-singing;
- distant low brass blasts that feel like the earth breathing;
- big, sparse frame-drum and taiko hits;
- a wordless female voice with Middle Eastern ornaments, keening high above it all.

Silence and space are part of the music: one sound, then a long reverb tail.

**Tuana's favourite song: "A Time of Quiet Between the Storms" (Hans Zimmer, *Dune: Part Two* soundtrack).** What we take from it (from memory of the piece, adjust to taste):
- hushed and intimate;
- slow, with no strong beat;
- a soft, breathy wordless voice close to the listener;
- gentle plucked strings over warm sustained pads;
- long reverb tails;
- the calm before a storm: tender, but with something heavy waiting underneath.

This becomes **Sahra and Zafir's romance theme** (section 3, `S_Music_Romance`). It also colours the menu, the rooftop, the death and the credits.

> **Never put an artist, film or song name in a prompt** ("Hans Zimmer", "Dune", the song title). ElevenLabs Music refuses prompts that name artists or copyrighted works, and our music must be our own. Describe the *qualities* instead: the prompts below already do this.

### 1.2 The palette

| Layer | What it sounds like | Used for |
| :-- | :-- | :-- |
| **Sand** | Wind-blown sand hiss, grains pouring, granular crackle, dry desert wind through stone gaps, low rumbling drones | Ambience under everything, transitions (Ember Burn, Eclipse), Chapter 7, map and journal sounds |
| **Shimmer** | Crotales, finger cymbals (zills), glass harmonica, singing-bowl overtones, celesta sparkles, reversed cymbal swells, glittering granular tails | UI (Celestial kit), clues, notices, embers, dance hits |
| **Gold** | Warm brass bells, temple bells, low brass swells, choir "ah", gong blooms, bright metallic rings with long tails | Bells, rewards, King's favor, the phoenix, chapter reveals |
| **Fire** | Ember crackle, torch whoosh, fire roar, sparks | Braziers, lanterns, the prologue, the pyre, the phoenix |
| **Palace** | Oud, qanun, ney flute, duduk-like reed, frame drum (daf, riq), darbuka, low drone | Music for the court and the dances |
| **Voice** | Breathy wordless female vocal with melisma (Sahra), soft male humming (Zafir's harvest song), low male choir hum (Vashir), far choir (ghost and finale) | Themes and stingers |

### 1.3 Music rules (so every piece fits together)

- **One key for the whole game: D, Hijaz mode** (D Phrygian dominant: D, E♭, F♯, G, A, B♭, C). Every stinger and bell is in D, so it can play over any music without clashing. In prompts: "in D, Hijaz (Phrygian dominant) Middle Eastern scale".
- **Tempo:** exploration loops are slow (60–76 BPM) or have no beat at all. Tension music is 90 BPM. The dance songs rise night by night (100 → 126 BPM, section 4).
- **Loops are a whole number of bars.** One 4/4 bar lasts 240 ÷ BPM seconds, so 72 BPM = 3.333 s a bar, 24 bars = 80.0 s. The Sec column already gives a length that ends on a bar line.

**Leitmotifs (themes that come back):**

| Theme | Who / what | Instrument | Where it returns |
| :-- | :-- | :-- | :-- |
| **Ember theme** | Sahra | Breathy wordless female voice, then duduk-like reed; a rising 4-note phrase | Menu, prologue, death, ghost palace, finale (on full choir) |
| **Harvest song** | Zafir (he hums an old harvest song from his village, `gdd.md`) | Soft male humming, plucked oud | Romance loop, Chapter 7 confession bed, credits |
| **Wrong blessing** | Vashir | Low male choir hum, singing bowl, bowed metal, a note that bends down | Vashir's audience, the trap, his burning |
| **Long Flame** | The festival and the dying sun | Low brass swell plus frame-drum heartbeat | Chapter cards, Ch 6 tension, Ember Burn, epilogue |

### 1.4 Mix targets (for Merve in Unity)

| Group | Target loudness | Notes |
| :-- | :-- | :-- |
| Music | about −16 LUFS integrated | Ducks −6 dB under conversations and the journal, −10 dB in the pause menu (game audio is paused anyway) |
| Ambience beds (SFX) | about −24 LUFS | About 8 dB under the music; room beds crossfade over 1.5 s |
| SFX one-shots | peaks about −6 dBFS | Footsteps quiet (−18 dBFS peaks); stingers loud |
| UI | peaks about −10 dBFS | Short, never longer than 0.6 s except full-screen moments |

---

## 2. The two sites: which one for what, and settings

| Site | Best for | Settings |
| :-- | :-- | :-- |
| **Stable Audio** (stableaudio.com) | Music loops, dance songs with an exact BPM, long ambience beds (60–180 s), drones | Set **Duration** to the Sec column. Write the BPM and key in the prompt. For loops, add "seamless loop" and pick a duration that ends on a bar (already done here). Make 3–4 takes. |
| **ElevenLabs Sound Effects** (elevenlabs.io → Sound Effects) | Every one-shot SFX: steps, UI, bells, hits, foley, stingers under 30 s, short ambience loops | Set **Duration** to the Sec column (max 30 s). **Prompt influence**: about 0.7 for exact sounds (UI, bells), about 0.4 for natural sounds with variety (steps, crowd). Turn **Loop** on for rows marked Loop. Each run gives several takes: keep variations from them. |
| **ElevenLabs Music** (elevenlabs.io → Music) | Pieces with a shape (intro → build → end): cutscene music, the finale, credits, themes with voice | Set the length. Switch to **instrumental** unless the prompt asks for wordless vocals (we never want lyrics). Section prompts can be written as "0:00–0:20 …, 0:20–0:50 …". |

**Prompt recipes** (how the prompts below are written):
- **SFX (ElevenLabs):** [what makes the sound] + [material and size] + [action] + [space or room] + [length or shape] + [what to avoid]. Example: "Single soft barefoot step on dusty sandstone floor, light dancer, small sand grit crunch, dry palace hall, close, no music."
- **Music (Stable Audio):** [genre and mood], [instruments], [rhythm and tempo], [key], [space and texture], [structure]. Example: "Cinematic Middle Eastern desert ambient, solo oud and low drone, 72 BPM, D Hijaz, wind and sand texture, seamless loop."
- Always end SFX prompts with **"no music, no voice"**, unless the row is a voice or music sound.
- To get **variations**, generate the same prompt again rather than changing it. To change one detail, change one word.

**Check before you generate** (`gdd.md`: AI audio only if the terms allow our use):
- Read the plan's terms on the day: free plans may limit use or ask for credit.
- Write the plan name and the date in `Docs/Production/Licenses.md` for every file.
- List ElevenLabs and Stable Audio in the Credits' AI disclosure.

---

## 3. Music: background loops and themes (group Music, 2D)

Who triggers it: `DayNightManager` (day / night / chapter), the Scene Director (key scenes), Cutscene Timelines, `TitleMenu` and `UI_Credits`.

| Clip | Where / when | Tool | Sec | Loop | Prio |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Music_Menu` | Title screen, after the Celestial Opening (embers over the dying sun) | SA | 80 | Loop | **M** |
| `S_Music_PalaceDay` | Exploring by day, Chapters 1–5 | SA | 80 | Loop | **M** |
| `S_Music_PalaceDay_Ch4` | Days of Chapters 4–5: festival banners, the same loop with a festival frame drum (*proposed*, can reuse the day loop) | SA | 80 | Loop | C |
| `S_Music_PalaceNight` | Night, before the dance (after the Eclipse) | SA | 80 | Loop | S |
| `S_Music_Stealth` | Tailing Zafir (Ch 1, Ch 4), being followed by the king's servant (Ch 5); on top of or instead of the day loop | SA | 64 | Loop | S |
| `S_Music_Romance` | Zafir key scenes, the rooftop (Ch 5), fountain talk (Ch 3), first rehearsal (Ch 2) | SA or EL-M | 96 | Loop | S |
| `S_Music_Vashir` | Vashir's audience (Ch 3), his trap talk (Ch 6), the private dance's lead-in | SA | 80 | Loop | S |
| `S_Music_Conversation` | Under ordinary conversations (Nura, Idris, Omar, Ilyas, Tariq, Aisha) when no special theme plays; very quiet | SA | 64 | Loop | C |
| `S_Music_Tension` | Chapter 6, festival eve and the trap | SA | 64 | Loop | S |
| `S_Music_Death` | Chapter 6 ending: Sahra dies in Zafir's arms | EL-M | 60 | One-shot | S |
| `S_Music_GhostPalace` | Chapter 7 spirit walk | SA | 120 | Loop | S |
| `S_Music_Finale` | The last ember of Ch 7, the fire turns gold, then the Epilogue (phoenix rises) | EL-M | 120 | One-shot | S |
| `S_Music_Prologue` | Prologue "Ash": Tamra burns, a girl walks out of the smoke, ten years later the palace gate | EL-M | 75 | One-shot | S |
| `S_Music_Credits` | Credits | EL-M | 150 | One-shot | C |
| `S_Music_Journal` | Under the Rumor Journal and the palace map (music ducks and this hush plays) (*proposed*) | SA | 48 | Loop | C |

### Music prompts (copy each block as it is)

**`S_Music_Menu`** (SA, 80 s; 60 BPM, 20 bars)
```
Cinematic desert ambient, vast and lonely, deep sub-bass drone swelling slowly like dunes, wind carrying fine sand hiss, distant breathy wordless female voice singing a slow rising four-note phrase with Middle Eastern ornaments, soft glittering crotales and glass shimmer, warm low brass swell every eight bars, no drums, 60 BPM, in D Hijaz Phrygian dominant scale, huge reverb, golden and mysterious, seamless loop
```

**`S_Music_PalaceDay`** (SA, 80 s; 72 BPM, 24 bars)
```
Middle Eastern palace intrigue, tense and nocturnal, solo oud playing a sparse melody, soft frame drum and riq pattern, low cello drone, light qanun ripples, faint desert wind and sand texture underneath, occasional finger-cymbal shimmer, restrained and elegant, 72 BPM, in D Hijaz Phrygian dominant scale, cinematic, warm gold tone, seamless loop
```

**`S_Music_PalaceDay_Ch4`** (SA, 80 s; 72 BPM)
```
Middle Eastern palace music before a great festival, solo oud melody, steady daf frame drum with a festive pulse, low drone, distant ney flute, cloth banners and wind texture, finger cymbals, growing excitement but still secretive, 72 BPM, in D Hijaz Phrygian dominant scale, warm gold, seamless loop
```

**`S_Music_PalaceNight`** (SA, 80 s; 60 BPM)
```
Quiet Middle Eastern night ambient, low drone, soft oud notes far apart, gentle singing bowl tones, crickets-like shimmer, slow wind over sand, a single breathy ney flute phrase now and then, no drums, calm but watchful, 60 BPM, in D Hijaz Phrygian dominant scale, moonlit, deep reverb, seamless loop
```

**`S_Music_Stealth`** (SA, 64 s; 90 BPM, 24 bars)
```
Cinematic stealth tension, muted darbuka and frame drum pulse, plucked oud ostinato in low register, ticking finger cymbals, sub-bass heartbeat, sand hiss and wind, short bowed-metal scrapes, sneaking and careful, 90 BPM, in D Hijaz Phrygian dominant scale, dark gold, seamless loop
```

**`S_Music_Romance`** (SA or EL-M, 96 s; 60 BPM)
```
Intimate and hushed cinematic love theme, slow and tender, soft breathy wordless female voice close to the listener, gentle plucked oud and nylon guitar, warm sustained string pads, a soft male humming melody like an old village harvest song answering her, faint desert wind, long reverb tails, calm before a storm, no drums, 60 BPM, in D minor with Middle Eastern Hijaz color, golden and fragile, seamless loop
```

**`S_Music_Vashir`** (SA, 80 s; 60 BPM)
```
Slow, warm and unsettling sacred music, low male choir humming a held chord, Tibetan singing bowl, bowed metal and glass, temple bell far away, candle flicker texture, a drone note that slowly bends downward, beautiful but wrong, priestly and menacing, no drums, 60 BPM, in D Hijaz Phrygian dominant scale, dark gold, deep reverb, seamless loop
```

**`S_Music_Conversation`** (SA, 64 s; 60 BPM)
```
Very soft background music for dialogue, sparse oud notes, quiet low drone, gentle qanun shimmer, faint sand wind, no melody that pulls attention, no drums, 60 BPM, in D Hijaz Phrygian dominant scale, warm, minimal, seamless loop
```

**`S_Music_Tension`** (SA, 64 s; 90 BPM)
```
Cinematic dread before a festival, pounding low frame drums and taiko hits, rising tremolo strings, distant deep brass blasts like a horn across the desert, sub-bass pulse, distant crowd and fire texture, sand storm wind building, Middle Eastern percussion, urgent and heavy, 90 BPM, in D Hijaz Phrygian dominant scale, seamless loop
```

**`S_Music_Death`** (EL-M, 60 s, instrumental with wordless voice)
```
Heartbreaking cinematic farewell, very slow, solo cello and breathy wordless female voice singing a rising four-note phrase that breaks off, soft male humming of a simple village song underneath, warm strings swelling once then falling away, wind and drifting sand, ends in near silence with one fading bell, in D minor with Hijaz color, intimate, no drums, no lyrics
```

**`S_Music_GhostPalace`** (SA, 120 s; no beat)
```
Ethereal ghost ambient, empty palace, reversed drones, distant wordless choir like an echo from far away, muffled underwater feeling, ash and sand drifting in wind, glass harmonica shimmer, slow singing bowls, a faint far festival drum heard through walls, floating and grieving, no rhythm, in D Hijaz Phrygian dominant scale, vast reverb, seamless loop
```

**`S_Music_Finale`** (EL-M, 120 s, instrumental with wordless choir)
```
Epic triumphant cinematic finale, 0:00–0:25 a single breathy female voice over a deep desert drone and soft fire crackle, 0:25–0:55 frame drums and taiko enter like a heartbeat, strings rise, 0:55–1:30 full wordless choir and huge low brass sing a rising four-note theme, crotales and gongs bloom into golden shimmer, a great bird cry over the music, 1:30–2:00 the sun returns: warm major resolution in D, long golden reverb tail, no lyrics
```

**`S_Music_Prologue`** (EL-M, 75 s, instrumental with wordless voice)
```
Cinematic prologue, 0:00–0:30 grief: a huge fire roars far away, deep drone, low brass, a lone breathy wordless female voice crying a Middle Eastern melody, 0:30–0:45 silence except wind and drifting ash, a child-like small bell, 0:45–1:15 mystery: ten years later, desert wind and sand hiss, soft oud and frame drum arrive, a palace gate feeling, in D Hijaz Phrygian dominant scale, no lyrics
```

**`S_Music_Credits`** (EL-M, 150 s, instrumental with wordless voice)
```
Warm, bittersweet cinematic end credits, slow, plucked oud and nylon guitar playing a gentle village harvest song melody, soft breathy wordless female voice joins, warm strings, light frame drum in the middle section, desert wind and golden shimmer, grows to a hopeful swell with choir, then ends quietly on a single oud note, in D minor turning to D major at the end, no lyrics
```

**`S_Music_Journal`** (SA, 48 s; 60 BPM)
```
Soft contemplative ambient, parchment and candlelight mood, low warm drone, sparse celesta and glass shimmer notes, faint sand trickling, no drums, 60 BPM, in D Hijaz Phrygian dominant scale, quiet, seamless loop
```

---

## 4. Dance songs (group Music, 2D, `DanceMinigame` with `PlayScheduled`)

The song is the clock of the minigame: the notes in `SO_DanceCharts` are written in **beats**, so the BPM must be exact. Night 1 is already set at **100 BPM, 30 s** in `SO_DanceCharts`; the other BPMs are *proposed* and go into the chart rows when the songs are made.
- **Generate 4 s longer than the Sec column, then cut the start exactly on the first downbeat**, so beat 0 is at 0.00 s. Give Tuana (charts) the final BPM.
- The 3 count-in taps are a separate SFX (`S_Dance_Countdown`, section 12), so the song can start on beat 1.
- Instruments are kept clear and percussive, so the beat is easy to hear and to chart.

| Clip | Night | Sec | BPM | Mood | Prio |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Dance_Night1` | Ch 1, Throne Hall | 30 (+4) | **100** (fixed) | Steady, elegant court dance, first night nerves | **M** |
| `S_Dance_Night2` | Ch 2, Throne Hall | 33 (+4) | 104 | A little faster, more confident | S |
| `S_Dance_Night3` | Ch 3, King's Chamber, private dance for Vashir | 36 (+4) | 90 | Slower, seductive, darker, candlelit | S |
| `S_Dance_Night4` | Ch 4, Throne Hall | 39 (+4) | 110 | Faster, the festival begins to show | S |
| `S_Dance_Night5` | Ch 5, Throne Hall, duet with Zafir | 42 (+4) | 116 | Warm duet, two lines answering each other | S |
| `S_Dance_Night6` | Ch 6, King's Chamber, last solo (fixed outcome) | 45 (+4) | 126 | Fastest, dramatic, doom underneath | S |
| `S_Dance_OneSong` | Cut order 3 (GDD): one song at rising tempo replaces Nights 2–6 | 45 (+4) | 104 | Medium; Unity can raise its pitch and tempo per night | C |

**`S_Dance_Night1`** (SA, 34 s)
```
Middle Eastern belly dance music, elegant royal court, clear darbuka and riq rhythm on every beat, oud melody, finger cymbals on the off-beats, low drone, sand and gold shimmer accents, steady and graceful, 100 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, strong clear beat
```

**`S_Dance_Night2`** (SA, 37 s)
```
Middle Eastern dance music, confident and lively, clear darbuka and frame drum rhythm, qanun runs, oud melody, finger cymbals, light handclaps, golden shimmer, 104 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, strong clear beat
```

**`S_Dance_Night3`** (SA, 40 s)
```
Slow seductive Middle Eastern dance, dark and candlelit, deep frame drum and soft darbuka with a clear pulse, breathy ney flute, low male choir hum underneath, singing bowl, finger cymbals, intimate and dangerous, 90 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, clear beat
```

**`S_Dance_Night4`** (SA, 43 s)
```
Festive Middle Eastern dance music, fast darbuka and daf rhythm, oud and qanun melody in unison, finger cymbals, handclaps, distant crowd excitement, golden brass accents, joyful but tense, 110 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, strong clear beat
```

**`S_Dance_Night5`** (SA, 46 s)
```
Romantic Middle Eastern duet dance, warm and fast, darbuka and frame drum rhythm, two melodies answering each other: oud and violin, breathy wordless female voice joins in the second half, finger cymbals, golden shimmer, playful and tender, 116 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, strong clear beat
```

**`S_Dance_Night6`** (SA, 49 s)
```
Dramatic fast Middle Eastern dance, driving darbuka, taiko and frame drums, urgent oud and string ostinato, deep brass blasts, sand storm wind rising, finger cymbals, a feeling of doom and fire, intense, 126 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, very clear beat
```

**`S_Dance_OneSong`** (SA, 49 s)
```
Middle Eastern court dance music, clear darbuka and riq rhythm, oud melody, finger cymbals, low drone, golden shimmer, neutral mood that works slow or fast, 104 BPM, 4/4, in D Hijaz Phrygian dominant scale, starts on the first beat with no intro, strong clear beat
```

---

## 5. Celestial transitions and full-screen stingers (group UI or Music, 2D)

These sit on Tuana's Celestial kit animations (`UI/CelestialMotion.cs`, `ChapterRevealView`, `NightSurvivedView`). The videos run at 30 fps; lengths below come from the kit's beat sheets in the code. If a clip's real length differs, match the sound to the video (frame count ÷ 30).

| Clip | When (code) | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Motion_Opening` | The Celestial Opening on the first title screen (`CelestialClip.Opening`), 0–7.8 s, then "Press any key" | EL-SFX | 8 | S | Cinematic opening swell, deep desert wind rising, fine sand hiss growing into a golden shimmer of crotales and glass, low brass bloom at the end, sparkling embers, in D, no voice |
| `S_Motion_Opening_Loop` | While "Press any key" breathes (frame 240 to the end) | EL-SFX (Loop) | 6 | C | Soft breathing golden shimmer loop, gentle glass and crotale glints, faint wind, very calm, seamless loop, no music, no voice |
| `S_Motion_Loading_Loop` | Loading Ritual, Title → Palace, the dust circles (2.0–6.0 s, loops while loading) | EL-SFX (Loop) | 4 | S | Swirling sand and golden dust circling slowly, soft granular whoosh, faint shimmering chimes, hypnotic, seamless loop, no music, no voice |
| `S_Motion_Loading_Burst` | Loading Ritual at 100 % (6.1 s): the dust bursts | EL-SFX | 2 | S | Bright burst of golden dust, soft whoosh opening into shimmering bell sparkle, short and magical, no music, no voice |
| `S_Motion_Eclipse` | The Eclipse at nightfall (Day → Night) | EL-SFX | 6 | **M** | Cinematic eclipse, the sun goes dark, deep low drone falling in pitch, wind dies away, sand hiss fading, a low gong bloom, then a cold silvery shimmer of night, no music, no voice |
| `S_Motion_EmberBurn` | The Ember Burn between chapters and for Restart Chapter | EL-SFX | 4 | **M** | Paper and parchment catching fire and burning away, fast ember crackle and whoosh, glowing sparks rising, ends in a soft warm swell, no music, no voice |
| `S_Motion_AstrolabeIris` | The Astrolabe Iris for Quit to Title (closes, then opens) | EL-SFX | 3 | S | Heavy brass astrolabe rings turning and closing, mechanical metal click and soft grinding, golden shimmer, then a gentle opening whoosh, no music, no voice |
| `S_Stinger_ChapterReveal` | The whole Chapter Reveal (7.0 s); alternative to the separate pieces in section 13.6 | EL-SFX | 7 | **M** | Cinematic title reveal, low frame drum hit and deep brass swell, bright golden shimmer bursts, rising crotales, ink-like whoosh, choir-like pad settles warmly, fades out, in D, no voice |
| `S_Stinger_NightSurvived` | Night Survived after every dance (whole 4.3 s build) | EL-SFX | 5 | S | Triumphant short stinger, warm brass and gong bloom, golden sparkles rising, a heavy wax seal stamping down with a thud at the end, warm glow tail, no voice |
| `S_Stinger_Caught` | Suspicion reaches 100: caught, back to the checkpoint | EL-SFX | 3 | **M** | Sudden harsh stinger, big taiko and frame drum hit with a low brass blast, metal scrape, dark reverse swell before it, sand storm burst, alarming, no voice |
| `S_Stinger_KeyScene` | The chapter's key conversation (Zafir or Vashir) opens | EL-SFX | 4 | C | Soft cinematic sting, deep drone and a single low bell, golden shimmer rising slowly, a sense of importance, no voice |
| `S_Stinger_ChapterEnd` | Chapter complete, the closing line | EL-SFX | 4 | S | Gentle closing sting, warm low brass and a soft bell in D, sand and wind fading, calm and final, no voice |

---

## 6. Ambience beds (group SFX, 2D per room, fade in when Sahra enters)

Long, quiet beds under the music. Each room bed fades in (1.5 s) when Sahra enters the room (a trigger volume per room, *proposed*; `MapLocation` markers already know the rooms). **Desert layer:** `S_Amb_DesertWind_Far` plays quietly everywhere outside, so the palace always sits in the dying desert.

| Clip | Where | Tool | Sec | Loop | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Amb_DesertWind_Far` | Everywhere outdoors, very low, every chapter (*new*) | SA | 90 | Loop | **M** | Distant desert wind ambience, soft endless wind over dunes, fine sand grains hissing over stone, deep low rumble, no music, no voice, seamless loop |
| `S_Amb_Garden_Night` | Garden of Dusk (hub) | SA | 90 | Loop | **M** | Palace garden at dusk ambience, gentle warm wind, leaves rustling, crickets, distant murmuring court, soft sand blowing over stone paths, no music, seamless loop |
| `S_Amb_Garden_Day` | Garden of Dusk by day (*new*: day and night now differ) | SA | 90 | Loop | S | Hot palace courtyard by day, dry wind, sand hiss, a few distant birds, far voices of servants, cloth flapping, no music, seamless loop |
| `S_Amb_DancersQuarters` | Dancers' Quarters, Sahra's room, practice room | SA | 90 | Loop | S | Quiet women's quarters ambience, soft room tone, distant women chatting and laughing softly, small bells now and then, silk rustling, oil lamp hiss, no music, seamless loop |
| `S_Amb_ThroneHall_Court` | Throne Hall by day | SA | 90 | Loop | **M** | Large stone throne hall with a royal court, low polite crowd murmur with no clear words, robes rustling, fire bowls crackling, echo of footsteps, no music, seamless loop |
| `S_Amb_ThroneHall_Night` | Throne Hall at night, before the dance (*new*) | SA | 90 | Loop | S | Grand stone hall at night before a performance, expectant quiet crowd murmur, braziers crackling, a soft drum tuning far away, wind at the high windows, no music, seamless loop |
| `S_Amb_KingsChamber` | King's Chamber | SA | 90 | Loop | S | Almost silent royal bedchamber, many candles hissing softly, heavy thick air, a slow draft moving curtains, faint low hum, no music, seamless loop |
| `S_Amb_ServantsPassage` | The servants' passage behind the curtain | EL-SFX (Loop) | 20 | Loop | C | Narrow stone passage ambience, cold draft whistling through a gap, sand trickling, dripping, close and tight, no music, seamless loop |
| `S_Amb_GuardPost` | Guard Post and City Gate | SA | 90 | Loop | S | Guard post at a palace gate at night, brazier crackling, armor clinking, men talking low far away, a horse snorting in the distance, desert wind outside the walls, no music, seamless loop |
| `S_Amb_Rooftop` | Rooftop Terrace | SA | 90 | Loop | S | Palace rooftop at night, strong desert wind, smoke and fire crackle far below, faint city sounds far away, sand blowing across the stone, no music, seamless loop |
| `S_Amb_Corridor` | Stairs and passages between rooms | EL-SFX (Loop) | 20 | Loop | C | Empty stone corridor room tone, soft far echo, light draft, faint sand hiss, no music, seamless loop |
| `S_Amb_Ch2_Search` | Chapter 2 day, Dancers' Quarters (the knife search) | EL-SFX (Loop) | 25 | Loop | C | Tense search ambience, chests and drawers opened in another room, wood creaks, guards giving orders far away, footsteps hurrying, no music, seamless loop |
| `S_Amb_Ch4_Banners` | Chapters 4–5, garden (festival banners) | EL-SFX (Loop) | 20 | Loop | C | Large cloth banners flapping in warm desert wind, ropes creaking, sand blowing, no music, seamless loop |
| `S_Amb_Ch5_Blossom` | Chapter 5, garden (plum blossoms) (*new*) | EL-SFX (Loop) | 20 | Loop | C | Gentle night garden breeze through blossoming trees, petals and leaves softly rustling, soft crickets, calm, no music, seamless loop |
| `S_Amb_Ch6_FestivalEve` | Chapter 6, most of the palace | SA | 90 | Loop | S | Busy palace on the eve of a great fire festival, crowd voices, distant drums rehearsing, people hurrying, carts and wood stacked, torches crackling, excited and tense, no music, seamless loop |
| `S_Amb_Ch6_EmptyHall` | Chapter 6, around the King's Chamber | EL-SFX (Loop) | 25 | Loop | C | Strangely empty stone hall, only wind and a faint far drum, unnerving silence, sand hiss, no music, seamless loop |
| `S_Amb_Ch7_Ghost` | Chapter 7, the whole palace | SA | 120 | Loop | S | Ghostly muffled ambience, as if underwater, ash wind drifting upward, distant festival crowd and fire heard through walls, faint reversed whispers, no music, seamless loop |
| `S_Amb_Ch7_Festival_Far` | Chapter 7, over the walls (the Crimson Zenith) | SA | 60 | Loop | C | Far away crowd chanting at a great fire festival, huge bonfire roaring in the distance, drums, heard from behind palace walls, no music, seamless loop |
| `S_Amb_Prologue_Fire` | Prologue, burning Tamra | SA | 60 | Loop | S | Village burning at night, big fire roar, wooden beams cracking and collapsing, wind, distant people crying out softly (not graphic), no music, seamless loop |
| `S_Amb_Prologue_Gate` | Prologue, ten years later at the palace gate (*new*) | EL-SFX | 15 | One-shot | C | Arrival at a desert palace gate, wind and sand, camel bells far away, a huge wooden gate creaking open, a far temple bell, no music |
| `S_Amb_Epilogue_Court` | Epilogue, the sacred fire | EL-SFX | 12 | One-shot | S | Huge crowd at a sacred fire gasps in shock, falls silent, then erupts into cheering, fire roaring, no music |

---

## 7. World point sounds (group SFX, 3D, on prefabs)

| Clip | Placed on | Tool | Sec | Loop | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Fountain_Loop` | The fountain in the Garden of Dusk (the hub landmark, heard from every doorway, `level-design.md`) | EL-SFX (Loop) | 20 | Loop | **M** | Stone fountain in a palace courtyard, steady running water falling into a basin, gentle splashes, no music, seamless loop |
| `S_Fire_Lantern` | Lantern prefabs | EL-SFX (Loop) | 10 | Loop | S | Small oil lantern flame, soft flicker and tiny crackle, close, no music, seamless loop |
| `S_Fire_Brazier` | Braziers and fire bowls (practice room, Guard Post, Throne Hall) | EL-SFX (Loop) | 15 | Loop | **M** | Iron brazier with burning wood, warm crackling fire, small pops and embers, no music, seamless loop |
| `S_Fire_Candles` | Candle groups, King's Chamber | EL-SFX (Loop) | 10 | Loop | C | Many small candles burning, very soft hiss and flutter, quiet, no music, seamless loop |
| `S_Fire_Torch` | Wall torches (*new*) | EL-SFX (Loop) | 10 | Loop | C | Wall torch burning, fluttering flame in wind, crackle, no music, seamless loop |
| `S_Candle_Pinch` | Vashir pinches out a flame with his fingers | EL-SFX | 1 | One-shot | C | Candle flame pinched out between fingers, tiny wet tss sound, faint smoke puff, no music |
| `S_Curtain_Sway` | King's Chamber curtain (the draft) | EL-SFX (Loop) | 10 | Loop | C | Heavy silk curtain moving softly in a draft, cloth rustle and gentle wind, no music, seamless loop |
| `S_Banner_Flap` | Festival banners (Ch 4–6) | EL-SFX (Loop) | 10 | Loop | C | Single cloth banner flapping in gusty wind, close, no music, seamless loop |
| `S_Birds_Night` | Garden trees (random, every 20–60 s) | EL-SFX | 3 | Random | C | Distant owl hooting once in a warm night, desert night bird call, no music; variations: 3 |
| `S_Wind_Chime` | Garden or rooftop hanging chimes (*new*, gives the hub its shimmer) | EL-SFX | 4 | Random | C | Brass wind chime moved by a soft gust, delicate golden shimmering tones, no music; variations: 3 |
| `S_Sand_Gust` | Random sand gust at doorways and the rooftop (*new*) | EL-SFX | 4 | Random | S | A sudden gust of desert wind blowing sand across stone, grains hissing and skittering, no music; variations: 3 |
| `S_Gate_Rattle` | City Gate, `LockedDoor.TriedLocked` | EL-SFX | 2 | One-shot | S | Heavy iron-bound wooden gate pushed but locked, chains rattling, dull thud, no music |
| `S_Door_Locked` | King's Chamber main doors, `LockedDoor.TriedLocked` (*new*) | EL-SFX | 1.5 | One-shot | S | Heavy ornate wooden double door tried but locked, brass handle rattle, firm clunk, no music |
| `S_Door_Unlock_Open` | A `LockedDoor` opens (its leaves turn) (*new*) | EL-SFX | 3 | One-shot | S | Heavy palace double door unlocking and swinging open slowly, iron latch clank, deep hinge creak, no music |
| `S_Door_Wood` | Ordinary doors between rooms (if they open) | EL-SFX | 2 | One-shot | C | Heavy wooden door opening and closing in a stone palace, soft creak, no music |
| `S_Wardrobe_Open` | `P_Wardrobe` in the Dancers' Quarters (*new*) | EL-SFX | 1.5 | One-shot | S | Carved wooden wardrobe doors opening, soft creak, silk garments brushing, no music |

---

## 8. Characters, movement and foley (group SFX, 3D)

Footsteps play from **Animation Events** on the walk and run clips (`technical_design.md` 9). Make each clip as **one step**; ask for variations by generating again.

| Clip | When | Tool | Sec | Var. | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Step_Sahra_Stone_Walk` | Sahra walks on stone (2.2 m/s) | EL-SFX | 0.5 | 6 | **M** | Single soft barefoot step on dusty sandstone floor, light dancer, small sand grit crunch, dry stone hall, close, no music, no voice |
| `S_Step_Sahra_Stone_Run` | Sahra runs (4.5 m/s) | EL-SFX | 0.5 | 6 | **M** | Single quick barefoot running step on sandy stone floor, light and fast, sand grit, close, no music, no voice |
| `S_Step_Sahra_Sand` | Garden paths and the rooftop where sand has gathered (*new*) | EL-SFX | 0.5 | 4 | S | Single soft barefoot step on a thin layer of sand over stone, gentle crunch and grain slide, close, no music, no voice |
| `S_Step_Sahra_Grass` | Garden grass or soil (if the garden has it) | EL-SFX | 0.5 | 4 | C | Single soft barefoot step on dry grass, light rustle, close, no music, no voice |
| `S_Step_Sahra_Carpet` | Throne Hall and King's Chamber rugs (*new*) | EL-SFX | 0.5 | 4 | C | Single soft barefoot step on a thick rug, muffled, quiet, close, no music, no voice |
| `S_Step_Sahra_Stairs` | Stairs to the rooftop (the smooth walk surfaces) | EL-SFX | 0.5 | 4 | C | Single barefoot step on a stone stair, slightly hollow, close, no music, no voice |
| `S_Anklet_Jingle` | Every few steps, layered on Sahra's steps (Ch 1–3, 5–7) | EL-SFX | 0.6 | 4 | S | Small brass anklet bells jingling once with a step, delicate golden shimmer, close, no music, no voice |
| `S_Anklet_Jewel` | Ch 4: the king's jeweled anklet replaces the Tamra cord (richer sound) | EL-SFX | 0.6 | 4 | C | Rich jeweled gold anklet with tiny bells and beads clinking once with a step, luxurious shimmer, close, no music, no voice |
| `S_Cloth_Silk` | Sahra moves, turns, stops | EL-SFX | 0.6 | 4 | S | Soft silk dancer's skirt and veil rustling with a turn, light, close, no music, no voice |
| `S_Land_Stop` | Sahra stops sharply after running (*new*) | EL-SFX | 0.5 | 2 | C | Barefoot skid stop on sandy stone, short sand scuff, silk swish, close, no music, no voice |
| `S_Outfit_Change` | `Wardrobe`: "Change clothes" (`SahraOutfits.Next`) (*new*) | EL-SFX | 2 | 2 | S | Quick change of silk clothes, fabric swishing and folding, small bells and jewelry clinking, a soft golden shimmer at the end, no music, no voice |
| `S_Step_Guard_Stone` | Guards walking (patrol) | EL-SFX | 0.5 | 6 | **M** | Single heavy leather boot step on stone, armored palace guard, firm, close, no music, no voice |
| `S_Guard_Armor` | Layered on guard steps | EL-SFX | 0.5 | 3 | S | Light scale armor and belt buckles clinking with one step, spear shaft tap, no music, no voice |
| `S_Step_NPC_Soft` | Ambient NPCs, Omar (the king's servant), Ilyas, Aisha | EL-SFX | 0.5 | 4 | C | Single soft slipper step on stone, quiet servant, close, no music, no voice |
| `S_Step_Zafir` | Zafir walking (tails Ch 1 and Ch 4, the spark, `ZafirTail`) | EL-SFX | 0.5 | 4 | C | Single light quiet leather sandal step on stone, graceful dancer, close, no music, no voice |
| `S_Step_Vashir` | Vashir walking (slow, robed) (*new*) | EL-SFX | 0.8 | 3 | C | Single slow heavy step in soft shoes on stone, long heavy robes dragging and rustling, close, no music, no voice |
| `S_Step_Spirit` | Sahra in Chapter 7 | EL-SFX | 0.6 | 3 | C | A soft airy whoosh like a footstep made of wind, faint ember crackle and drifting ash, ghostly, no music, no voice |
| `S_Hide_Enter` | Sahra slips into a hiding spot (`HidingSpot.HiddenChanged` true) | EL-SFX | 1 | 2 | S | Quickly slipping behind a heavy curtain, cloth rustle, a short held breath, close, no music |
| `S_Hide_Exit` | Sahra leaves a hiding spot | EL-SFX | 1 | 2 | S | Stepping out from behind a curtain, cloth rustle, soft exhale, close, no music |
| `S_Knife_Steal` | Ch 1: "Take his knife" (`KnifeTake`) | EL-SFX | 1 | 1 | S | A thin dagger slid quietly out of a leather sheath, soft metal whisper, very quick, close, no music, no voice |
| `S_Knife_Hide` | Ch 2: "Hide the knife (…)" (`KnifeHidingPlace`) (*new*) | EL-SFX | 1.5 | 2 | S | Hiding a small dagger, cloth wrapping around metal, a soft wooden or stone placement thud, quiet, no music, no voice |
| `S_Knife_Check` | Ch 2: "Check the …" (her hiding place after the search) (*new*) | EL-SFX | 1.5 | 1 | C | Searching a hiding place quickly, cloth pulled aside, small metal clink found, no music, no voice |
| `S_Knife_Return` | Ch 2: after the rehearsal Zafir gives the knife back (*new*) | EL-SFX | 1 | 1 | C | A dagger handed over and caught in a palm, soft leather and metal, no music, no voice |
| `S_Knife_Draw` | Knife at Zafir's throat (Ch 4), the trap (Ch 6) | EL-SFX | 1.5 | 2 | S | Curved dagger drawn fast from a sheath, sharp ringing metal shing, close, no music, no voice |
| `S_Blade_Hit` | Ch 6: Sahra is cut down | EL-SFX | 1.5 | 1 | S | Dull muffled blade strike through cloth, not gory, a sharp breath, cinematic and restrained, no music |
| `S_Body_Fall` | Ch 6 death | EL-SFX | 2 | 1 | C | A light body falling softly to a stone floor, silk and jewelry settling, quiet, no music |
| `S_Chest_Open` | Knife hiding places, costume chest (Ch 2) | EL-SFX | 1.5 | 1 | C | Old wooden chest lid opening, creak, fabric inside shifting, no music |
| `S_Tile_Loose` | Loose tile hiding place (Ch 2) | EL-SFX | 1.5 | 1 | C | Loose stone floor tile lifted, gritty stone scrape and sand, no music |
| `S_Door_Knock` | `NpcVisit`: a character waits at Sahra's door at chapter start (*new*) | EL-SFX | 1.5 | 2 | C | Three polite knocks on a heavy wooden door, stone hall echo, no music, no voice |

---

## 9. Voices: wordless murmurs and barks (group SFX)

No voice acting in the must-have scope (GDD: text only), so voices are **wordless**: short murmurs, hums and breaths that play when a line appears, to give each person a feeling. **EL-SFX** handles these well; keep prompt influence around 0.5 and always add "no words".

| Clip | When | Tool | Sec | Var. | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Crowd_Murmur_Court` | Throne Hall court, around nobles | SA | 60 | Loop | **M** | Royal court crowd walla in a stone hall, polite low murmuring men and women, no clear words, seamless loop, no music |
| `S_Crowd_Murmur_Small` | Groups of 2–3 ambient NPCs (3D) | EL-SFX (Loop) | 15 | Loop | S | Two or three people chatting quietly nearby, indistinct murmur, no clear words, seamless loop, no music |
| `S_Crowd_Festival` | Ch 6 festival eve, Ch 7 far away, Epilogue | SA | 60 | Loop | S | Big festival crowd cheering and chanting outdoors, drums underneath, fire roaring, no clear words, seamless loop, no music |
| `S_Bark_Murmur_Male` | Ambient bark appears (male) | EL-SFX | 1 | 6 | S | Short thoughtful male murmur "hm" or "mm", no words, close, no music |
| `S_Bark_Murmur_Female` | Ambient bark appears (female) | EL-SFX | 1 | 6 | S | Short female murmur, a soft "hm" or a little sigh, no words, close, no music |
| `S_Eavesdrop_Whisper` | Eavesdrop exchange playing (`EavesdropSpot`, about 10 s) | EL-SFX (Loop) | 12 | Loop | S | Two men whispering behind a wall, muffled, secretive, no clear words, seamless loop, no music |
| `S_Voice_Sahra` | Sahra's line appears (her sent line) (*new*) | EL-SFX | 1 | 3 | C | Soft young female breath before speaking, a small "mm", gentle, no words, close, no music |
| `S_Voice_Zafir` | Zafir's line starts | EL-SFX | 1 | 5 | C | Soft teasing young male laugh under his breath, a playful "hm", no words, close, no music |
| `S_Voice_Zafir_True` | Zafir's rare true line (no joke) (*proposed*) | EL-SFX | 1 | 2 | C | Quiet serious young male exhale, soft and sincere, no words, close, no music |
| `S_Voice_Zafir_Hum` | Zafir warming up, humming his harvest song (practice room, rooftop) (*new*) | EL-M | 10 | 1 | C | Young man softly humming a simple old village folk melody to himself, warm, slightly sad, no words, close, no music instruments |
| `S_Voice_Vashir` | Vashir's line starts | EL-SFX | 1.5 | 3 | C | Deep warm older male hum, slow and soft like a priest's blessing, a long breath, no words, close, no music |
| `S_Voice_Nura` | Nura's line starts | EL-SFX | 1 | 3 | C | Quick young female scoff, a tiny bell jingles from her braid, no words, close, no music |
| `S_Voice_Idris` | Captain Idris's line starts (*new*) | EL-SFX | 1 | 3 | C | Short stern male "hm", clipped and formal, armor shifts, no words, close, no music |
| `S_Voice_Omar` | Omar (the king's servant) line starts (*new*) | EL-SFX | 1 | 3 | C | Polite low male murmur trailing off nervously, no words, close, no music |
| `S_Voice_Ilyas` | Ilyas (the old priest) line starts (*new*) | EL-SFX | 1 | 3 | C | Gentle elderly male hum, devout and kind, a soft breath, no words, close, no music |
| `S_Voice_Tariq` | Tariq (the bored guard) line starts (*new*) | EL-SFX | 1 | 3 | C | Bored male sigh and grumble, tired, no words, close, no music |
| `S_Voice_Aisha` | Aisha's line starts (*new*) | EL-SFX | 1 | 3 | C | Sweet light female "mm" with a small giggle, no words, close, no music |
| `S_Voice_Guard_Notice` | A guard notices Sahra (`GuardAI` Notice) | EL-SFX | 1 | 3 | S | Suspicious male guard grunt "hm?", alert, no words, close, no music |
| `S_Sahra_Breath` | Sahra running long, hiding, caught | EL-SFX | 1.5 | 3 | C | Young woman breathing fast and quietly after running, trying to stay silent, close, no music |
| `S_Zafir_Confession_Bed` | Ch 7 confession pieces (after each ember) | SA | 30 | Loop | S | Soft grieving music bed, a young man humming a simple folk melody far away, warm strings, faint wind and ash, intimate, no words, in D minor, seamless loop |

---

## 10. Stealth and suspicion (group SFX, 2D)

From `SuspicionMeter`, `SuspicionView`, `GuardAI`, `HidingSpot`, `RestrictedZone`, `DoorScout`, `ZafirTail`.

| Clip | When (code) | Tool | Sec | Loop | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Suspicion_Rise` | The eye starts filling (a guard sees Sahra); loops while filling, pitch rises with the value | EL-SFX (Loop) | 4 | Loop | **M** | Low tense rising drone with a soft heartbeat pulse and sand hiss, uneasy, seamless loop, no music, no voice |
| `S_Suspicion_Watched` | Glow behind the eye breathes (`SuspicionView`, faster and redder as it grows) | EL-SFX (Loop) | 3 | Loop | S | Slow deep heartbeat, muffled, with a faint shimmering tension tone, seamless loop, no music, no voice |
| `S_Suspicion_Half` | The bar turns Ember at half (*new*) | EL-SFX | 1 | One-shot | C | Short warning shimmer, a low metallic ping with a sand swirl, no music, no voice |
| `S_Suspicion_Clear` | The guard loses sight, the eye empties | EL-SFX | 1.5 | One-shot | S | Soft relief release, falling airy whoosh and gentle shimmer fading, no music, no voice |
| `S_Guard_StopWatch` | A guard stops and watches her (sees something suspicious) | EL-SFX | 1 | One-shot | C | Armored guard stopping abruptly, boots scrape, armor clinks once, no music, no voice |
| `S_Restricted_Enter` | Sahra enters a closed `RestrictedZone` (`TrespassChanged` true) | EL-SFX | 1.5 | One-shot | S | Short dark warning tone, low rose-red feeling, a soft gong with a reverse swell, no music, no voice |
| `S_Restricted_Exit` | She leaves it (`TrespassChanged` false) | EL-SFX | 1 | One-shot | C | Soft release whoosh, tension lifting, no music, no voice |
| `S_Zafir_Save` | `DoorScout`: Zafir's scripted save, the meter clears (Ch 3) | EL-SFX | 2 | One-shot | C | A coin dropped and rolling on stone across the hall as a distraction, followed by a soft relief shimmer, no music, no voice |
| `S_Tail_Noticed` | `ZafirTail`: he noticed her on the way | EL-SFX | 1.5 | One-shot | C | Soft playful sting, a quick plucked oud note and a little shimmer, as if caught but not in danger, no voice |
| `S_Tail_Arrived` | `ZafirTail`: he arrived and turned his back (knife can be taken) | EL-SFX | 1.5 | One-shot | C | Quiet tense hush, a soft low drone swell and a single finger cymbal tick, no voice |
| `S_Servant_Lost` | Ch 5: the king's servant loses Sahra | EL-SFX | 2 | One-shot | C | Relief sting, falling airy whoosh into a warm golden shimmer, no voice |

---

## 11. Story and gameplay events (group SFX or UI, 2D)

| Clip | When (code) | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Bell_Nightfall` | Nightfall, goal "Perform in the Throne Hall" (`DayNightManager`; plays **from the Throne Hall** so the player can follow it, `level-design.md`) | EL-SFX | 8 | **M** | One deep bronze temple bell struck once, huge resonant golden tone with a long shimmering tail, distant desert palace, in D, no music |
| `S_Bell_Dusk` | Ch 3 dusk bell (`DuskBell`, at Sahra's 2nd clue; Ilyas leaves) | EL-SFX | 6 | S | A lighter brass temple bell struck twice, warm golden ring with shimmer, open air, in D, no music |
| `S_Bell_Midnight` | Ch 4 midnight bell (tail Zafir) | EL-SFX | 12 | S | A very deep slow bronze bell struck three times, dark and solemn, long tails, night air, in D, no music |
| `S_Bell_Afternoon` | Afternoon bell (pipeline Phase 13) | EL-SFX | 4 | C | A single light high brass bell strike, short golden ring, in D, no music |
| `S_DayToNight_Swell` | Day → night light fade (under the Eclipse, if the Eclipse is off) | EL-SFX | 5 | C | Slow cooling swell, warm wind fading, crickets fading in, a silvery shimmer, no music, no voice |
| `S_Clue_New` | A clue goes into the Rumor Journal (`ClueJournal`; decides the GDD's MISSING sound) | EL-SFX | 1.5 | **M** | Bright magical discovery chime, a crotale and glass shimmer rising, quick parchment rustle, golden and satisfying, no music, no voice |
| `S_Question_New` | "New question": the chapter question appears | EL-SFX | 2 | S | Deeper mysterious chime, a low bell and a rising shimmer, a question hanging in the air, in D, no music, no voice |
| `S_Secret_Overheard` | Eavesdrop finished: the clue is heard (`NoticeKind.Secret`) | EL-SFX | 1.5 | S | Secretive soft chime, a whisper of wind and a low glass tone, intriguing, no music, no voice |
| `S_Objective_Done` | A "do" objective is completed | EL-SFX | 1.5 | S | Warm short success sound, soft brass bell and golden sparkle, no music, no voice |
| `S_Favor_King` | "Favor of the King" notice (`NoticeKind.Favor`; good dance, Favor 60) | EL-SFX | 2 | S | Regal golden reward sound, a warm low brass swell and bright bells, a little sun-like shimmer, no music, no voice |
| `S_Relationship_Up` | Trust / Affection goes up (only if shown as a hint) | EL-SFX | 1 | C | Soft warm rising tone, gentle shimmer, no music, no voice |
| `S_Relationship_Down` | It goes down | EL-SFX | 1 | C | Soft low falling tone, a muted sand hiss, no music, no voice |
| `S_Checkpoint_Save` | Checkpoint saved at a chapter start (`GameManager`) | EL-SFX | 1 | C | Very soft single glass tone with a faint shimmer, no music, no voice |
| `S_Chapter_Card` | `UI_ChapterCard` fade in (old placeholder card; the Celestial reveal uses section 5 or 13.6) | EL-SFX | 3 | S | Low frame drum hit and a whoosh of fire and sand, short golden shimmer, no voice |
| `S_Ember_Idle` | Ch 7: near a soul ember (3D, loop) | EL-SFX (Loop) | 6 | S | Soft glowing hum, warm ember crackle and a high shimmering tone, magical, seamless loop, no music, no voice |
| `S_Ember_Pickup` | Ch 7: a soul ember is gathered (6 times; pitch up a step each time in Unity) | EL-SFX | 2.5 | S | Warm magical chime with a fire whoosh, a breathy female voice note blooming and fading, golden sparkles rising, in D, no words |
| `S_Ember_Memory` | Ch 7: the ember replays one of Sahra's lines (*new*) | EL-SFX | 4 | C | Dreamlike memory swell, reversed shimmer, soft wind, muffled and echoing, no music, no voice |
| `S_Fire_RedToGold` | Last ember: the fire turns from red to gold | EL-SFX | 6 | S | Huge magical swell, fire roar rising and turning into bright golden bell shimmer and choir-like pad, in D, triumphant, no words |
| `S_Phoenix_Rise` | Epilogue: Sahra rises from the fire as the phoenix | EL-SFX | 8 | S | Mighty fire roar bursting upward, great wings beating, a fierce high bird cry, golden shimmering sparks, epic, no music |
| `S_Vashir_Burns` | Epilogue: Vashir burns (not graphic) | EL-SFX | 4 | C | Sudden fire flare whooshing up and roaring, then dying down, not graphic, no voice |
| `S_Sun_Returns` | Epilogue: the sun returns (*new*) | EL-SFX | 6 | C | Warm sunrise swell, bright golden shimmer, gentle wind turning soft, birds beginning to sing, in D, no voice |

---

## 12. Dance minigame (group SFX, 2D)

From `DanceMinigame`, `DanceGrader`, `DanceScreenView` (4 lanes ← ↑ ↓ →, 0.25 s windows, accuracy results). Hit sounds must be short and in tune with D, so they don't break the song.

| Clip | When | Tool | Sec | Var. | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Dance_Board_In` | The board rises in, lanes draw down, targets pop (`DanceScreenView` entrance) | EL-SFX | 2 | 1 | S | Golden stage reveal, a soft rising shimmer, four quick crystal pops in sequence, no music, no voice |
| `S_Dance_Countdown` | Before the song: 3 taps (one file with 3 taps at the song's BPM, or 1 tap played 3 times) | EL-SFX | 0.4 | 1 | S | Single crisp frame drum tap, dry and clear, no music, no voice |
| `S_Dance_Hit_Perfect` | Note hit, perfect | EL-SFX | 0.4 | 3 | **M** | Single bright brass finger cymbal (zill) strike with a golden shimmer tail, very short, no music, no voice |
| `S_Dance_Hit_Good` | Note hit, good | EL-SFX | 0.3 | 3 | S | Single soft finger cymbal tap, gentle, short, no music, no voice |
| `S_Dance_Miss` | Note missed (quiet, must not break the music) | EL-SFX | 0.3 | 2 | **M** | Soft dull muffled thump with a little sand scatter, quiet, very short, no music, no voice |
| `S_Dance_Press_Empty` | Key pressed with no note near (*new*) | EL-SFX | 0.2 | 1 | C | Very soft cloth swish, tiny, no music, no voice |
| `S_Dance_Streak` | Every 10 hits in a row (*proposed*) | EL-SFX | 1 | 1 | C | Quick rising golden glitter sweep, light and joyful, no music, no voice |
| `S_Dance_Board_Out` | The board fades and settles before the results | EL-SFX | 1.5 | 1 | C | Soft falling shimmer settling, sand trickle, no music, no voice |
| `S_Dance_Result_Good` | > 80 %: Favor and the reward clue | EL-SFX | 5 | 1 | **M** | Royal court applause and admiring cheers in a stone hall, delighted crowd, no music |
| `S_Dance_Result_Mid` | 40–80 % | EL-SFX | 4 | 1 | S | Polite light applause from a royal court, a few murmurs, no music |
| `S_Dance_Result_Bad` | < 40 %: +10 Suspicion | EL-SFX | 4 | 1 | S | Awkward silence in a court, uneasy murmurs, a cough, two or three slow claps, no music |
| `S_Dance_Pause` | Pause during the dance (music and notes stop) | EL-SFX | 0.6 | 1 | S | Short tape-stop like falling shimmer, soft, no music, no voice |
| `S_Dance_Duet_Cue` | Ch 5 duet: Zafir's lane or turn starts (*proposed*) | EL-SFX | 0.5 | 2 | C | Single plucked oud note with a soft shimmer, warm, no voice |

---

## 13. Celestial UI sounds (group UI, 2D, unscaled time)

Every sound here plays in **unscaled time** like the animations, so it also works while the game is paused. `design.md` rule: **every interaction = motion + sound**.

### 13.1 Celestial notice (top-right toast, `CelestialNoticeView` / `ToastView`)

| Clip | Moment in the kit | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Notice_In` | Plate glides in from the right (0.3 s) | EL-SFX | 0.8 | S | Soft silky whoosh from right to left with a faint golden shimmer, short, no music, no voice |
| `S_Notice_Badge` | The diamond badge pops with a sparkle (1.1 s) and 30 star sparks (1.3 s) | EL-SFX | 1 | S | Tiny crystal pop followed by a burst of delicate glittering sparkles, no music, no voice |
| `S_Notice_Dissolve` | Dissolves into gold and rose dust (3.8 s) | EL-SFX | 1 | S | Soft golden dust dissolving, granular sand-like sparkle fading away, no music, no voice |

The kind's sound plays on the badge pop: `S_Clue_New` (NEW CLUE), `S_Question_New` (NEW QUESTION), `S_Secret_Overheard` (SECRET OVERHEARD), `S_Bell_Nightfall` already plays for NIGHT FALLS, `S_Favor_King` (FAVOR OF THE KING), `S_Stinger_Caught` (CAUGHT). Narration and hints use only the three sounds above.

### 13.2 Goal line (`GoalLineView`, top left)

| Clip | When | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Goal_Announce` | A new goal is announced: the rule draws and the text rises | EL-SFX | 1.5 | S | A thin golden line drawn with a soft shimmering sweep, then a gentle rising glass tone, no music, no voice |

### 13.3 Pause menu: crescent and astrolabe (`PauseMenu`, `CrescentMenuItem`, `AstrolabeView`)

| Clip | When | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_UI_Pause_Open` | Esc: the scene dims, the crescent slides in from the right | EL-SFX | 1 | S | Deep soft swell as everything goes quiet, a golden crescent sliding in with a silky whoosh and shimmer, no music, no voice |
| `S_UI_Pause_Close` | Resume | EL-SFX | 0.8 | S | Reverse silky whoosh outward, shimmer fading, sound returning, no music, no voice |
| `S_UI_Crescent_Hover` | Hover or focus: the gem lights, the sparkle turns 90° (0.4 s) | EL-SFX | 0.4 | **M** | Tiny delicate crystal glint with a soft shimmer, very short and quiet, no music, no voice |
| `S_UI_Crescent_Hover_Danger` | Hover a danger item (Restart, Quit) in Rose Dawn | EL-SFX | 0.4 | C | Tiny low glass glint with a slightly darker tone, very short, no music, no voice |
| `S_UI_Page` | Settings, Restart or Quit page opens inside the crescent; Esc back one page | EL-SFX | 0.6 | S | Soft parchment page turning with a light golden shimmer, short, no music, no voice |
| `S_UI_Astrolabe_Needle` | The needle swings to tonight (1.2 s) | EL-SFX | 1.3 | S | Brass astrolabe needle swinging and settling with a soft metallic tick and a golden shimmer, no music, no voice |
| `S_UI_Astrolabe_Rings` | Glyph ring and word ring turning slowly while paused (loop, very low) | EL-SFX (Loop) | 8 | C | Very slow turning brass rings, faint soft mechanical whir and tiny ticks, distant shimmer, seamless loop, no music, no voice |

### 13.4 Palace map (`PalaceMapView`, key M)

| Clip | When | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_UI_Map_Open` | M: the chart opens | EL-SFX | 1 | S | Old parchment map unrolled quickly, paper crackle and a soft sand trickle, a golden shimmer, no music, no voice |
| `S_UI_Map_Close` | M or Esc: it closes | EL-SFX | 0.8 | S | Parchment map rolled up, paper rustle, soft thud, no music, no voice |
| `S_UI_Map_Pin_Hover` | Hover an open pin (gold) | EL-SFX | 0.3 | C | Tiny bright golden tick with shimmer, very short, no music, no voice |
| `S_UI_Map_Pin_Sealed` | Hover a sealed pin (grey): the parchment shows why | EL-SFX | 0.5 | C | Muted dull wax tap with a small parchment flick, very short, no music, no voice |
| `S_UI_Map_YouAreHere` | The "you are here" pin glows when the map opens | EL-SFX | 1 | C | Soft warm ember glow sound, gentle rising shimmer, no music, no voice |

### 13.5 Rumor Journal book (`RumorJournalView`, `JournalBookView`, key Tab)

| Clip | When | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_UI_Journal_Open` | Tab: the leather book opens | EL-SFX | 1.2 | S | Heavy leather-bound book opening, spine creak, pages fanning, a soft golden shimmer, no music, no voice |
| `S_UI_Journal_Close` | Tab: the book closes | EL-SFX | 1 | S | Heavy leather book closing with a soft thump, no music, no voice |
| `S_UI_Journal_Tab` | A / D: the filter tab changes (ruby pill) | EL-SFX | 0.4 | C | Small soft leather tab click with a faint shimmer, very short, no music, no voice |
| `S_UI_Journal_Scroll` | W / S: scroll the clues | EL-SFX | 0.3 | C | Very soft paper slide, tiny, no music, no voice |
| `S_UI_Journal_Letter` | Relic viewer: turn to the next torn parchment letter | EL-SFX | 0.6 | S | Old torn parchment letter turned over, crisp paper rustle, no music, no voice |
| `S_UI_Journal_Ribbon` | The ribbon drops in (*proposed*) | EL-SFX | 0.5 | C | Silk ribbon dropping and swishing, soft, no music, no voice |
| `S_UI_Journal_NewSeal` | A NEW clue is shown for the first time (its wax seal) | EL-SFX | 0.8 | C | Warm wax seal pressed onto parchment, soft squish and thud, a tiny shimmer, no music, no voice |

### 13.6 Chapter Reveal pieces (`ChapterRevealView`, 7.0 s; use these **or** `S_Stinger_ChapterReveal`)

Play each at its time on the kit's timeline (from code or a Timeline).

| Clip | At | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Reveal_Horizon` | 0.2 s: the horizon line draws out | EL-SFX | 1 | C | Thin bright line drawn across the sky, soft rising shimmer sweep, no music, no voice |
| `S_Reveal_Orbits` | 0.5 s: the orbit rings turn in | EL-SFX | 1 | C | Brass rings rotating into place, soft metallic whoosh and click, no music, no voice |
| `S_Reveal_Stars` | 0.9 s: the neighbouring chapters' stars pop | EL-SFX | 0.8 | C | Three tiny crystal star pops in a row, sparkling, no music, no voice |
| `S_Reveal_Medallion` | 1.3 s: the medallion swells and bursts | EL-SFX | 1.5 | C | Golden swell bursting into a bright gong bloom and sparkles, in D, no voice |
| `S_Reveal_Ink` | 2.0 s: the great C is inked in; 2.3 s "hapter" writes with a gold sweep | EL-SFX | 1.5 | C | Calligraphy brush stroke on parchment, wet ink swish, followed by a quick golden sweep, no music, no voice |
| `S_Reveal_Title` | 3.3 s: the chapter name rises | EL-SFX | 1.5 | C | Low frame drum hit with a warm brass swell and soft sand wind, no voice |

### 13.7 Night Survived pieces (`NightSurvivedView`; use these **or** `S_Stinger_NightSurvived`)

| Clip | At | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_Night_Dim` | 0 s: the game dims (0.9 s) | EL-SFX | 1 | C | Soft downward whoosh as the world goes quiet, muffled, no music, no voice |
| `S_Night_Crest` | 0.5 s: the watching-sun crest unfurls | EL-SFX | 1 | C | Golden sun crest unfurling, fan-like shimmering swish, no music, no voice |
| `S_Night_BarFill` | 1.7–3.0 s: the bar fills to the accuracy, sparks at its head (loop while filling) | EL-SFX (Loop) | 1.5 | C | Rising sparkling fizz like a fuse of golden sparks, seamless loop, no music, no voice |
| `S_Night_Brush` | 3.0 s: the gold brush stroke is painted | EL-SFX | 1 | C | Broad calligraphy brush stroke with a golden shimmer tail, no music, no voice |
| `S_Night_Seal` | 3.5 s: the seal stamps down with a shake and a gold burst | EL-SFX | 1.5 | S | Heavy wax seal stamped down hard, deep thud with a golden sparkle burst, no music, no voice |
| `S_Night_Glow` | From 4.3 s: the seal glows and waits for a key | EL-SFX (Loop) | 4 | C | Soft warm glowing hum with faint shimmer, seamless loop, no music, no voice |

### 13.8 Title, prompts and HUD

| Clip | When | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `S_UI_Title_Rise` | The title menu row rises in (0.7 s) | EL-SFX | 1 | C | Soft rising sand-and-shimmer whoosh, gentle, no music, no voice |
| `S_UI_NewGame` | New Game: fire whoosh into the Prologue | EL-SFX | 2 | C | Fire igniting with a big warm whoosh and embers, then fading, no music, no voice |
| `S_UI_Interact_Prompt` | The "E" keycap pops in (Ember ease) with a sparkle on the key | EL-SFX | 0.4 | C | Tiny soft pop with a delicate golden sparkle, very quiet, no music, no voice |
| `S_UI_KeyHint_Click` | Click a HUD key hint (Tab, M) | EL-SFX | 0.3 | C | Small soft stone button click, very short, no music, no voice |

---

## 14. Core UI sounds (group UI, 2D)

Tokens from `design.md` section 5 (they are MISSING there; these rows fill them).

| Token → clip | When | Tool | Sec | Prio | Prompt |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `SND_UI_Hover` → `S_UI_Hover` | Focus moves to a button (non-crescent menus, Title) | EL-SFX | 0.2 | **M** | Very short soft tick, a tiny brass bell touch with faint shimmer, quiet, no music, no voice |
| `SND_UI_Confirm` → `S_UI_Confirm` | Select | EL-SFX | 0.5 | **M** | Short clear brass finger cymbal strike with a golden shimmer tail, pleasant, in D, no music, no voice |
| `SND_UI_Back` → `S_UI_Back` | Cancel / back | EL-SFX | 0.4 | **M** | Short soft lower brass tap with a gentle downward shimmer, no music, no voice |
| `SND_UI_Locked` → `S_UI_Locked` | Press on a disabled button (Ash grey items, Continue with no save) | EL-SFX | 0.3 | S | Muted dull wooden thud, short, no music, no voice |
| `S_UI_Typing` | Player types in the conversation box (random pitch, quiet) | EL-SFX | 0.15 | S | Single soft quill pen tap on parchment, tiny, no music, no voice; variations: 4 |
| `S_UI_Send` | Send a line or pick a suggested reply (1, 2 or 3) | EL-SFX | 0.6 | S | Quick paper whoosh with a soft golden shimmer, no music, no voice |
| `S_UI_ReplyWord` | The reply appears word by word (`StreamingReplyReader`); very quiet, can be turned off | EL-SFX | 0.1 | C | Extremely tiny soft tick like a grain of sand on glass, no music, no voice; variations: 3 |
| `S_UI_Thinking_Loop` | Waiting for the first words of the reply (up to 4 s) (*new*) | EL-SFX (Loop) | 2 | C | Very soft slow sand trickle with a faint breathing shimmer, seamless loop, no music, no voice |
| `S_UI_Conversation_Open` | The conversation screen opens | EL-SFX | 0.8 | S | Soft silk curtain swish opening with a low warm drum touch, no music, no voice |
| `S_UI_Conversation_Close` | Leave / Close: the conversation ends | EL-SFX | 0.8 | S | Soft silk curtain swish closing, no music, no voice |
| `S_UI_Slider` | Volume slider moves (plays on its own group so the player hears the level) | EL-SFX | 0.15 | C | Tiny soft glass tick, very short, no music, no voice |
| `S_UI_Toggle` | AI mode or another setting toggled (Settings page) (*new*) | EL-SFX | 0.3 | C | Small soft metal latch click with a tiny shimmer, no music, no voice |
| `S_UI_Error_Offline` | The online model fails and the game falls back to offline mode (if shown) | EL-SFX | 0.8 | C | Soft neutral low glass tone, calm, not alarming, no music, no voice |
| `S_UI_Quit_Confirm` | Quit to Title / Quit game confirmed (before the Astrolabe Iris) (*new*) | EL-SFX | 0.8 | C | Soft low gong touch with sand fading, calm, no music, no voice |

---

## 15. Cutscenes (Timelines, `SO_Cutscenes`)

Most cutscene sound is built from the clips above. This table lists what each one needs; new clips have prompts.

| Cutscene | What plays | New clip | Tool | Sec | Prio | Prompt (new clip only) |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| Prologue "Ash" (2D) | `S_Music_Prologue`, `S_Amb_Prologue_Fire`, `S_Amb_Prologue_Gate` | `S_UI_Text_Advance` (Space advances the text) | EL-SFX | 0.4 | S | Soft parchment flick with a tiny ember crackle, short, no music, no voice |
| The spark (Ch 1): Zafir brushes past | `S_Step_Zafir`, `S_Cloth_Silk` | `S_Brush_Past` | EL-SFX | 1.5 | C | Someone brushes past close by, silk sleeves swish, a faint hidden metal clink of a blade, no music, no voice |
| Knife at Zafir's throat (Ch 4) | `S_Knife_Draw`, `S_Music_Romance` stops | `S_Tension_Hold` | EL-SFX | 4 | C | Held breath silence, a thin high string tone and low heartbeat, tense, no voice |
| Rooftop (Ch 5) | `S_Amb_Rooftop`, `S_Music_Romance` | — | | | | |
| The trap and the death (Ch 6) | `S_Music_Vashir`, `S_Knife_Draw`, `S_Blade_Hit`, `S_Body_Fall`, `S_Music_Death` | `S_Death_Silence` | EL-SFX | 5 | S | Sudden muffled silence as hearing fades, a long ringing tone, distant wind, heartbeat slowing to stop, no music, no voice |
| Chapter 7 start: the spirit wakes | `S_Music_GhostPalace`, `S_Amb_Ch7_Ghost` | `S_Spirit_Wake` | EL-SFX | 4 | S | Ethereal awakening, a reversed swell, breath of wind, ash rising, soft glass shimmer, ghostly, no voice |
| The last ember, red → gold (Ch 7) | `S_Ember_Pickup`, `S_Fire_RedToGold`, `S_Music_Finale` starts | — | | | | |
| Epilogue "The Long Flame" (2D) | `S_Music_Finale`, `S_Crowd_Festival`, `S_Amb_Epilogue_Court`, `S_Phoenix_Rise`, `S_Vashir_Burns`, `S_Sun_Returns` | `S_Final_Line` (under "Careful, Little Ember.") | EL-SFX | 4 | C | A single soft warm ember crackle and a quiet golden bell, intimate, in D, no voice |
| Credits | `S_Music_Credits` | — | | | | |

---

## 16. Per-chapter checklist

| Chapter | Day | Night | Key scene / special |
| :-- | :-- | :-- | :-- |
| Title | `S_Motion_Opening`, `S_Music_Menu`, `S_UI_Hover` / `Confirm` / `Back`, `S_Motion_Loading_Loop` / `Burst` | — | `S_UI_NewGame` |
| Prologue (2D) | `S_Music_Prologue`, `S_Amb_Prologue_Fire`, `S_Amb_Prologue_Gate`, `S_UI_Text_Advance` | — | — |
| 1 The Garden of Dusk (full moon, 30 nights) | `S_Music_PalaceDay`, `S_Amb_Garden_Day`, `S_Amb_DesertWind_Far`, fountain, guard steps, `S_Eavesdrop_Whisper` (lattice), `S_Brush_Past`, `S_Question_New` | `S_Motion_Eclipse`, `S_Bell_Nightfall`, `S_Music_PalaceNight`, `S_Dance_Night1`, dance hits, applause, `S_Stinger_NightSurvived` | `S_Music_Stealth` (tail Zafir), `S_Knife_Steal`, `S_Music_Romance` |
| 2 The Practice Room (waning half, 22 nights) | `S_Amb_Ch2_Search`, `S_Knife_Hide`, `S_Knife_Check`, chest and tile, extra guard steps | `S_Dance_Night2` | `S_Music_Romance` (first rehearsal), `S_Knife_Return`, `S_Voice_Zafir_Hum` |
| 3 The Private Dance (dark moon, 15 nights) | Throne Hall court murmur, `S_Music_Vashir` (audience), `S_Bell_Dusk`, `S_Zafir_Save`, `S_Restricted_Enter` | `S_Dance_Night3` (King's Chamber candles, `S_Candle_Pinch`) | `S_Music_Romance` (fountain) |
| 4 The King's Favor (waxing half, 8 nights) | `S_Music_PalaceDay_Ch4`, `S_Amb_Ch4_Banners`, `S_Anklet_Jewel`, `S_Gate_Rattle`, `S_Favor_King` | `S_Bell_Midnight`, `S_Dance_Night4`, `S_Music_Stealth` | `S_Knife_Draw`, `S_Tension_Hold` |
| 5 Rooftop of Smoke (almost full, 3 nights) | `S_Amb_Ch5_Blossom`, servant steps, `S_Servant_Lost`, doubled guards, nobles' murmur | `S_Dance_Night5` (duet, `S_Dance_Duet_Cue`) | `S_Music_Romance` on the rooftop, `S_Amb_Rooftop`, the Tamra cord returned (`S_Anklet_Jingle` again) |
| 6 The Trap (the eve) | `S_Amb_Ch6_FestivalEve`, `S_Amb_Ch6_EmptyHall`, `S_Music_Tension` | `S_Dance_Night6` | `S_Music_Vashir`, `S_Knife_Draw`, `S_Blade_Hit`, `S_Body_Fall`, `S_Death_Silence`, `S_Music_Death` |
| 7 The Pyre (festival night) | — | `S_Spirit_Wake`, `S_Music_GhostPalace`, `S_Amb_Ch7_Ghost`, `S_Amb_Ch7_Festival_Far`, `S_Step_Spirit`, `S_Ember_Idle` | `S_Ember_Pickup` ×6, `S_Ember_Memory`, `S_Zafir_Confession_Bed`, `S_Fire_RedToGold` |
| Epilogue (2D) | `S_Music_Finale`, `S_Crowd_Festival` | — | `S_Phoenix_Rise`, `S_Vashir_Burns`, `S_Amb_Epilogue_Court`, `S_Sun_Returns`, `S_Final_Line` |
| Credits | `S_Music_Credits` | — | — |
| Every chapter | `S_Motion_EmberBurn` + `S_Stinger_ChapterReveal` at the start, `S_Stinger_ChapterEnd`, `S_Clue_New`, `S_Notice_*`, `S_Goal_Announce`, `S_Stinger_Caught`, journal, map and pause sounds | | |

---

## 17. After generating: edit, loop, import, license

**Edit** (Audacity, free):
1. Trim the silence at the start: one-shots must start at once.
2. Fade the end out over 20–50 ms, so nothing clicks.
3. **Loops:**
   - cut to the exact length in the Sec column (whole bars for music);
   - if the seam clicks, use a crossfade: copy the first 0.5 s, mix it over the end with a fade, then delete the first 0.5 s;
   - listen to it looping (Shift + Space in Audacity) for at least 3 rounds.
4. **Level:** Effect → Loudness Normalization with the targets in 1.4 (music −16 LUFS, beds −24 LUFS), or Normalize peaks to −6 dB for one-shots.
5. **Variations:** export each take as `_01`, `_02`… (e.g. `S_Step_Sahra_Stone_Walk_01.wav`).
6. **Dance songs:** cut the start exactly on beat 1, then check the BPM by tapping along (or with Audacity's beat finder). Write the final BPM in the `SO_DanceCharts` row.

**Import into Unity** (`technical_design.md` 9):

| Kind | Format | Load type | Other |
| :-- | :-- | :-- | :-- |
| Short SFX and UI (< 3 s) | WAV | Decompress On Load | Force To Mono for 3D sounds |
| Mid SFX and short loops | WAV or Vorbis (quality 70) | Compressed In Memory | — |
| Music, dance songs, long beds | Vorbis (quality 70) | Streaming | Dance songs: **Preload Audio Data** on, so `PlayScheduled` starts exactly |

- Folders: `Assets/_Project/Audio/Music`, `Assets/_Project/Audio/SFX` (sub-folders `Amb`, `UI`, `Foley`, `Stinger`, *proposed*).
- Audio is in Git LFS: run `git lfs lock` on a file before you change it.

**License row** (`Docs/Production/Licenses.md`, one per file):

`| S_Bell_Nightfall | ElevenLabs Sound Effects (AI) | Tuana Tuna, generated 06.12.2026 | elevenlabs.io, <plan name> | <terms of that plan> |`

**Prompt log:** write the prompts that made the final files into the prompt log as one row per day (see `Docs/Production/PromptLog.md`).

---

## 18. Counts

- **Total clips in this list:** about 225 (with the Chapter Reveal and Night Survived pieces counted one by one; variations not counted).
- **Must (M), 26 clips, the first batch:**
  - **Music:** `S_Music_Menu`, `S_Music_PalaceDay`, `S_Dance_Night1`.
  - **Transitions and stingers:** `S_Motion_Eclipse`, `S_Motion_EmberBurn`, `S_Stinger_ChapterReveal`, `S_Stinger_Caught`.
  - **Ambience:** `S_Amb_DesertWind_Far`, `S_Amb_Garden_Night`, `S_Amb_ThroneHall_Court`, `S_Crowd_Murmur_Court`.
  - **World:** `S_Fountain_Loop`, `S_Fire_Brazier`.
  - **Movement:** `S_Step_Sahra_Stone_Walk`, `S_Step_Sahra_Stone_Run`, `S_Step_Guard_Stone`.
  - **Stealth:** `S_Suspicion_Rise`.
  - **Story:** `S_Bell_Nightfall`, `S_Clue_New`.
  - **Dance:** `S_Dance_Hit_Perfect`, `S_Dance_Miss`, `S_Dance_Result_Good`.
  - **UI:** `S_UI_Crescent_Hover`, `S_UI_Hover`, `S_UI_Confirm`, `S_UI_Back`.
  - (26 clips, counting the step and hit variations as one clip each; about 45 files with their variations.)
- **Should (S) and Could (C):** the rest, in Phase 19 if there is time. Suggested order:
  1. the other S music (romance, Vashir, tension, ghost, finale);
  2. dance songs 2–6;
  3. the Celestial UI sounds;
  4. the rest of the foley and the voices;
  5. the C rows.
- **Fallback (free libraries)** if a tool can't make a sound well: Freesound.org (filter CC0 / CC-BY), Sonniss GDC bundles, Kenney audio (CC0), Pixabay sounds. Every file goes into `Docs/Production/Licenses.md` the same way.
