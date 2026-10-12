# Project Descent

A compact 6DOF arcade PvP arena project for Roblox. The movement is inspired by classic tunnel shooters; the project uses original code, geometry, names, sounds, and visual assets.

## Status

M0–M7 acceptance has passed in local Roblox Studio through the two-client match and feedback scenarios. The owner confirmed the M7 uncoached walkthrough and audio listening check on 2026-10-12; detailed tester notes were not supplied. M8 Meltdown is the active milestone. Four/eight-client M3 scale checks remain deferred until Windows resources are freed. A byte-for-byte pre-M6 M5 place is preserved at `snapshots/ProjectDescent-M5-before-M6-20261012.rbxlx`. See [docs/MVP.md](docs/MVP.md), [docs/ROADMAP.md](docs/ROADMAP.md), and [docs/evidence/M6_ANARCHY_20261012.md](docs/evidence/M6_ANARCHY_20261012.md).

`ProjectDescent.rbxlx` contains the locally saved M7 work, including the briefing, readable HUD, hit/damage feedback, original audio IDs, and audio controller. Nine changed/new script sources were checked against the saved XML, and no temporary test fixture remained. All four uploaded cues loaded and completed playback in a solo server-event probe. After the Windows reboot, the two-client authoritative hit path passed: the server reduced target hull from 100 to 65; the shooter received a visible hit marker; the target received a visible `HULL HIT` notice; and the corresponding shot, hit-confirm, and hull-hit sounds played. The owner confirmed the uncoached participant check and human listening check passed; detailed tester notes were not supplied. Four/eight-client M3 checks remain deferred. See [M7 two-client evidence](docs/evidence/M7_TWO_CLIENT_20261012.md) and [M7 audio evidence](docs/evidence/M7_AUDIO_20261012.md). The pre-M6 M5 file is retained as a rollback snapshot. Luau sources live in `src`; the Anarchy loop waits for two pilots, runs seven-minute rounds, ends at 20 kills or time, and restarts after results.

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

M0–M7 acceptance results are recorded in docs/MVP.md and docs/evidence. The M4 overview is [docs/evidence/m4-arena-overview-20261012.jpg](docs/evidence/m4-arena-overview-20261012.jpg). Open `ProjectDescent.rbxlx` in local Studio and start Play to fly. Click the game viewport to activate it; F releases/reacquires the cursor. M8 Meltdown work is active.

## Flight controls

- W/S: forward/back. A/D: strafe. Space/Ctrl: up/down.
- Mouse: pitch/yaw. Q/E: roll.
- R or RESET: return to the safe start. F: release/capture cursor.
- The camera follows ship orientation through complete rotations; there is no fixed gameplay up direction.

FlightConfig, PickupConfig, and MatchConfig contain shared tuning values. M3 two-client and M6 two-client acceptance passed; four/eight-client scale checks remain deferred. M4 greybox flight/collision, M5 pickup, M6 match loop, and M7 readability acceptance passed in local Studio. M8 Meltdown is in progress.
