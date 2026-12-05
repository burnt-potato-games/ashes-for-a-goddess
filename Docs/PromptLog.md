# Prompt Log

Our AI prompt log (GDD 8.2) is for the course **Game Design Studio-III**. It is a Google Sheet that is shared with the Game Design Studio-III instructor:

**[BurntPotatoGames_PromptLog](https://docs.google.com/spreadsheets/d/1D1uqRMgC_2E4n-PsOUjiOAxivMPjW9H0ComF00bLa40/edit?usp=sharing)**

The sheet is the only real log. This file only links to it and holds rows that still have to be copied into it.

## Rule: log the important prompts
Keep the log short: about once a day, at the end of the day's work, add one row for that day's big change (a big design decision, a new document or asset, or a new way of using AI), with its main prompt as sent. Skip days with no big change. Do not add a row for every phase or message; repeated work of the same kind (for example building the next phase) shares one row. Keep each cell to one or two sentences. Add the row at the end of the task, before the commit. Both of us (Merve and Tuana) log their own sessions, including tools outside Claude (ChatGPT, Copilot, image, music or voice tools); Merve keeps the sheet tidy.

Columns (section "2. Prompt Log Entries"; one section row per course week, e.g. "WEEK 10: ..."):

| Column | What to write |
| :-- | :-- |
| # | Next number |
| Date | The day of the session |
| Week | Game Design Studio-III course week (Week 8 = 02.11–08.11.2026, Week 9 = 09.11–15.11, Week 10 = 16.11–22.11, Week 11 = 23.11–29.11, Week 12 = 30.11–06.12, Week 13 = 07.12–13.12, Week 14 = 14.12–20.12) |
| Who | Merve / Tuana / Team |
| Tool | e.g. `Claude Opus 5.5`, `Claude Opus 5.5 (Claude Code + Unity MCP)`, `ChatGPT` |
| Purpose | Short goal, e.g. "Phase 3: Rumor Journal" |
| Prompt (as sent, spelling corrected) | The prompt word for word, only spelling and grammar fixed; follow-ups as `[Follow-up] ...`; attachments as `[Attached: ...]` |
| Result (what the AI gave) | Files, code, assets or answers it produced |
| What we changed or checked | What we kept, changed or threw away; who tested or reviewed it |
| Notes | PR link, issue, anything else |

Never paste API keys, passwords or private data into the log.

## Rows waiting to be copied into the sheet
An AI session that cannot edit the sheet writes its rows here, in the same columns. The next person who opens the sheet copies them over and deletes them here.

| # | Date | Week | Who | Tool | Purpose | Prompt (as sent, spelling corrected) | Result (what the AI gave) | What we changed or checked | Notes |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| pending | 13.11.2026 | Week 9 | Merve | Claude Opus 5.5 (Claude Code) | Reply speed rule for the prototype gate | ok but 4 secons is a bit too low even for another strong pc right? am i wrong [Follow-up] okay we can change gdd and md files with that | Estimate of reply time per PC (laptop CPU ~20 s, laptop GPU ~4–6 s, gaming GPU 2–3 s); proposal: show the reply word by word and measure the time to the first words. | Rule changed in gdd.md, technical_design.md and production_pipeline.md to "first words within 4 s"; real measurement in the game window still to do. | Copy to the shared prompt log sheet. |
| pending | 04.12.2026 | Week 12 | Tuana | Claude Opus 5.5 (Claude Code) | Phase 15: Celestial UI kit into Unity, pause menu and Settings | This is my UI kit's artifacts link (for example, how it looks). I'd like you to open our game in the Unity Engine on this computer. After that, I want you to examine the UI file I sent you. [Attached: AshesForAGoddess_UI_Celestial.zip] [Follow-up] I would like you to complete the missing parts of the UI, following this UI style. [Follow-up] Well... step-by-step, add my UIs into the game. With all animations, with every detail, with frame-by-frame, every scene. [Follow-up] Start step 3. [Follow-up] Start step 4. [Follow-up] Continue doing other steps now too. [Follow-up] Record a video showing all the UI elements we integrated, in a natural way, with their animations; it can be short. [Follow-up] I want to record the gameplay while playing within Unity, capturing all the UI elements in detail. [Follow-up] Some of the old UI elements are still present; edit them to match the new ones: stylish, high-fantasy, animated. [Follow-up] You added the journal, all icons, or other things? / Icons and the book. | Kit review (Unreal-oriented, 30 nights / 5 chapters in the samples); first step chosen by Tuana: the Celestial crescent pause menu with a Settings page (volume, AI mode + status), its editor builder and Edit Mode tests; layout measured from the kit textures. | Tuana picked the step and the branch, and chose Unity batch mode for checks; the builder ran, Edit Mode 218/219 (7 new pass, 1 old failure: missing dress model), Play Mode 8/8 with page screenshots; radio rings enlarged after the screenshots. Step 2: the kit's 1,409 frames encoded to WebM with alpha and mattes, played by a new motion player at the title, loading, nightfall, chapter change, restart and quit; tested with pixel checks and renders (Play Mode 15/15). Step 3: the Chapter Reveal rebuilt from the kit's layers and timeline with live chapter text and the kit particles (Play Mode 17/17, matched against the kit preview). Step 4: every toast as the kit's notice with tags and badges per event (Play Mode 21/21). Step 5: Night Survived after the dance with live night, line and accuracy (Play Mode 22/22). Step 6: the Long Count astrolabe (30 nights from the lore), the journal as relic letters, the palace map (Play Mode 26/26). Step 7: the Celestial title screen; all seven steps built and tested in Unity batch mode. Recording: Unity Recorder with F9 in Play Mode, and a UI tour that plays the real game by itself and records every screen. Step 8: the old HUD, prompt, conversation and dance screens redesigned from the kit's own parts with new entrance and feedback animations (Play Mode 30/30); final 3-minute tour video. Step 9: the kit page's 27 icons and journal book, which exist only as CSS and SVG in the kit's HTML, rendered piece by piece with headless Edge and built in: the book journal with wax-sealed clues, tabs and a chapter page, icons on the HUD hints, the turns and notices (Play Mode 30/30, Edit Mode 251/252). | Branch `feature/tuana-celestial-ui`. Copy to the shared prompt log sheet. |
