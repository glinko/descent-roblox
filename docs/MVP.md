# MVP and milestone evidence

## Current state

- [x] Inspected local Studio connection and identified the open place as the default Place1 Baseplate.
- [x] Confirmed Workspace has Baseplate and SpawnLocation and the initial ReplicatedStorage tree is empty.
- [x] Created standalone project folder and Git repository.
- [x] Created the M0 DataModel folders and no-gameplay bootstrap scripts.
- [x] Connect every documented Script Sync root to this project.
- [x] Save a project copy of the place under this directory and verify reopening it.
- [x] Run and stop a blank M0 playtest.
- [x] Inspect server/client Output and capture the viewport.
- [x] Commit M0 after all preceding checks pass (revision m0-foundation).

## M0 expected output

Expected server message: [Project Descent] M0 server ready (M0)

Expected client message: [Project Descent] M0 client ready (M0)

There must be no gameplay code or gameplay instances beyond the documented empty folders/configuration. Any warning or error must be investigated and recorded.

## M0 evidence — 2026-10-10

Historical initial check. The pending setup described below was completed in the final verification on 2026-10-11.

- Studio: locally connected Place1, started in Play mode and returned to Edit mode.
- Output contained exactly the expected server and client readiness messages shown above; no warning or error was returned.
- Client DataModel showed the player and ClientBootstrap under PlayerScripts.
- Server DataModel showed ServerBootstrap and the empty Services folder.
- Viewport capture m0-blank-playtest showed the default avatar on the preserved Baseplate/SpawnLocation.
- The capture is visible in the current task output; it has not been saved as a project image file.
- Script Sync is not connected, and the place has not been saved under this project directory. M0 therefore remains in progress and is not committed.

### Setup continuation

- Reinspected the local Edit DataModel and confirmed the M0 folders and bootstrap/config instances remain present.
- Copied the existing saved place into snapshots/ProjectDescent-pre-sync.rbxl as a disk checkpoint; it is not the final synced project save.
- Computer Use is installed/enabled, but native window capture and element actions fail. Details and exact errors are recorded in docs/M0_SETUP.md.
- The save/reopen and Script Sync gates remain incomplete; M1 has not started.

## M1 Flight Sandbox acceptance

M0 final acceptance is recorded in [evidence/M0_ACCEPTANCE_20261011.md](evidence/M0_ACCEPTANCE_20261011.md). M1 acceptance and numeric results are recorded in evidence/M1_ACCEPTANCE_20261012.md and evidence/M1_RESULTS_20261012.json.

- [x] Ship spawns with Root, CollisionHull, Visual, and muzzle markers.
- [x] Forward/back, strafe, and vertical translation each work independently.
- [x] Pitch, yaw, and roll each work independently at multiple orientations.
- [x] Acceleration, braking, speed cap, and damping are measured, responsive and tunable; subjective feel remains open to player feedback.
- [x] Camera and crosshair stay readable during full 6DOF rotation.
- [x] Greybox passages and vertical shaft are flyable in both directions.
- [x] Wall contact does not trap, destabilize, or permanently disable the ship.
- [x] Reset/respawn returns the player to a safe state.
- [x] Studio Output contains no unexplained runtime error or warning.
- [x] Capture and document one representative viewport and tuned flight values.

## M2 Combat Sandbox acceptance

- [x] Two test players have distinct firing lanes and can hit each other's ships through the server raycast.
- [x] Server-applied damage updates both the player's health attribute and HUD.
- [x] A lethal hit destroys the target ship, shows the cosmetic explosion, and respawns after the configured delay.
- [x] Spawn protection blocks damage for the configured interval.
- [x] Malformed and out-of-cooldown fire intents are rejected without changing health.
- [x] Wall geometry blocks the laser; self-hits and stale/non-player targets do not apply damage.
- [x] Inspect server and client Output; resolve runtime errors and document any remaining warning.
- [x] Capture the combat HUD and record the verified scenario in a dated evidence file.

