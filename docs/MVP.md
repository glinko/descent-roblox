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

## Evidence log

| Milestone | Place/source revision | Scenario | Output and result | Evidence |
|---|---|---|---|---|
| M0 | m0-foundation | Save/reopen, bidirectional sync, blank start/stop | Passed; two readiness messages, no warnings/errors | evidence/M0_ACCEPTANCE_20261011.md; viewport image |
| M1 | m1-flight-sandbox | Axes, full turns, reversible route, collision recovery, devices and reset | Passed in local Studio; clean final Output | evidence/M1_ACCEPTANCE_20261012.md; M1_RESULTS_20261012.json; viewport |
| M2 | working tree before commit | Two-client laser damage, cooldown/malformed rejection, wall blocking, death, shield and respawn | Passed in local Server & Clients; server Output clean; built-in offline-client warning recorded | evidence/M2_ACCEPTANCE_20261012.md; m2-combat-sandbox-20261012.png |
