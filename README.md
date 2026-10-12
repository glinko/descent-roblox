# Project Descent

A compact 6DOF arcade PvP arena project for Roblox. The movement is inspired by classic tunnel shooters; the project uses original code, geometry, names, sounds, and visual assets.

## Status

M0–M4 acceptance passed in local Roblox Studio. M5 pickup gameplay also passed its one-client acceptance: five server-controlled pickups, bounded collection, effects, respawn, HUD, and the older-M4 marker fallback. The four/eight-client M3 scale checks remain deferred until Windows resources are freed. The active Studio Edit model has M5, but saving that place back to disk is still pending; see [docs/MVP.md](docs/MVP.md), [docs/ROADMAP.md](docs/ROADMAP.md), and [docs/evidence/M5_PICKUPS_20261012.md](docs/evidence/M5_PICKUPS_20261012.md).

`ProjectDescent.rbxlx` is the last saved project place and includes the M3 source restoration and M4 arena. M5 source files are in `src`, and the active Studio Edit model contains the five tagged pickup markers. Save the updated place from Studio when desktop input is available; M5 also generates tagged default markers at runtime if an older saved M4 place has none. The flight sandbox contains an original physical ship, 6DOF arcade controls, chase camera, crosshair, speed/status HUD, server reset, and a reversible greybox loop. The separate connected PvP space is produced by the arena builder. M6 match loop is next.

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

M0–M5 acceptance results are recorded in docs/MVP.md and docs/evidence. The M4 overview is [docs/evidence/m4-arena-overview-20261012.jpg](docs/evidence/m4-arena-overview-20261012.jpg). Open `ProjectDescent.rbxlx` in local Studio and start Play to fly. Click the game viewport to activate it; F releases/reacquires the cursor.

## Flight controls

- W/S: forward/back. A/D: strafe. Space/Ctrl: up/down.
- Mouse: pitch/yaw. Q/E: roll.
- R or RESET: return to the safe start. F: release/capture cursor.
- The camera follows ship orientation through complete rotations; there is no fixed gameplay up direction.

FlightConfig and PickupConfig contain shared tuning values. The M3 two-client acceptance passed; four/eight-client scale checks remain deferred. M4 greybox flight/collision and M5 pickup acceptance passed in local Studio. M6 match-loop work is next.