M2 acceptance is recorded in [evidence/M2_ACCEPTANCE_20261012.md](evidence/M2_ACCEPTANCE_20261012.md), with damage HUD and spawn-shield captures at [evidence/m2-combat-sandbox-20261012.png](evidence/m2-combat-sandbox-20261012.png) and [evidence/m2-spawn-shield-20261012.png](evidence/m2-spawn-shield-20261012.png).

## M3 Multiplayer foundation acceptance

- [x] The server creates exactly one ship per player and removes the departing player's ship on leave.
- [x] Ship assemblies are explicitly server-owned; clients send bounded, sequenced input snapshots at a limited rate, and the server simulates resulting flight physics.
- [x] A stale sequence is rejected; normal 30 Hz client input moved the ship without rejection. Malformed-payload and burst-rate rejection still need a clean acceptance check.
- [x] Server-owned health, `Alive`, score, kills, deaths, elimination, kill feed and respawn state were observed in the two-client run.
- [x] Two-player Server & Clients scenario passed with no duplicate ships, stale runtime ships, incorrect score, or Project Descent runtime errors.
- [ ] Four-client and eight-client ship count, ownership, movement and cleanup. The owner deferred these scale runs until Windows resources have been cleaned up; the four-client attempt failed with `not enough memory`, and eight clients were not attempted.
- [x] Return Studio to Edit mode and confirm the temporary in-memory M3 diagnostic is absent after restarting the stuck session.
- [x] Save the source place with current M3 services and M4 DataModel; the file on disk contains `FlightService`, `ScoreService`, and `PvPArena`.

M3 two-client acceptance passed. Four/eight-client scale checks remain pending by owner direction. The source place has now been saved with current M3 modules and the M4 arena; the earlier four-client startup failed with `not enough memory`, and eight clients were not attempted. M4 work proceeds while those checks wait; this does not claim the scale gate is complete. See [evidence/M3_ACCEPTANCE_20261012.md](evidence/M3_ACCEPTANCE_20261012.md).

## M4 PvP greybox arena acceptance

- [x] Apply `tools/BuildPvPArena.luau` in the local Edit DataModel; verify it creates `Workspace.Arena.PvPArena` and preserves `FlightSandbox`, Baseplate, and SpawnLocation.
- [x] Builder topology check reports one connected component, 925 interior cells, and valid authored entrances; Studio reports 845 merged wall panels.
- [x] Confirm eight tagged markers have unique indices 1–8 and priority 100.
- [x] Confirm each spawn marker has at least four studs of clearance from generated hull walls.
- [x] One-client smoke test: spawn one server-owned ship, move forward and reverse, climb to the upper central room, descend the central shaft to the reactor level, and enter the lower east tunnel. Health remained 100; the server rejected zero input snapshots.
- [x] Confirm the central, outer, upper, and lower routes, diagonal shortcut, and all five vertical shafts through one-client Studio flight.
- [x] In a two-client test, confirm the server assigns distinct indexed spawn points and creates one alive, server-owned ship per player.
- [x] Verify spawn-protection timing and shield behavior during its active window. Do not run the deferred four/eight-player scale tests.
- [x] Fly the main, upper, and lower loops in both directions; fly the diagonal shortcut in both directions; check wall contact and recovery at several orientations.
- [x] Inspect Studio Output: solo Play emitted the M3 server/client readiness messages only. Record geometry counts.
- [x] Save the current place and confirm the on-disk file contains M4 arena and M3 services.
- [x] Reopen the saved place; capture and review a representative viewport.

M4 acceptance passed in local Studio. The one-client run covered both directions of the main, upper, and lower loops, the diagonal shortcut, and all five vertical shafts. Spawn protection lasted the configured two seconds; wall contacts were recoverable; final Output was clean; and the saved place reopened with its arena and scripts intact. Four/eight-client scale runs remain deferred by owner direction and were not attempted. The measured model bounds are 338 × 178 × 338 studs around the intended 336 × 176 × 336 interior. See [M4_ARENA_LAYOUT.md](M4_ARENA_LAYOUT.md) and [evidence/M4_BUILD_20261012.md](evidence/M4_BUILD_20261012.md).

