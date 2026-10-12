# Project Descent

A compact 6DOF arcade PvP arena project for Roblox. The movement is inspired by classic tunnel shooters; the project uses original code, geometry, names, sounds, and visual assets.

## Status

M0–M6 runtime acceptance has passed in local Roblox Studio through the two-client match scenarios. M6 verified the score target, timeout draw, results, and automatic restart. The four/eight-client M3 scale checks remain deferred until Windows resources are freed. `ProjectDescent.rbxlx` now contains the M6 scripts; its Studio reopen check is still pending. A byte-for-byte pre-M6 M5 place is preserved at `snapshots/ProjectDescent-M5-before-M6-20261012.rbxlx`. See [docs/MVP.md](docs/MVP.md), [docs/ROADMAP.md](docs/ROADMAP.md), and [docs/evidence/M6_ANARCHY_20261012.md](docs/evidence/M6_ANARCHY_20261012.md).

`ProjectDescent.rbxlx` is the saved M6 project place. It preserves the M1 flight sandbox, the M4 arena, and M5 pickup markers, and includes the M6 match service/config/HUD. The pre-M6 M5 file is retained as a rollback snapshot. Luau sources live in `src`; pickup defaults are also generated at runtime when an older saved M4 place has no tagged markers. The Anarchy loop waits for two pilots, runs seven-minute rounds, ends at 20 kills or time, and restarts after results. M7 readability and closed-test work is next.

## Project files

- docs/PROJECT_BRIEF.md — product and scope brief.
- docs/ROADMAP.md — milestone plan and acceptance gates.
- docs/M0_SETUP.md — completed setup and instructions for reconnecting Script Sync.
- docs/ARCHITECTURE.md — DataModel and code boundaries.
- docs/FLIGHT_MODEL.md — flight design and tuning plan.
- docs/NETWORK_PROTOCOL.md — planned client/server message contract.
- docs/GAME_DESIGN.md — intended first game modes and rules.
- docs/MVP.md — current acceptance checklist.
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

M0–M6 runtime acceptance results are recorded in docs/MVP.md and docs/evidence. The M4 overview is [docs/evidence/m4-arena-overview-20261012.jpg](docs/evidence/m4-arena-overview-20261012.jpg). Open `ProjectDescent.rbxlx` in local Studio and start Play to fly. Click the game viewport to activate it; F releases/reacquires the cursor. The saved M6 place has not yet been reopened in Studio.

## Flight controls

- W/S: forward/back. A/D: strafe. Space/Ctrl: up/down.
- Mouse: pitch/yaw. Q/E: roll.
- R or RESET: return to the safe start. F: release/capture cursor.
- The camera follows ship orientation through complete rotations; there is no fixed gameplay up direction.

FlightConfig, PickupConfig, and MatchConfig contain shared tuning values. M3 two-client and M6 two-client acceptance passed; four/eight-client scale checks remain deferred. M4 greybox flight/collision and M5 pickup acceptance passed in local Studio. M6 runtime acceptance passed; place reopen verification remains open.
