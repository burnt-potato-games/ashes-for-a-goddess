# Polish list (Merve, 14.12.2026; final build Sat 19.12.2026)

Branch `feature/merve-polish`. ✅ = in the code and checked as written; 🔄 = being worked on; ⬜ = open. "Play" = Merve still has to see or hear it.

## A. Bugs
- ✅ A1 King's Chamber: the door sound plays but the door does not open; Sahra must not get in before she is allowed.
- ✅ A2 Hiding next to the throne and hearing the soldiers gives no clue.
- ✅ A3 The practice room talk after the dance gets stuck (Chapter 2, also Chapter 5); the LLM is too slow overall; is there a better free model?
- ✅ A4 Vashir's voice is too quiet.
- ✅ A5 The same voice line twice in a row (x.1 and x.2 are one line in two tones): go on to another number each time.
- ✅ A6 At night near the dance area NPCs do not look at Sahra while they talk.
- ✅ A7 Chapter 4, the silks: Nura faces Sahra; Aisha is next to Nura in the dancers' room.
- ✅ A8 Chapter 5: two soldiers watch the whole time, no way out.
- ✅ A9 Leaving an LLM talk: the goodbye line has no voice.
- ✅ A10 The dance in the King's Chamber: only Vashir reacts, no crowd.

## B. Sound and UI
- ✅ B1 Main menu: after the moons, when the sun comes, the piano effect is silent. (Play: a new piano sunrise `S_Sun_Rise` at frame 106.)
- ✅ B2 Sound effects in the cutscenes at the important moments (the title drop). (Play: 5 cues in the Prologue, 7 in each Epilogue, new `S_Title_Drop` and `S_Gate_Light`.)
- ✅ B3 Music: outside, palace by day, and the Crimson Zenith each their own. (Play: oud outside by day, dark desert by night, "Sacred Ember" in the Crimson Zenith.)
- ✅ B4 Dance music always playing in the dancers' room. (Play: your six dance songs in turn, from the room's middle.)
- ✅ B5 The suspicion music goes back to the normal music more smoothly. (Play: held 8 s, then a 6 s fade.)
- ✅ B6 Paper sounds for A and D in the clue journal.
- ✅ B7 Interact prompts bigger; "Hide The Knife" without the part in brackets; an accent on the Dance prompt. (1.5 times, keeps its size further away; "Dance" and "Rise Again" larger and gold.)
- ✅ B8 Settings: a Graphics tab and an Audio tab (music, sound effects, voices). (Tabs Audio, Graphics, AI; Graphics has the quality level and a brightness slider for the dark nights.)
- ✅ Extra (Merve 14.12, 23:10): the King's Chamber door still shut on the Chapter 3 night. It opened in every test here; it now opens on every Chapter 3 and 6 night whatever the room's state, from 5 m, and never shuts Sahra in. Play: please try again.

