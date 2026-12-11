# Ashes for a Goddess Codex instructions

## Shared team rules
Read `CLAUDE.md` and `.claude/SKILL.md` explicitly at the start of each session. They contain the shared team workflow; do not assume Claude's `@file` imports are expanded by Codex. Also read:
- `Docs/Design/gdd.md`
- `Docs/Design/design.md`
- `Docs/Tech/technical_design.md`
- `Docs/Design/level-design.md`
- `Docs/Production/production_pipeline.md`
- `Docs/Production/PROGRESS.md`

User instructions take precedence over repository guidance.

## Team and scope
- Course: Game Design Studio-III. Team of two since 17.11.2026.
- Merve: level design, story, data entry, all gameplay C# (prompt builder, validator, Scene Director, offline trees, clues, guards, dance, cutscene player, spirit walk), audio, packaging, progress tracking.
- Tuana: art, UI appearance, VFX, dance charts and animations, cutscene sequences, credits, licenses, playtests, writing review.
- Work on the user's requested task and preserve teammates' work. For gameplay implementation, follow the next open phase and its dependencies; setup or audit tasks do not authorize implementing later gameplay phases.

## Source and asset workflow
- Use a `feature/<name>-<task>` branch. Inspect `git status` first; never discard unrelated changes. Do not commit, push, merge or close issues unless requested.
- Unity 6.3 LTS (6000.3.27f2), URP (HDRP until 18.11.2026), C#. Scripts live in `Assets/_Project/Scripts/`; the Unreal Engine version of 10.11–16.11.2026 is history, not the current implementation.
- Build and test mechanics in the `Test` scene before placing them in the `Palace` scene.
- Edit scenes, prefabs and ScriptableObjects in the Unity editor (or through a verified editor MCP bridge); acquire Git LFS locks before editing binary assets.
- Plain C# classes own testable rules (prompt builder, validator, limits); MonoBehaviours own presentation and glue. Prefer events, delegates and coroutines over `Update()`.
- All LLM requests go through `ILLMProvider` and responses through `ResponseValidator`. The model suggests; code validates changes and story progression.
- Keep authored content in ScriptableObjects imported from CSV. Seven chapters; scene limits Zafir 11, Vashir 7, others 5. Do not treat old defaults or documentation checkboxes as evidence of implementation.
- Never stage `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`, secrets, keys or `Assets/StreamingAssets/LLM/`.
- Mark AI-assisted source with tool/date/purpose and an honest pending reviewer; do not claim someone reviewed code without evidence.

## Unity editor connection
- The editor MCP bridge is chosen and installed in Phase 0 of the Unity remake. Before editor operations, verify that the open project is this checkout and name the open scene. Never use another project's editor connection because its tools happen to be available.
- If the bridge is missing or not answering, say so and give click-by-click editor steps instead. A running process alone is not proof of a successful tool call.

## Verification and handoff
- After C# edits, let Unity compile with no errors in the Console and run the Edit Mode tests (and Play Mode tests where they exist); distinguish compile, test, live-model latency and manual Play Mode verification.
- Do not mark a gameplay phase done until its verification gate is met; request the planned manual test before moving to the next phase.
- Record completed work, evidence, next steps and unresolved problems in `Docs/Production/PROGRESS.md` and the pipeline tracker. Preserve existing session notes. Record significant AI workflow changes in the waiting table of `Docs/Production/PromptLog.md` when the shared sheet cannot be edited.