## M5 Pickup acceptance

- [x] Add five tagged arena spawn markers for Shield, Energy, Laser Upgrade, Missile Pack, and Rapid Fire using shared arena cell offsets.
- [x] Start a one-client local Studio Play session; verify five active server-created visuals, alive ship, 100 hull, zero resources, and the ready messages in Output.
- [x] Send a valid marker index from outside collection range; the server rejects it as too far and leaves all five pickups available.
- [x] Collect Shield once, verify +50 shield, reject duplicate collection, and verify the pickup returns after a one-second temporary test override. Remove the override from the Edit DataModel afterward.
- [x] At maximum shield, verify the no-effect pickup remains available. Confirm 35 incoming damage is absorbed by shield first; remaining damage then reduces hull.
- [x] Collect Energy (+25), Laser Upgrade (+15 damage for 20 seconds), Missile Pack (+3 reserve missiles), and Rapid Fire (0.2-second primary cooldown for 15 seconds); verify server-side effective damage/cooldown and replicated attributes.
- [x] Use the normal reset remote; verify the new ship resets shield, energy, missiles, and timed upgrades, and restores 100 hull.
- [x] Verify HUD resource values, a single active timer, combined timers, and pickup confirmation.
- [x] Remove the five authored tags temporarily in Edit and launch Play; verify the M4 compatibility fallback generates five tagged markers and active visuals. Stop Play and restore all five authored tags.
- [x] Inspect final Play Output; only expected M5 ready messages were present. Stop Play and leave Studio in Edit.
- [ ] Reopen the saved M5 baseline in Studio. The exact pre-M6 M5 place is retained at `../snapshots/ProjectDescent-M5-before-M6-20261012.rbxlx`, but that baseline was not reopened before M6 work began. This is separate from the current M6 place, which the owner confirmed reopening on 2026-10-12 (see M6 acceptance below).

M5 gameplay acceptance passed in local Studio on 2026-10-12. The five tagged markers remain in the saved M6 place, and the pre-M6 snapshot preserves the prior M5 state. The M5 gameplay evidence is in [evidence/M5_PICKUPS_20261012.md](evidence/M5_PICKUPS_20261012.md).

## M6 Anarchy acceptance

- [x] Exactly two local test clients passed the Waiting-to-Active transition.
- [x] Server score-target test reached 20 kills, published the correct winner/Target result, and restarted into round 2 with score, kills, and deaths reset.
- [x] A separate shortened local timer test with two tied players produced a TimeDraw result and restarted; production round duration was restored to 420 seconds in both source and the active Studio DataModel before saving.
- [x] One-client M6 startup smoke showed the match HUD and expected server/client readiness messages; a server-emitted target snapshot rendered the winner, target, and 20-kill result text.
- [x] Remove the temporary Studio-only acceptance probe; verify it is absent from the active DataModel and saved place.
- [x] Save M6 scripts/config/HUD into `ProjectDescent.rbxlx`; verify well-formed XML, preservation of all 1,361 prior instances/referents, three new ModuleScripts, and exact source match for all ten changed/new Luau scripts. Preserve the prior M5 file byte-for-byte.
- [x] The owner reopened the saved M6 place in Studio and confirmed it looked correct on 2026-10-12 (user-reported confirmation).

The target test used a temporary server-side Studio probe to call the same `ScoreService.RecordElimination` method used by authoritative combat, then verified MatchService's target transition and restart. It did not simulate twenty player-fired laser hits. HUD text was checked separately in one-client Play; the two-client visual probe could not start because the test clients failed to join during its timeout. Timeout testing used a temporary 12-second round config to avoid a seven-minute wait; the production 420-second value was restored. The two-client runtime gate passed. Four/eight-client scale checks remain deferred from M3. See [evidence/M6_ANARCHY_20261012.md](evidence/M6_ANARCHY_20261012.md).

