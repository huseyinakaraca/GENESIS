# GENESIS — First Life

GENESIS is an offline, portrait-first tower defense game set in a fictional microscopic ecosystem. Players grow a colony, defend its core, and spend DNA to place, merge, and evolve organisms. Developed by **Hüseyin Arif Karaca** as a computer engineering portfolio project focused on data-driven Unity architecture, editable tooling, and mobile performance optimization.

## Screenshots

| Main menu | Battle |
| --- | --- |
| ![GENESIS main menu with a luminous organism and play controls](docs/screenshots/main-menu.png) | ![Battle HUD with defenders and enemies on an organic route](docs/screenshots/battle.png) |
| **Biome selection** | **Collection** |
| ![Biome selection in GENESIS](docs/screenshots/biomes.png) | ![Collection screen showing the colony's organisms](docs/screenshots/collection.png) |

## Gameplay

- **Defenders & evolutions:** 6 base defenders (5 visual tiers each), 6 hybrids, and branching evolution paths.
- **Biomes & encounters:** 3 distinct biomes with unique routes and ambience, 6 mini-bosses, and 3 final bosses.
- **Modes & difficulty:** 8-wave campaign across 3 difficulty levels plus an Endless mode with per-biome records.
- **Tactical systems:** 4 active biological abilities, targeting priorities, unit recycling, and an in-battle DNA economy.
- **Progression:** 6 permanent upgrade branches, 22 achievements, a Bio-Encyclopedia, and post-battle statistics.
- **Localization:** Portrait touch UI with full Turkish and English support.

## Technical Architecture

| Area | Implementation |
| --- | --- |
| Engine & UI | Unity 6.6 (`6000.6.4f1`), C#, Universal Render Pipeline (2D Renderer), and Unity UI (uGUI). |
| Game systems | Modular partial `GenesisBattle` class separating combat, biomes, abilities, progression, UI, audio, and VFX. |
| Authoring tools | ScriptableObject-driven data, 15 Edit Mode-editable screen prefabs, and an in-editor Visual Gallery. |
| Persistence | Local SaveData v2 with v0/v1 migration, FNV-1a signed backup recovery, deferred in-battle writes, and reentrant test isolation. |
| Runtime & UX | Enemy/VFX object pooling, ASTC/no-mip UI atlases, cached HUD updates, async biome ambience (`Task.Run`), Android back navigation, and background auto-pause. |

## Running the Project

1. Open the repository folder in **Unity Hub** using **Unity 6.6 (`6000.6.4f1`)**.
2. Open `Assets/Genesis/Genesis.unity` and press **Play**.
3. To edit or inspect individual UI screens, open any scene under `Assets/Genesis/Pages/`. Pressing **Play** from a page scene automatically launches `Genesis.unity` and returns to the page scene on exit.

An offline Android release APK (`GENESIS-v1.0.apk`, `ARM64` / `IL2CPP`, `minSdk 26`, `targetSdk 36`, `~36.24 MB`, 0 errors / 0 warnings) was verified locally, and UI/install tests were run on a Xiaomi 14T (`2406APNFAG`, Android 16) across prior test builds (`Test-06`–`Test-10`). Detailed build logs and test history are preserved in [PROGRESS.md](PROGRESS.md).

## Verified Performance Highlights

Windows Editor Play Mode measurements (`Assets/Genesis/Genesis.unity`):

- **Startup audio:** `49 → 39` clips, `4,830.3 → 2,454.3 KB` (**-49.2% RAM**); async biome ambience (`0.022 ms` enqueue, `1.056 ms` upload vs. `42.1 ms` sync stall).
- **Textures (76 game textures):** `92.20 → 84.11 MB` (**-8.10 MB**).
- **UI hierarchy (after 8 menu switches):** `13 → 3` frame children, `985 → 41` Graphics (**-95.8%**).
- **Simulation (`MeasurePerf`):** `BuyTime 0.000 ms (0 B GC)`, `Sim120 avg 0.005 ms / p95 0.013 ms (0 B/tick GC)`, `DrawCalls 14`.
- **`SyncAbilityBar` (240 updates):** `20.99 → 9.62 µs` at 1× and `22.21 → 9.81 µs` at 2× (**`444 → 0 B` GC/update**).

Sustained frame pacing, VRAM, and thermal profiling on physical Android devices remain documented in [PROGRESS.md](PROGRESS.md).

## AI-Assisted Development

This project was developed with AI assistance from **Antigravity** (system expansions, validation workflows, and release preparation) and **Codex** (Unity MCP inspection, UI/layout iterations, Play Mode checks, and profiling). Full iteration records, regressions, and verification results are available in [PROGRESS.md](PROGRESS.md).

## License

- **Original source code:** The C# game source code under `Assets/Genesis/Scripts/` is licensed under the [MIT License](LICENSE) (`Copyright (c) 2026 Hüseyin Arif Karaca`).
- **Assets & third-party packages:** Visual assets, AI-generated artwork (`Assets/Genesis/Art/`, derived from Gemini-generated images whose licensing terms remain uncertain), Stage-1/2 art files (`Assets/Genesis/ArtSources/`, `Assets/Genesis/Resources/Genesis/` with no separate license file), and third-party/Unity packages are **not** automatically covered by the MIT License. Official `com.unity.*` packages follow the Unity Companion License. `com.coplaydev.unity-mcp` is Editor-only and not included in the Android build. Procedural UI icons and audio are generated locally.
