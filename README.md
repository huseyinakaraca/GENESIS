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

Open the project folder in Unity Hub with the editor version listed above, open `Assets/Genesis/Genesis.unity`, and enter Play Mode. Opening any authoring scene under `Assets/Genesis/Pages/` and pressing Play launches `Genesis.unity` and returns to that page scene on exit. A clean, zero-warning Android Release/IL2CPP/ARM64 test APK (`Builds/Android/GENESIS-Test-05.apk`) has been built and smoke-tested on a physical Android 16 device (`2406APNFAG`); unlocked interactive UI, audio, and sustained thermal/FPS validation are still pending.

## AI-assisted development

The development log records AI assistance through Antigravity and Codex. Antigravity's multi-agent SWARM workflow contributed system expansions and validation. Codex used Unity MCP to inspect and edit the project, iterate on UI, and run targeted Play Mode and profiler checks. The log records test outcomes, regressions, and measurement limits alongside implementation work. See [PROGRESS.md](PROGRESS.md) for the development record.

## Verified performance

Windows Editor Play Mode measurements (`Assets/Genesis/Genesis.unity`):

- **Startup audio:** `49` clips / `4,830.3 KB` → `39` clips / `2,454.3 KB` (**-49.2% RAM**), removing unused legacy synthesis (`-87.4 ms`) and moving biome ambience off the main thread (`0.022 ms` enqueue, `1.056 ms` upload vs. `42.1 ms` sync stall).
- **Textures (`76` game textures):** `92.20 MB` → `84.11 MB` (**-8.10 MB**, UI atlas mipmaps disabled `11 → 1`, Android ASTC configured on legacy `Resources/Genesis` textures).
- **UI hierarchy (after 8 menu switches):** leaked `13` frame children / `985` Graphics → `3` frame children / `41` Graphics (**-95.8%**).
- **Simulation & HUD:** `MeasurePerf()` reports `BuyTime=0.000 ms (0 B GC)`, `Sim120 avg=0.005 ms, p95=0.013 ms (0 B/tick GC)`, `DrawCalls=14`.
- **Android test APK (`GENESIS-Test-05.apk`):** `38,067,302` bytes (**-3.89 MB / -9.3%** vs. `GENESIS-Test-04.apk`'s `41,953,504` bytes), **0 errors / 0 warnings** (Diagnostics Data & Analytics disabled in memory), `ARM64` + `IL2CPP`, `minSdkVersion 26`, `targetSdkVersion 36`, v2 debug signature verified, 16 KB `zipalign` passed.
- **Physical device smoke check (`Xiaomi 2406APNFAG`, Android 16 / SDK 36, `arm64-v8a`):** `adb install -r` succeeded (preserving data); cold launch initialized Unity 6 GameActivity (`Release`, `il2cpp`, `Stripping Enabled`) with `0` crashes (`TOTAL PSS: 320,004 KB` paused/backgrounded). Screen was locked (`isKeyguardShowing=true`), so interactive UI/audio/FPS tests remain pending.

Earlier CPU Profiler capture of 240 live `SyncAbilityBar` updates per speed (child GC allocation samples):

| Battle speed | Mean CPU before → after | p95 CPU before → after | GC per update before → after |
| --- | ---: | ---: | ---: |
| 1× | 20.99 → 9.62 µs | 27.30 → 16.00 µs | 444 → 0 B |
| 2× | 22.21 → 9.81 µs | 28.60 → 16.40 µs | 444 → 0 B |

A separate documented Windows Editor spot check with eight occupied slots on wave 8 averaged 16.667 ms per frame at 1× and 16.665 ms at 2×. Sustained frame pacing, memory use, VRAM, and thermal behavior still need validation on physical Android devices.

## Pre-release checklist

1. Unlock physical Android devices to complete interactive touch, Safe Area screenshot, audio mix, back-button, 1×/2× frame pacing, and thermal tests.
2. Replace the placeholder application ID (`com.DefaultCompany.GENESIS`) and configure a release keystore / Google Play App Bundle (`.aab`) with user approval.
3. Add a `LICENSE` file, store listing assets, and privacy policy before public distribution or GitHub release.
4. Tune campaign, difficulty, and Endless progression through real playtesting before final release.
