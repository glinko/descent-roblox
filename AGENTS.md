# Project instructions

## DEATHSEND on unity/deathsend

- The owner chose Unity for DEATHSEND on PC. Start with `docs/UNITY_ROADMAP.md`, `docs/DEATHSEND.md` and `docs/DEATHSEND_TESTS.md`. Single-player first. Preserve the Roblox place, Luau and original GLBs. The Roblox instructions below apply to work on the Roblox version.
- From the root run `git lfs pull` and `python -B tools/StageFlight.py` before importing the `Unity` folder. Keep stable meta GUIDs. Use `Unity/Assets/Deathsend/Core` for simulation and `View` for presentation. Keep QA profiles separate.
- Run `dotnet run --project Checks -c Release` and both Unity verification paths in the guide. Distinguish compilation, simulation, Editor Play and Windows Player results.

## Historical Roblox scope

- Owner request (2026-10-20): transfer the current game to another development computer through private GitHub repository `glinko/descent-roblox`. The canonical entry point is root `ProjectDescent.rbxlx`; keep its saved scripts identical to `src`. Large place/GLB files use Git LFS. Fresh five-airframe 16–18k candidates live in `assets/incoming/fleet-lowpoly-20261015` and are NOT installed into the current fleet. See `docs/TRANSFER.md` and `docs/IMPLEMENTATION_HANDOFF.md`. Preserve existing local snapshots; ignore new snapshots in Git. This transfer does not authorize publishing the Roblox experience.

- Latest owner request (2026-10-15): replace the intact Brood Talon visual with the owner-generated Roblox-ready low-poly asset at `assets/fleet/BroodTalon_LowPoly_Roblox.glb` / `rbxassetid://96869304530067`. Keep the 6-stud flight hull and gameplay stats unchanged. Its fracture package was not supplied, so retain the existing Sharp Brood wreckage until a matching set is available. Do not publish the experience. See `docs/FLEET.md`.

- Latest owner request (2026-10-14): replace all five ships and 44 fragments with Descent_Sharp_Assets/Release. Intact_Sharp supersedes Intact_REFERENCE. Preserve supplied split normals and original UVs. Use separate intact/wreckage published PBR maps; upload these owner-provided assets to the signed-in inventory is explicitly authorized. Do not publish the experience. No 512 color reduction for this fleet. See docs/SHARP_ASSETS.md.

- The owner authorized the five-airframe Blender destruction release from PC 192.168.88.122 on 2026-10-14: update Striker/Brood, add Tideborne Hunter/Venom Crest/Aether Sphere, all 44 closed fragments, collision proxies and nine flipbooks. Keep 35 damage, flight/hull/match rules, server-authoritative death and local bounded cosmetic debris. No publication. Missile-impact presentation is included; missile gameplay remains the separate planned weapon work. See docs/SHIP_DESTRUCTION.md. Historical first release used repaired intact references; the latest Sharp request above supersedes that choice.

- Earlier fleet integration used Striker and the regenerated Brood_Talon_Simple export. Both have now been superseded by the repaired Blender intact references in the five-airframe destruction release. These choices remain cosmetic with identical flight/hull/weapon stats. Do not publish. Original GLBs and historical FleetData stay preserved. The complete canonical Place and generated DestructionData modules are saved locally. See docs/FLEET.md.

- The owner authorized a local hangar/lobby on 2026-10-14 using supplied backgrounds and UI references. Add real ship and cosmetic pilot previews, separate equipment/upgrade views, settings and server-verified launch/readiness. Future missiles, teleport, traps and persistent upgrades must remain clearly marked as planned. Preserve 35 damage and existing arena/match rules. Do not publish.

- The owner authorized the 2026-10-13 design improvement pass. Keep PrimaryDamage at 35 and the existing +15 laser upgrade. Implement pickup/spawn corrections, station readability, combat HUD/settings/feedback, and checkpoint survival correctness. Retain combat after escape and the 20-kill combat target; once Warning starts, let the escape finale finish.