## Evidence log

| Milestone | Place/source revision | Scenario | Output and result | Evidence |
|---|---|---|---|---|
| M0 | m0-foundation | Save/reopen, bidirectional sync, blank start/stop | Passed; two readiness messages, no warnings/errors | evidence/M0_ACCEPTANCE_20261011.md; viewport image |
| M1 | m1-flight-sandbox | Axes, full turns, reversible route, collision recovery, devices and reset | Passed in local Studio; clean final Output | evidence/M1_ACCEPTANCE_20261012.md; M1_RESULTS_20261012.json; viewport |
| M2 | working tree before commit | Two-client laser damage, cooldown/malformed rejection, wall blocking, death, shield and respawn | Passed in local Server & Clients; server Output clean; built-in offline-client warning recorded | evidence/M2_ACCEPTANCE_20261012.md; m2-combat-sandbox-20261012.png |
| M3 | saved project place and uncommitted source tree | Two-client authoritative movement/combat, replicated score/respawn, disconnect cleanup; four-client scale attempt | Two-client gate passed. Four-client startup hit the 8 GB machine's memory limit; eight-client run pending. Place save complete; commit and scale checks remain open. | evidence/M3_ACCEPTANCE_20261012.md |
| M4 | saved and reopened `ProjectDescent.rbxlx` | Generate arena; fly all loops, shafts, and diagonal in both directions; check protection, collisions, visuals, and two-client spawn assignment | Passed locally: 925 cells, 845 walls, 8 indexed spawns; route, collision, 2-second shield, save/reopen, and Output checks passed. Four/eight-client tests remain deferred. | evidence/M4_BUILD_20261012.md; evidence/m4-arena-overview-20261012.jpg |
| M5 | saved M5 snapshot; current place advanced to M6 | Five pickup types, invalid distance, one-time collection, effects, respawn, reset, and fallback markers | One-client gameplay gate passed; M5 saved-place reopen remains pending. Four/eight-client tests remain deferred. | evidence/M5_PICKUPS_20261012.md; ../snapshots/ProjectDescent-M5-before-M6-20261012.rbxlx |
| M6 | saved `ProjectDescent.rbxlx`; 2 clients | Target at 20 server-recorded kills; timeout tie; result presentation; stat reset and automatic restart | Runtime gate passed. XML/source consistency verified; owner confirmed the place reopened correctly. Four/eight-client tests remain deferred. | evidence/M6_ANARCHY_20261012.md |
| M8 | saved `ProjectDescent.rbxlx`; one-client accelerated Studio harness | Active → Warning → Escape → Results; real exit touch, escape/survival awards, reactor death, respawn block, restart/reset; production-config briefing smoke | Phase-flow gate passed; production timers and 2-player minimum restored; saved XML/source consistency verified. The +100 kill award was not isolated in the M8 runtime harness. M8 was not tested with two concurrent clients; M3 four/eight-client tests remain deferred. | [evidence/M8_MELTDOWN_20261012.md](evidence/M8_MELTDOWN_20261012.md) |

## M7 Readability and closed test

- [x] First-run briefing explains keyboard/mouse flight, cursor capture, hull/shield, pickup collection, score target, timer, and the current missile limitation; H opens/closes it.
- [x] In a two-client local Studio session, a server-raycast hit reduced the target's hull from 100 to 65; the shooter received `HitConfirm` with its marker visible, and the target received `HullHit` with its `HULL HIT` notice visible.
- [x] In the Studio capture, hull, resource bar, scoreboard, match text, controls, and briefing were legible without overlap in the measured viewport.
- [x] Capture before/after scene-performance snapshots with SceneAnalysisService and record the measured viewport and counts.
- [x] Author and import original laser/hit/shield/hull WAV cues, record their Roblox asset IDs, and wire playback. All four loaded and emitted Played/Ended once in a solo server-event probe; the shooter-side shot/hit-confirm cues and target hull-hit cue also played during the two-client hit path.
- [x] Save the M7 DataModel into `ProjectDescent.rbxlx`; all nine changed/new sources match the saved XML and no temporary test fixture remains.
- [x] The owner confirmed the uncoached participant walkthrough and human listening check passed on 2026-10-12; the checklist records the sign-off. Detailed tester comments/device information were not supplied.
- [ ] Keep four/eight-client M3 scale checks deferred until the owner frees Windows resources.

