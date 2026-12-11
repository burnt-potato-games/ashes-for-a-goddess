# ElevenLabs prompts: remade footsteps, murmurs, music and dance songs (11.12.2026)

Merve remakes these four groups in ElevenLabs. The game already looks for them: **any file under
`Assets/_Project/Audio/Resources/Merve/` (any subfolder) replaces the old sound of the same name.**
Nothing else has to change in code. Suggested subfolders: `Merve/Steps/`, `Merve/Voices/`, `Merve/Music/`, `Merve/Dance/`.

## How to export and name

- Download as WAV if your plan allows (MP3 also works in Unity). Keep the exact file names below; the numbers
  `_01`, `_02` ... are the takes the game picks between.
- Steps and voices: **ElevenLabs Sound Effects** (Text to Sound). Music and dance songs: **ElevenLabs Music**.
- Cut silence at the start of every step and murmur (the sound must begin at 0 ms), or tell me and I trim them.
- After you drop files in, click into Unity once, then send me a message: I set the import settings, check the
  loudness and beat, and make the music loop seamlessly.

The shared sound of the game ("Sama'zar"): a desert palace at the edge of the sands, warm stone, silk and brass,
candle and fire light, a quiet celestial magic. Dark and warm, never cartoony.

---

## 1. Footsteps (Sound Effects)

Settings: duration **0.5 s** (the shortest), prompt influence **high (about 0.7)**. Make each prompt 6 times and keep
the 6 best takes (4 for the anklets). One single step per file, no echo, no music, no room noise.

| File names | Prompt |
|---|---|
| `S_Step_Sahra_Stone_Walk_01` … `_06` | A single soft footstep of a light young woman in thin leather slippers on smooth polished marble, close, dry, no reverb, one step only |
| `S_Step_Sahra_Stone_Run_01` … `_06` | A single quick running footstep of a light young woman in thin leather slippers on polished marble, firmer heel strike, close, dry, one step only |
| `S_Step_Sahra_Sand_Walk_01` … `_06` | A single soft footstep in dry desert sand, a light young woman in slippers, gentle crunch and sand shift, close, dry, one step only |
| `S_Step_Sahra_Sand_Run_01` … `_06` | A single quick running footstep in dry desert sand, light young woman, sand spraying a little, close, dry, one step only |
| `S_Step_Sahra_Carpet_Walk_01` … `_06` | A single very soft muffled footstep on a thick wool Persian rug, light young woman in slippers, a soft thump with no click, close, dry, one step only |
| `S_Step_Sahra_Carpet_Run_01` … `_06` | A single quick muffled running footstep on a thick wool rug, soft thud, no click, close, dry, one step only |
| `S_Step_Sahra_Stairs_01` … `_06` | A single footstep of a light young woman in slippers stepping up onto a stone stair, soft scuff and tap, close, dry, one step only |
| `S_Step_Guard_Stone_01` … `_06` | A single heavy footstep of an armoured palace guard in leather boots on stone, faint chain mail jingle, close, dry, one step only |
| `S_Step_Guard_Sand_01` … `_06` | A single heavy boot footstep of an armoured guard in desert sand, deep crunch, faint mail jingle, close, dry, one step only |
| `S_Step_Male_Stone_01` … `_06` | A single calm footstep of a man in soft leather shoes on a stone palace floor, close, dry, one step only |
| `S_Step_Female_Stone_01` … `_06` | A single light footstep of a woman in soft slippers on a stone palace floor, close, dry, one step only |
| `S_Anklet_Jingle_01` … `_04` | A tiny delicate jingle of small brass bells on a dancer's anklet as she takes one step, very short, soft, close, dry |

How the game uses them: one file per foot contact, chosen by the floor under that foot. Carpets get their own
steps once these exist; Terrain is sand.

---

## 2. Murmurs (Sound Effects)

The game gives every person one voice and keeps it for good: the named cast their own file, everyone else one of four
generic voices (by their name). Settings: duration **3 s**, prompt influence **about 0.6**. Make 3 takes of each
and keep them only if all three sound like **the same person**.

Base prompt (fill in the person): *"Wordless murmured speech of [person], soft indistinct talking with no real words,
like a quiet voice heard through a curtain, natural rhythm of a sentence, close, dry, no music."*

