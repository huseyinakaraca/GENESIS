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
| Persistence | Local SaveData v2 migrates v0 and v1 saves and stores progression, discoveries, achievements, and records. |
| Runtime | Reused enemy and VFX pools, prewarmed resources, sprite atlases, and cached HUD references reduce runtime work. Biome ambience and sound effects are generated locally. |

Open the project folder in Unity Hub with the editor version listed above, open `Assets/Genesis/Genesis.unity`, and enter Play Mode. The portfolio build has been exercised in the Windows Unity Editor. Android is the first target for on-device validation.

## AI-assisted development

The development log records AI assistance through Antigravity and Codex. Antigravity's multi-agent SWARM workflow contributed system expansions and validation. Codex used Unity MCP to inspect and edit the project, iterate on UI, and run targeted Play Mode and profiler checks. The log records test outcomes, regressions, and measurement limits alongside implementation work. See [PROGRESS.md](PROGRESS.md) for the development record.

## Verified performance

Unity's CPU Profiler measured 240 live ability HUD updates per speed in Windows Editor Play Mode. The figures apply to `SyncAbilityBar` with its child GC allocation samples.

| Battle speed | Mean CPU before → after | p95 CPU before → after | GC per update before → after |
| --- | ---: | ---: | ---: |
| 1× | 20.99 → 9.62 µs | 27.30 → 16.00 µs | 444 → 0 B |
| 2× | 22.21 → 9.81 µs | 28.60 → 16.40 µs | 444 → 0 B |

A separate documented Windows Editor spot check with eight occupied slots on wave 8 averaged 16.667 ms per frame at 1× and 16.665 ms at 2×. Sustained frame pacing, memory use, and thermal behavior still need validation on physical devices.

## Roadmap

1. Build and profile on physical Android devices, covering long sessions, 1× and 2× speeds, frame pacing, memory, and thermal behavior.
2. Validate touch targets, Safe Area layouts, accessibility, and text legibility across portrait devices.
3. Refine combat feedback, animation, biome readability, and audio mix while preserving Edit Mode authoring.
4. Tune campaign, difficulty, and Endless progression through playtesting before preparing a release build.
