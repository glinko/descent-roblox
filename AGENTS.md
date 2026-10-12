# Project instructions

## Current scope

- Work only on the active milestone; do not advance until its acceptance gate passes unless the owner explicitly changes scope. M5 runtime acceptance passed; save/reopen the active place before starting M6.
- Current sequence: M0 foundation, M1 Flight Sandbox, M2 Combat Sandbox, M3 Multiplayer foundation, M4 PvP greybox arena, M5 pickups, then M6 match loop.
- M3 two-client acceptance passed. The owner deferred four/eight-client scale runs until Windows resources are cleaned up; keep those checks pending. M5 pickup acceptance passed in Studio, but its place-file save/reopen check remains pending.
- M0 must contain setup and bootstrapping only. Do not add flight, combat, lobby, matchmaking, progression, or monetization code to M0.
- M1 is complete only when the flight acceptance checks in docs/MVP.md pass in local Roblox Studio.
- M2 is complete only when two local test players can damage, kill, and respawn through the server and malformed/cooldown fire requests are rejected.
- Do not report M3 four/eight-client checks as passed until they are run after the owner frees Windows resources.

## Roblox Studio

- Use the locally installed Roblox Studio instance. Prefer its built-in Studio MCP connection for DataModel, script, and playtest operations.
- Studio MCP is the preferred path, not a hard requirement. If it is unavailable, unresponsive, reports contradictory state, or blocks necessary work, use available Windows computer-control tools, including the Windows remote bridge when needed, to inspect and operate the locally installed Roblox Studio and recover or restart it. Before terminating processes, identify the Studio parent and its test children; avoid unrelated processes.
- Inspect the open DataModel before changing it. Preserve unrelated places, instances, and local edits.
- Do not publish or upload the experience. Do not insert third-party free models.
- Keep changes small enough to inspect and test in Studio.

## Code and project structure

- Write gameplay code in Luau and use --!strict in maintained modules and scripts.
- Keep server, shared, and client responsibilities in their documented folders.
- The server decides damage, kills, score, pickups, respawns, and match state. Clients send input or intent only.
- M2 fire requests may contain only an aim direction. The server derives the muzzle, validates aim/cooldown/alive state, raycasts, and applies damage.
- Do not add dependencies or frameworks without a documented need.
- Keep documentation in sync with actual DataModel paths and tested behavior.

## Milestone completion

- Run the requested Studio playtest and inspect server/client Output.
- Record screenshots or other acceptance evidence where practical.
- Analyze every warning and error; do not report an acceptance gate as passed without evidence.
- Make a Git commit only after the milestone acceptance gate passes.
- Preserve existing workspace projects and unrelated repository changes.