- Work only on the active milestone; do not advance until its acceptance gate passes unless the owner explicitly changes scope. M6 runtime acceptance passed, and the owner confirmed reopening and checking the saved place on 2026-10-12. M7 closed-test and human-listening checks were confirmed complete by the owner on 2026-10-12; M8 Meltdown is active.
- Current sequence: M0 foundation, M1 Flight Sandbox, M2 Combat Sandbox, M3 Multiplayer foundation, M4 PvP greybox arena, M5 pickups, M6 match loop, M7 readability and closed test, then M8 Meltdown.
- M3 two-client acceptance passed. The owner deferred four/eight-client scale runs until Windows resources are cleaned up; keep those checks pending and do not start them without a new request.
- M0 must contain setup and bootstrapping only. Do not add flight, combat, lobby, matchmaking, progression, or monetization code to M0.
- M1 is complete only when the flight acceptance checks in docs/MVP.md pass in local Roblox Studio.
- M2 is complete only when two local test players can damage, kill, and respawn through the server and malformed/cooldown fire requests are rejected.
- Do not report M3 four/eight-client checks as passed until they are run after the owner frees Windows resources.
- M7 includes the first-run briefing, readable HUD, confirmed-hit/incoming-damage feedback, a scene-performance pass, and a closed-test checklist. Do not claim the closed-test exit gate without an uncoached tester confirming controls, health, score, and round state.
- M8 adds the warning, timed escape phase, discoverable server-verified reactor exit, and server-awarded escape/survival scoring. Preserve the kill target and keep combat available during warning and escape.
- Do not publish or upload the experience. The owner authorized downloading and integrating selected third-party sci-fi 3D models on 2026-10-13. Use verified author-supplied CC0 geometry, record source/license, and preserve gameplay collision dimensions. This authorization is for models; it does not authorize new gameplay systems or third-party executable scripts.
- The owner also explicitly requested and supplied iedalton's SciFi Reactor Core GLB (Sketchfab b3fe00d6b73841a0b6b3a288efc03668), CC BY 4.0. Integrate that exact reactor with accessible author/source/license credits and modification notice; preserve the Meltdown exit and gameplay collision layout.

## Roblox Studio

- The owner authorized triple plasma nozzle/trail effects and a wall-mounted, doubled, glowing reactor with solid collision on 2026-10-13. Add simple reactor collision proxies while retaining hull walls, exits, spawn/pickup access and 35 damage. Homing three-missile volleys are the next design step; do not enable them as part of this visual/collision pass.

- The owner supplied Spaceship by Darren McNerney 3D (Sketchfab 70e786969e70447c86bc4168df8ccbcd), CC BY 4.0, and requested it as the default ship. Integrate that exact model, retain attribution, and preserve the flight hull and combat rules.

- Use the locally installed Roblox Studio instance. Prefer its built-in Studio MCP connection for DataModel, script, and playtest operations.
- Studio MCP is the preferred path, not a hard requirement. If it is unavailable, unresponsive, reports contradictory state, or blocks necessary work, use available Windows computer-control tools, including the Windows remote bridge when needed, to inspect and operate the locally installed Roblox Studio and recover or restart it. Before terminating processes, identify the Studio parent and its test children; avoid unrelated processes.
- Inspect the open DataModel before changing it. Preserve unrelated places, instances, and local edits.
- Do not publish or upload the experience. Import only selected licensed geometry under the owner's 2026-10-13 authorization; do not import Toolbox scripts.
- Keep changes small enough to inspect and test in Studio.

## Code and project structure

- Write gameplay code in Luau and use --!strict in maintained modules and scripts.
- Keep server, shared, and client responsibilities in their documented folders.
- The server decides damage, kills, score, pickups, respawns, and match state. Clients send input or intent only.
- M2 fire requests may contain only an aim direction. The server derives the muzzle, validates aim/cooldown/alive state, raycasts, and applies damage.
- Do not add dependencies or frameworks without a documented need.
- Keep documentation in sync with actual DataModel paths and tested behavior.
- Script Sync can create a controller when its source file is written. Inspect the Studio path before creating it through MCP; do not insert a second copy into an already synchronized script. Check canonical disk and Studio sources before saving or starting a test.

## Milestone completion

- Run the requested Studio playtest and inspect server/client Output.
- Record screenshots or other acceptance evidence where practical.
- Analyze every warning and error; do not report an acceptance gate as passed without evidence.
- Make a Git commit only after the milestone acceptance gate passes.
- Preserve existing workspace projects and unrelated repository changes.
