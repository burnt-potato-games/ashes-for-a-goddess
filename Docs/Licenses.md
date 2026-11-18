# Asset Licenses and Credits

Every third-party asset goes here before it is merged (GDD 8.2). AI-assisted assets are marked. Tuana keeps this file (from 17.11.2026); whoever adds an asset adds its row.

> **Unity only (18.11.2026).** The game is made in Unity 6.3 LTS with URP. The rows for the Unreal Engine version (10.11–16.11.2026: Fab packs, Megascans scenes, the VibeUE plugin, the CGTrader models imported into Unreal) were removed because none of those assets are in the Unity project; they stay in Git history. If one of them comes back into Unity, add a new row with its `Assets/` path and check that its license allows Unity.
>
> **Unity Asset Store assets** come under the Standard Unity Asset Store EULA (https://unity.com/legal/as-terms). It lets us use them in our game and ship them inside the build, but not share or sell the source files on their own. The project's GitHub repository stays private for that reason.

| Asset | Path in project | Source / author | License | AI-assisted? | Added by |
|-------|-----------------|-----------------|---------|--------------|----------|
| llama.cpp `llama-server` b12138 (Windows x64, Vulkan): built-in AI server, shipped in the packaged game | `Assets/StreamingAssets/LLM/llama-server/` (git-ignored; `Tools/GetLocalLLM.ps1`; on development PCs also `ASHES_LLM_DIR`) | ggml-org/llama.cpp, https://github.com/ggml-org/llama.cpp | MIT (the llama.cpp LICENSE text must ship with the build, Phase 22; includes LLVM OpenMP `libomp.dll`: Apache 2.0 with LLVM exception, `LICENSE-LLVM-OpenMP`) | No | Merve (Claude Code), 10.11.2026 |
| Qwen3.5-4B Q4_K_M GGUF: built-in AI model, shipped in the packaged game | `Assets/StreamingAssets/LLM/models/Qwen3.5-4B-Q4_K_M.gguf` (git-ignored) | Qwen team (Alibaba); GGUF by unsloth, https://huggingface.co/unsloth/Qwen3.5-4B-GGUF (commit e87f176) | Apache 2.0 | It is an AI model (its output is AI-generated dialogue, disclosed in the credits) | Merve (Claude Code), 10.11.2026 |
| Egyptian Palace / Ancient Egypt Lite: Free 3D Assets (version 1.1; palace environment pieces) | `Assets/CGM_EgyptPack/` (47.8 MB) | Unity Asset Store, CM Chicago Game Monster, https://assetstore.unity.com/packages/3d/environments/egyptian-palace-ancient-egypt-lite-free-3d-assets-311814 (free) | Standard Unity Asset Store EULA (Extension Asset) | Not stated on the listing | Merve, 18.11.2026 |
| Toon Deserted Temples (version 1.0.3; desert temple environment pieces) | `Assets/Toon Deserted Temples/` (1.2 GB) | Unity Asset Store, SICS Games, https://assetstore.unity.com/packages/package/295189 (paid) | Standard Unity Asset Store EULA (Extension Asset), Single Entity: one team, one class project, no other companies or contractors (Merve, 18.11.2026) | Not stated on the listing | Merve, 18.11.2026 |