The M7 implementation and measured baseline are recorded in [evidence/M7_READABILITY_20261012.md](evidence/M7_READABILITY_20261012.md). The two-client server damage and shooter/target feedback path passed after reboot. The owner confirmed the uncoached closed-test and human listening checks passed. The original audio assets are imported and connected. Four/eight-client M3 scale checks remain deferred and are not part of the M7 gate.

## M8 Meltdown

- [x] Keep gameplay constants centralized in `MatchConfig`: seven-minute combat, ten-second reactor warning, 45-second escape, kill/escape/first-escape/survival points.
- [x] Add original neon exit geometry to the reactor landmark and wire the server-side touch trigger.
- [x] Publish `Warning` and `Escape` phases/countdowns in the server snapshot; keep firing and pickup collection active and disable manual reset.
- [x] Validate escapes from the live ship, alive state, phase, and server-observed exit bounds; award first escape once.
- [x] Wire server-authoritative +100 kill, +300 escape, +200 first escape, and +100 survival awards; missed escapees are eliminated without a Results-phase respawn.
- [x] Run a short-duration local Studio playtest through Active → Warning → Escape → Results, verify the gate opens, escape/survival awards, missed-escape death, winner, restart, and inspect server/client Output. The M8 harness did not isolate a player kill or its +100 award.
- [x] Save the production-tuned place and verify source/DataModel consistency. Keep M3 four/eight-client tests deferred.

M8 phase-flow acceptance passed in local Studio with an accelerated, one-client server harness; the harness temporarily allowed one pilot and shortened timers, then restored the production configuration before saving. The escape branch exercised the real server `Touched` path and produced 600 total points (+300 escape, +200 first escape, +100 survival); the missed-escape branch recorded a reactor death, blocked respawn, and verified round restart/reset. Warning and escape HUD states and exit colors were inspected, and Output contained only expected service-ready messages. A production-config single-client smoke remained correctly at `WAITING FOR PILOTS • 1 / 2` and displayed the updated Meltdown briefing. The saved XML is well formed with 1,378 instances and one `MeltdownExit`; the changed M8 script sources match disk source after normalizing the serializer's trailing newline. This was not a two-client M8 match test. The owner-deferred M3 four/eight-client runs were not attempted. See [evidence/M8_MELTDOWN_20261012.md](evidence/M8_MELTDOWN_20261012.md).

## Laser rate and heat follow-up — 2026-10-12

- [x] Schedule the base laser on the server at 10 shots/second; keep Rapid Fire at twice that rate.
- [x] Track continuous-fire heat, proportional early-release cooling, and a fixed full-overheat lock on the server; show the phase and heat bar in the HUD and explain the controls in the briefing.
- [x] Compare 5/5/10 seconds with 3/3/6 seconds in solo Studio Play. The 5-second run accepted 50 shots across the burst and entered a 10-second lock; the 3-second run accepted 30 shots before the lock, then automatically resumed while still held.
- [x] Verify early-release cooling against the heat fraction and restore production match settings (2-player minimum, five-second ready countdown).

The selected setting is 3 seconds to overheat, cooling duration heatFraction × 3 seconds, and a six-second full-overheat lock. In the measured early-release run, server heat was 0.6062 and cooling duration was 1.8187 s, exactly proportional; the HUD showed about 59% heat and 1.8 seconds remaining. Solo Studio timing and automatic-resume evidence is in [evidence/M2_LASER_HEAT_20261012.md](evidence/M2_LASER_HEAT_20261012.md). This checks timing and resumption, not multiplayer damage balance or subjective weapon feel; four/eight-player scale tests remain deferred.
