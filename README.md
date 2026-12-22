# GENESIS — First Life

GENESIS is an offline, portrait-first tower defense game set in a fictional microscopic ecosystem. Grow a colony, defend its core, and spend DNA to place, merge, and evolve organisms. This personal portfolio project by a computer engineering student explores data-driven game systems, editable Unity tools, and performance profiling for mobile games.

## Screenshots

| Main menu | Battle |
| --- | --- |
| ![GENESIS main menu with a luminous organism and play controls](docs/screenshots/main-menu.png) | ![Battle HUD with defenders and enemies on an organic route](docs/screenshots/battle.png) |
| **Biome selection** | **Collection** |
| ![Biome selection in GENESIS](docs/screenshots/biomes.png) | ![Collection screen showing the colony's organisms](docs/screenshots/collection.png) |

## Gameplay

- Six base defenders with five visual tiers each, six hybrids, and branching evolutions.
- Three biomes with distinct routes and ambience, six mini-bosses, and three final bosses.
- Eight-wave campaign encounters, three difficulty levels, and an Endless mode with biome-specific records.
- Four active biological abilities, defender targeting priorities, recycling, and an in-battle DNA economy.
- Six permanent upgrade branches, 22 achievements, a Bio-Encyclopedia, and post-battle statistics.
- Portrait touch-oriented UI with Turkish and English support.

## Technology and architecture

| Area | Implementation |
| --- | --- |
| Engine and UI | Unity 6.6 (6000.6.4f1), C#, Universal Render Pipeline with the 2D Renderer, and Unity UI (uGUI). |
| Game systems | The partial `GenesisBattle` class groups combat, biomes, abilities, progression, UI, audio, and VFX into focused source files. |
| Authoring | ScriptableObject assets hold visual and progression data. Fifteen screens are editable in Edit Mode, and the Visual Gallery supports inspecting art inside the editor. |
| Persistence | Local SaveData v2 migrates v0 and v1 saves with FNV-1a signed backup recovery, deferred in-battle writes, and reentrant test isolation. |
| Runtime | Reused enemy and VFX pools, ASTC/no-mip UI atlas imports, zero-leak screen switching, cached HUD text/colors, and non-blocking async biome ambience generation (`Task.Run`). |
| Mobile UX | Android back button/gesture navigation across all screens, automatic background pause requiring explicit resume, unified ability warnings, and live-formatted TR/EN balance copy. |

Open the project folder in Unity Hub with the editor version listed above, open `Assets/Genesis/Genesis.unity`, and enter Play Mode. Opening any authoring scene under `Assets/Genesis/Pages/` and pressing Play launches `Genesis.unity` and returns to that page scene on exit. The portfolio release build (`Builds/Android/GENESIS-v1.0.apk`, built from commit `e4c0ea2`) targets Android `ARM64` / `IL2CPP` (`Release`, `Development Build` off, offline with Unity Diagnostics/Analytics disabled), uses a branded GENESIS startup screen, and follows verified UI/readability passes tested across `GENESIS-Test-06` through `GENESIS-Test-10` on a Xiaomi 14T (`2406APNFAG`, Android 16). `GENESIS-v1.0.apk` itself has not been installed on a phone.

## AI-assisted development

The development log records AI assistance through Antigravity and Codex. Antigravity's multi-agent SWARM workflow contributed system expansions and validation. Codex used Unity MCP to inspect and edit the project, iterate on UI, and run targeted Play Mode and profiler checks. The log records test outcomes, regressions, and measurement limits alongside implementation work. See [PROGRESS.md](PROGRESS.md) for the development record.

## Verified performance

Windows Editor Play Mode measurements (`Assets/Genesis/Genesis.unity`):

- **Startup audio:** `49` clips / `4,830.3 KB` → `39` clips / `2,454.3 KB` (**-49.2% RAM**), removing unused legacy synthesis (`-87.4 ms`) and moving biome ambience off the main thread (`0.022 ms` enqueue, `1.056 ms` upload vs. `42.1 ms` sync stall).
- **Textures (`76` game textures):** `92.20 MB` → `84.11 MB` (**-8.10 MB**, UI atlas mipmaps disabled `11 → 1`, Android ASTC configured on legacy `Resources/Genesis` textures).
- **UI hierarchy (after 8 menu switches):** leaked `13` frame children / `985` Graphics → `3` frame children / `41` Graphics (**-95.8%**).
- **Simulation & HUD:** `MeasurePerf()` reports `BuyTime=0.000 ms (0 B GC)`, `Sim120 avg=0.005 ms, p95=0.013 ms (0 B/tick GC)`, `DrawCalls=14`.
- **Android portfolio build (`GENESIS-v1.0.apk`, commit `e4c0ea2`):** `38,003,948` bytes (~`36.24 MB`), **0 errors / 0 warnings** (`39.9 s`, `Development Build` off, `Debug Symbols: Disabled`), `ARM64` + `IL2CPP`, `minSdkVersion 26`, `targetSdkVersion 36`, v2 debug signature verified (`cdfc5487…55ae1cde5`), 16 KB `zipalign` passed.
- **Earlier Xiaomi 14T (`2406APNFAG`, Android 16 / SDK 36, `arm64-v8a`) device tests (`Test-06`–`Test-10`):** verified `adb install -r` updates preserving player data, responsive `1220×2712` layouts, adaptive launcher icon, and zero crashes across test builds. `GENESIS-v1.0.apk` has not been installed on a device.

Earlier CPU Profiler capture of 240 live `SyncAbilityBar` updates per speed (child GC allocation samples):

| Battle speed | Mean CPU before → after | p95 CPU before → after | GC per update before → after |
| --- | ---: | ---: | ---: |
| 1× | 20.99 → 9.62 µs | 27.30 → 16.00 µs | 444 → 0 B |
| 2× | 22.21 → 9.81 µs | 28.60 → 16.40 µs | 444 → 0 B |

A separate documented Windows Editor spot check with eight occupied slots on wave 8 averaged 16.667 ms per frame at 1× and 16.665 ms at 2×. Sustained frame pacing, memory use, VRAM, and thermal behavior still need validation on physical Android devices.

## Licenses and attribution

- **Original source code:** The original C# game source code under `Assets/Genesis/Scripts/` is licensed under the [MIT License](LICENSE) (`Copyright (c) 2026 Hüseyin Arif Karaca`).
- **Scope exclusion:** Visual assets, AI-generated artwork, Stage-1/2 art files, and third-party or Unity packages are **not** automatically covered by the MIT License.
- **Unity packages:** Official `com.unity.*` packages (including URP, Input System, uGUI, 2D tools, and Unity's Newtonsoft.Json wrapper) are governed by the Unity Companion License.
- **Editor-only tooling:** `com.coplaydev.unity-mcp` (`10.3.0`, git `#main`) is used only inside the Unity Editor and is not included in the Android APK. Its local cache subfolder omits a bundled `LICENSE` file (referencing `https://github.com/CoplayDev/unity-mcp/blob/main/LICENSE`), so its exact license text was not verified offline.
- **Visual and audio assets:** Creature, hybrid, boss, and biome artwork under `Assets/Genesis/Art/` was processed from Gemini-generated source images (`GENESIS_Visuals/`, gitignored); their copyright/licensing status is uncertain. Original Stage-1/2 assets under `Assets/Genesis/ArtSources/` and `Assets/Genesis/Resources/Genesis/` have no separate license file in the repository. UI icon atlases, the adaptive icon background, and all sound/ambience clips are procedurally generated in-project without external downloads. Runtime text uses Unity's built-in `LegacyRuntime.ttf`.

## Before public GitHub release / Play Store

1. Clarify or replace non-MIT artwork terms (Gemini-generated `Assets/Genesis/Art/` and Stage-1/2 `ArtSources/` / `Resources/Genesis/`) before making the repository public.
2. Pin or document the Editor-only `com.coplaydev.unity-mcp` package version if desired.
3. Optional repository size cleanup: `12` tracked files exceed `2 MB` (`138.33 MB` total tracked, including ~`27.9 MB` of unused `GalleryOnly/Biomes/` PNGs).
4. If publishing to Google Play: replace the placeholder application ID (`com.DefaultCompany.GENESIS`), configure a release keystore / `.aab` build, prepare store listing assets and a privacy policy, and run final sustained-FPS/thermal testing on physical devices.