## C. Content
- ✅ C1 Sahra's legs clip through the king's silk dress (like the Last Ember gown). (The King's Favor hides the legs down to the ankles now: its skirt is narrower than the gown's, so only 8 % of the shin stays, against 40 % under the gown. Menu "Ashes > Characters > Gift Dress: Hide The Legs Again" cuts them again. Play: walk and run in the gift dress.)
- ✅ C2 Chapter 4: follow Zafir out of the palace to the temple of the last spring, where he talks to another NPC. (He walks through the City Gate down to your MAP marker "TEMPLE OF THE LAST SPRING", 237 m, about two minutes; the king's rider waits there, they exchange two lines, then Sahra goes back to Zafir's room as before. Play: follow him from more than 9 m back.)
- ➖ C3 Chapter 6: the servants' passage clue moves into the passage (Merve does this herself).
- ✅ C4 The Crimson Zenith is not sealed: doors at the entrance? (Two tall doors where the stair corridor goes under the cliff: open by day for the court's prayers, shut at night, open all through Chapter 7. They never shut while Sahra is inside. The map pin says the same. Play: look at them by day and night.)
- ✅ C5 Chapter 7: new soul embers; no teleport to the palace gates after the sixth; goal "Go to the Crimson Zenith. Your body lies in the temple's fire."; [E] "Rise Again" at the flame; the sky and the level light up before the Epilogue. (The embers glow hot orange, float, breathe and shed rising sparks. After the sixth there is no jump; the goal sends her to the Crimson Zenith; [E] "Rise Again" at the great fire bowl; the night lifts into day in 6 s with the phoenix and sunrise sounds, then the Epilogue. Play: the whole of Chapter 7.)
- ✅ C6 A more emotional, less exciting Epilogue track. (Romance ending: "Desert Vow"; comrade ending: the credits theme. Play: both endings.)

## D. Left from the first polish batch
- ✅ D1 Benches: Sahra and NPCs can sit (temples and palace). (All 52 benches of the level get [E] "Sit": Sahra sits on the side she stands on and gets up with E or by walking. Two nobles sit on the Throne Hall's couches, two on the Crimson Zenith's benches, facing the fire. Play: sit on a couch and a stone bench.)
- ✅ D2 Clues from random NPCs. (By day every third servant, villager, noble or pilgrim ends the talk with gossip: a missing overheard clue of the chapter goes into the journal; when none is left, they name a cast member who still knows something. Only once the chapter's clue hunt has begun (Merve 15.12). Play: talk to a few servants after Nura's talk.)
- ✅ D3 Fog for far things that pop in. (A soft haze in the day's or night's fog colour: clear up close, three quarters seen at 100 m, nearly gone at 300 m. Play: look out from the gate and the Zenith.)
- ✅ D4 Candle flames dimmer by day. (By day candle flames glow at 18 %, at night in full; open fires keep their glow. Play: look at a candelabra by day.)

Done in the first batch: NPC pitches, three floors for steps, new running steps, crowd after the dance, Opening glitch and bells, lamps off by day.

## E. Merve, 15.12.2026, 20:45
- ✅ E1 Music: not the old pack's tracks; Merve's BGM where it fits and was not used yet: outside "Sands of the Dying Sun", the Temple of the Last Spring and the Crimson Zenith "Sacred Ember". The palace stays as it was.
- ✅ E2 No clues from random NPCs before the mission starts (see D2).
- ✅ E3 The dancers' room music is gone (the palace music plays there again).
- ✅ E4 Journal: A and D play the journal's own page sound again, not the pause menu's paper (the opening sound itself is Tuana's, unchanged since 11.12). Play: tell me if you meant another sound.
- ✅ E5 Talking to Zafir while he walks ("brushes you off"): no camera shot on him any more; Sahra turns to him, a silk swish plays and the line shows.
- ✅ E6 Throne Hall busier: four pairs of nobles talk on the open floor between the dance platform and the arch, by day and before the night's dance; two more sit on its couches; six nobles stroll the courtyard, the fountain, the garden and the entrance by day. All have an [E] talk.

## F. Merve, 15.12.2026, 22:24 (after playing)
- ✅ F1 Benches had no [E] and nobody sat in the temple: when the game came from the title menu, a rebuild of the people in the same frame stopped the palace setup before it made the benches (and the Crimson Zenith doors, the door to Vashir's room and the NavMesh link to the Dancers' Quarters). The setup now runs on its own. Sahra also looked at only 32 colliders around her, too few among the Zenith's pews: now 128. Six nobles sit on the Zenith's pews, two on the Throne Hall's couches. Play: from the title menu, walk to a bench and press E; look at the Zenith's pews.
- ✅ F2 Fire crackle: every brazier and fire bowl has its own crackling loop (up to 48, low priority, heard within 12 m); the big brazier at the end of the Crimson Zenith's aisle roars under its crackle down the whole aisle (34 m). The water lilies no longer count as water, so the fountains get their loops again. Play: walk up the Zenith's aisle.
- ✅ F3 Music: the Temple of the Last Spring plays the desert theme ("Sands of the Dying Sun"); only the Crimson Zenith has "Sacred Ember".
- ✅ F4 Music changes: no more silence. The palace tracks no longer rest 12-25 s at their end; every change is a 4 s crossfade in which the old track keeps playing until the new one is heard.
- ✅ F5 Audio Mixer (course requirement): `Resources/Mixer/AM_Main` with Music, SFX, Ambience, UI and Voice under Master, each volume exposed; every AudioSource is routed to a group, and the Settings sliders set the groups. A Play Mode test fails if any AudioSource has no group.
- ✅ F6 The King's Favor: the legs and feet under the dress are cut out completely (the dress reaches the floor). Play: wear it in the wardrobe and walk.
- ✅ F7 Sitting (Merve 15.12 23:02 and 16.12): sitters sit at the bench's front edge, measured from its collider, so legs hang in front of it; NPCs whose dress ends at or above the knee (the noble ladies) do not sit: in the Zenith about half kneel on the floor beside the big fire and the rest stroll, and the court ones stroll in the court rooms; skirt wearers sit with knees together; in a long gown (Last Ember, King's Favor) the shins are hidden while seated so nothing pokes through the front; Sahra can sit in every dress. Play: sit on a Zenith pew and a couch in each dress.
- ✅ F8 Chapter 3 (and 6) private dance: Vashir sits on the couch nearest the King's Chamber dance floor, facing it, all night (Merve 16.12 12:20). Checked in a Ch3 night run (he sits on the bench at the foot of the bed).
- ✅ F9 A less crowded palace (Merve 16.12 12:45): people wait only on open floor (not in corridors under about 3 m, not within 2.5 m of stairs, doors or gates, 3 m apart); the Throne Hall keeps two talking pairs beside the dance platform instead of four by the steps (the other two pairs talk in the courtyard, garden and fountain); a third of the court nobles outside the hall stay away. Play: walk the throne hall and the courtyard by day.
- ✅ F10 Chapter 3 night (Merve 16.12 13:19): the audience is on the throne in the Throne Hall; after it Sahra talks to Nura in the Throne Hall, who brings the king's summons (then the chamber door opens), while Vashir walks up to his chamber and sits on the couch at its cushion, not on top of its back; the [E] prompt is drawn over everything, so Sahra's head no longer hides it.
- ✅ F11 NavMesh on stairs (Merve 16.12 14:35): a link through the King's Chamber doorway (the bake left a gap); Zafir's feet stay on the step he walks and a broken path ends out of sight, no jump. LLM replies may take up to the hard limit after their first words (Merve 16.12 14:20).
- ✅ F12 Chapter 3 night (Merve 16.12 15:27): Vashir is seated in his chamber before Sahra can get there (the door waits for him); Idris and others no longer stand facing a wall.
