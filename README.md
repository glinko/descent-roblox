# Project Descent

A compact 6DOF arcade PvP arena project for Roblox. The movement is inspired by classic tunnel shooters; the project uses original code, geometry, names, sounds, and visual assets.

## Status

The laser tuning follow-up is included in the saved place and source tree: server-timed 10 shots/s, three seconds to overheat, proportional cooling over up to three seconds, and a six-second full-overheat lock. Rapid Fire doubles the cadence to 20 shots/s. Timing and automatic-resume checks are recorded in [laser heat evidence](docs/evidence/M2_LASER_HEAT_20261012.md); they were run with one Studio player and do not claim multiplayer damage-balance acceptance.

M0–M8 implemented acceptance gates have passed in local Roblox Studio. M8's Active → Warning → Escape → Results flow passed in an accelerated one-client server harness; a production-config single-client smoke correctly waited for a second pilot. M8 was not tested as a two-client match, and its +100 kill award was not isolated in the M8 runtime harness. The owner confirmed the M7 uncoached walkthrough and audio listening check on 2026-10-12; detailed tester notes were not supplied. Four/eight-client M3 scale checks remain deferred until Windows resources are freed. A byte-for-byte pre-M6 M5 place is preserved at `snapshots/ProjectDescent-M5-before-M6-20261012.rbxlx`. See [docs/MVP.md](docs/MVP.md), [docs/ROADMAP.md](docs/ROADMAP.md), and [docs/evidence/M8_MELTDOWN_20261012.md](docs/evidence/M8_MELTDOWN_20261012.md).

`ProjectDescent.rbxlx` contains the saved M8 place, including the M7 briefing/HUD/audio work and the original Meltdown reactor exit. Six M8-related script sources were checked against the saved XML; the production minimum-player and timer values were restored, and no temporary test fixture remains. The accelerated one-client harness covered escape and missed-escape branches; it did not test a two-client M8 match. Four/eight-client M3 checks remain deferred. See [M8 evidence](docs/evidence/M8_MELTDOWN_20261012.md), [M7 two-client evidence](docs/evidence/M7_TWO_CLIENT_20261012.md), and [M7 audio evidence](docs/evidence/M7_AUDIO_20261012.md). The pre-M6 M5 file is retained as a rollback snapshot. Luau sources live in `src`; the Anarchy-based Meltdown mode waits for two pilots, runs seven-minute combat, then offers a 45-second escape phase and restarts after results.

## Project files

- docs/PROJECT_BRIEF.md — product and scope brief.
- docs/ROADMAP.md — milestone plan and acceptance gates.
- docs/M0_SETUP.md — completed setup and instructions for reconnecting Script Sync.
- docs/ARCHITECTURE.md — DataModel and code boundaries.
- docs/FLIGHT_MODEL.md — flight design and tuning plan.
- docs/NETWORK_PROTOCOL.md — planned client/server message contract.
- docs/GAME_DESIGN.md — intended first game modes and rules.
- docs/MVP.md — current acceptance checklist.
- docs/M7_CLOSED_TEST_CHECKLIST.md — participant instructions and feedback form for the closed test.
- assets/audio/ — original synthesized M7 WAV cues and the manifest of their uploaded Roblox asset IDs.
- src/ — Luau code intended for Roblox Studio Script Sync.

## Local workflow

Use the locally installed Roblox Studio and prefer its built-in Studio MCP connection. If MCP is unavailable or blocks necessary work, use the available local Windows computer-control tools as a fallback. Do not publish the experience.

The connected Script Sync roots map as follows:

- ReplicatedStorage/Shared ↔ src/shared
- ServerScriptService/Services ↔ src/server/Services
- ServerScriptService/ServerBootstrap ↔ src/server/ServerBootstrap.server.luau
- StarterPlayer/StarterPlayerScripts/Controllers ↔ src/client/Controllers
- StarterPlayer/StarterPlayerScripts/ClientBootstrap ↔ src/client/ClientBootstrap.local.luau

Roblox Script Sync maps .luau files to ModuleScripts, .server.luau files to server Scripts, and .local.luau files to LocalScripts. The two bootstrap scripts are synchronized as individual scripts; the other roots are folders.

In Studio's Sync to… folder picker, choose the parent directory: src for Shared, src/server for both server roots, and src/client for both client roots. Studio appends the selected instance name. On Windows, Shared and shared resolve to the same folder.

## Current verification

M0–M8 acceptance results and limitations are recorded in docs/MVP.md and docs/evidence. The M4 overview is [docs/evidence/m4-arena-overview-20261012.jpg](docs/evidence/m4-arena-overview-20261012.jpg). Open `ProjectDescent.rbxlx` in local Studio and start Play to fly. Click the game viewport to activate it; F releases/reacquires the cursor.

## Flight controls

- W/S: forward/back. A/D: strafe. Space/Ctrl: up/down.
- Mouse: pitch/yaw. Q/E: roll.
- R or RESET: return to the safe start. F: release/capture cursor.
- The camera follows ship orientation through complete rotations; there is no fixed gameplay up direction.

FlightConfig, PickupConfig, and MatchConfig contain shared tuning values. M3 two-client and M6 two-client acceptance passed; four/eight-client scale checks remain deferred. M4 greybox flight/collision, M5 pickup, M6 match loop, M7 readability, and M8 single-client phase-flow acceptance passed in local Studio. See the M8 caveats above.
