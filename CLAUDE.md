# Ashes for a Goddess · Agent Front Door (CLAUDE.md)

> Claude reads this file automatically when it opens the project. For Codex, `AGENTS.md` points here.
> Unity 6.3 LTS (6000.3.27f2) with URP and C# (switched from HDRP on 18.11.2026). The teacher asked for Unity on 17.11.2026, so the game is remade in Unity; the Unreal Engine version (10.11–16.11.2026) stays only in Git history.
> Course: Game Design Studio-III. Team of two (17.11.2026): Merve Özal (level design, story and data, all gameplay code, audio) and Tuana Tuna (art, UI, VFX, dance charts and animations, cutscenes, credits, playtests). The story has 7 chapters; turn limits Zafir 11, Vashir 7, others 5. Final build Sat 19.12.2026.

## Read first (every session)
- `.claude/SKILL.md` (how to work)
- `Docs/Design/gdd.md` (what the game is)
- `Docs/Design/design.md` (look, UI tokens, names)
- `Docs/Tech/technical_design.md` (how the code is built)
- `Docs/Design/level-design.md` (where things are)
- `Docs/Production/production_pipeline.md` (what to build next)
- `Docs/Production/PROGRESS.md` (where we left off)

## Rules
- One pipeline step at a time.
- Follow the names in `Docs/Design/design.md`.
- After a step works: update the tracker and `Docs/Production/PROGRESS.md`, and tell me to commit.
- Prompt log (Google Sheet linked in `Docs/Production/PromptLog.md`, for the course Game Design Studio-III, shared with its instructor): about once a day, add one short row for that day's big change (a big design decision, a new document or asset, a new way of using AI), not for every phase or message. Skip days with no big change. If you cannot edit the sheet, add the row to the waiting table in `Docs/Production/PromptLog.md` and tell me to copy it.
- Never change things outside the current step.
- When you fill or update a document: fill it COMPLETELY. Never skip or shorten sections to save tokens.
- Never put an API key in the repo, `ProjectSettings/`, a ScriptableObject or the build; the game must run in offline mode without one.
- Game code reaches the LLM only through `ILLMProvider`; every reply passes `ResponseValidator`.
- Edit scenes, prefabs and ScriptableObject assets in the Unity editor (by hand or through the editor MCP bridge), not by rewriting their YAML as text. Small, checked text edits to `.asset` data are allowed only when the editor cannot be used, and must be reopened in the editor afterwards.
- Lock binary assets (models, textures, audio) with `git lfs lock` before editing; never commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/` or `StreamingAssets/LLM/`.
- Avoid `Update()` unless something must run every frame; use events, C# delegates, coroutines and async/await.
- Every AI-assisted C# file starts with `// AI-assisted: <tool>, <date>, <what>. Reviewed by <name>.`
- Work on `feature/<name>-<task>` branches; `main` must always open and run.

## Agent delegation
- The main agent plans the step, hands each part to the matching subagent in `.claude/agents/`, checks the result itself (compile output, test result, diff) and updates `Docs/Production/PROGRESS.md` and the tracker. One pipeline step at a time.
- `csharp-implementer` (sonnet): C# in `Assets/_Project/Scripts` plus Edit Mode and Play Mode tests. `editor-operator` (sonnet): Unity editor work through the editor MCP bridge only. `data-tools` (haiku): CSV files, data validation reports, documents. `reviewer` (opus): read-only review before a commit.
- No subagent commits, pushes or switches branches; only the user decides when to commit.

## Editor access (MCP bridge)
- The Unity project is created in Phase 0 of the remake (17.11.2026). An MCP bridge for the Unity editor is chosen and installed then; until it is in `.mcp.json`, give me click-by-click editor steps instead.
- The editor must be open for editor MCP tools to work. Always confirm the open project is this checkout before changing anything.