| File names | The person |
|---|---|
| `S_Voice_Zafir_01` … `_03` | a young man around 25, warm and slightly teasing voice, medium pitch |
| `S_Voice_Vashir_01` … `_03` | an older king around 55, deep, slow and commanding voice |
| `S_Voice_Idris_01` … `_03` | a middle-aged man, low, measured and careful voice |
| `S_Voice_Omar_01` … `_03` | a gruff older man, deep rough voice |
| `S_Voice_Ilyas_01` … `_03` | a young man, quick and light voice |
| `S_Voice_Tariq_01` … `_03` | a man in his thirties, firm, clipped voice |
| `S_Voice_Nura_01` … `_03` | a young woman, warm and gentle voice |
| `S_Voice_Aisha_01` … `_03` | a young woman, bright and quick voice |
| `S_Voice_MaleGeneric_A_01` … `_03` | an ordinary man, mid-low voice |
| `S_Voice_MaleGeneric_B_01` … `_03` | an ordinary man, higher lighter voice |
| `S_Voice_FemaleGeneric_A_01` … `_03` | an ordinary woman, mid voice |
| `S_Voice_FemaleGeneric_B_01` … `_03` | an ordinary woman, higher brighter voice |

(Sahra herself does not murmur: she is the player.)

---

## 3. Background music (ElevenLabs Music)

Shared style line for every track (paste it at the end of each prompt): *"Instrumental only, no vocals. Middle
Eastern palace score: oud, qanun, ney flute, frame drum and soft strings, warm and dark, intimate, cinematic but quiet
enough to sit under dialogue. Steady tempo, no fade in and no fade out, it should end mid-phrase at full level so it
can loop."*

Length **64 s** each (I cut them into seamless loops).

| File name | Where it plays | Prompt (plus the style line) |
|---|---|---|
| `S_Music_Menu` | Title screen | A slow, mysterious and inviting theme, solo oud over a soft drone, distant ney, 80 BPM, D minor (Hijaz feel) |
| `S_Music_PalaceDay` | Palace by day | Light and elegant courtly music, plucked oud and qanun, gentle frame drum, 96 BPM, A minor |
| `S_Music_PalaceDay_Ch4` | Palace by day, Chapter 4 | The same courtly palace mood but uneasy, a hidden tension under the elegance, 92 BPM, A minor |
| `S_Music_PalaceNight` | Palace by night | Quiet nocturne, slow ney melody over soft low strings and a faint pulse, starry and lonely, 70 BPM, D minor |
| `S_Music_Stealth` | Suspected, watched or in a forbidden room | Tense sneaking music, muted plucked strings, low heartbeat drum, sparse and careful, 100 BPM, E Phrygian |
| `S_Music_Journal` | Journal open | Thoughtful and calm, soft qanun arpeggios, like reading old letters by candlelight, 72 BPM, F minor |
| `S_Music_Vashir` | Talking to King Vashir | Regal and menacing, deep drones, slow heavy frame drum, low brass-like strings, 66 BPM, C minor |
| `S_Music_GhostPalace` | Chapter 7, the ghost palace | Haunting and hollow, distant reversed oud, airy choir-like pads without words, slow, almost still, 60 BPM, B minor |

---

## 4. Dance songs (ElevenLabs Music)

The game builds the dance notes on these exact tempos, so **the BPM must be right and the music must start on beat 1
with no intro silence**. Length = the night's dance + 4 s.

Shared style line: *"Instrumental belly dance music for a royal court, darbuka and riq leading, oud and qanun melody,
clear strong downbeats, no vocals, starts immediately on the first beat with no intro, ends with a clear final hit."*

| File name | BPM | Length | Prompt (plus the style line) |
|---|---|---|---|
| `S_Dance_Night1` | 90 | 34 s | A gentle first dance, simple maqsum rhythm, graceful and slow |
| `S_Dance_Night2` | 96 | 37 s | A playful dance, light baladi rhythm, teasing melody |
| `S_Dance_Night3` | 100 | 40 s | A proud dance, steady maqsum, fuller percussion |
| `S_Dance_Night4` | 108 | 43 s | A fiery dance, faster saidi rhythm, urgent oud |
| `S_Dance_Night5` | 116 | 46 s | A dramatic dance, driving rhythm with drum fills, rising tension |
| `S_Dance_Night6` | 124 | 49 s | The last and most intense dance, fast ayoub rhythm, thrilling and dark |

---

## Optional

- `S_Caught` (Sound Effects, 4 s): *"A dark, serious cinematic hit for being caught: a deep low drum boom with a
  tense rising string swell, then silence. No comedy, no whoosh."* Until it exists the game uses the "death
  silence" swell.
