# Project instructions

## Current scope

- Work only on the current milestone. Do not begin the next milestone until its acceptance gate in docs/ROADMAP.md passes.
- Current sequence: M0 foundation, then M1 Flight Sandbox.
- M0 must contain setup and bootstrapping only. Do not add flight, combat, lobby, matchmaking, progression, or monetization code to M0.
- M1 is complete only when the flight acceptance checks in docs/MVP.md pass in local Roblox Studio.

## Roblox Studio

- Use the locally installed Roblox Studio instance and its built-in Studio MCP connection.
- Do not use the windows-remote Roblox bridge or remote computer-control skill.
- Inspect the open DataModel before changing it. Preserve unrelated places, instances, and local edits.
- Do not publish or upload the experience. Do not insert third-party free models.
- Keep changes small enough to inspect and test in Studio.

## Code and project structure

- Write gameplay code in Luau and use --!strict in maintained modules and scripts.
- Keep server, shared, and client responsibilities in their documented folders.
- The server decides damage, kills, score, pickups, respawns, and match state. Clients send input or intent only.
- Do not add dependencies or frameworks without a documented need.
- Keep documentation in sync with actual DataModel paths and tested behavior.

## Milestone completion

- Run the requested Studio playtest and inspect server/client Output.
- Record screenshots or other acceptance evidence where practical.
- Analyze every warning and error; do not report an acceptance gate as passed without evidence.
- Make a Git commit only after the milestone acceptance gate passes.
- Preserve existing workspace projects and unrelated repository changes.
