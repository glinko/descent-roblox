# Development roadmap

Each milestone has a concrete exit gate. Keep the work inside the current milestone until its gate passes in the local Roblox Studio place. A planned milestone is not considered implemented or verified.

## M0 — Project foundation

**Goal:** establish a safe, reproducible Studio and source baseline without gameplay.

**Deliverables**

- Standalone Git repository and project instructions.
- Project brief, architecture, flight, network, game design, and MVP documentation.
- Shared, server, and client source roots with --!strict bootstrap/config scripts.
- Matching, minimal DataModel folders and bootstrap instances in Studio.
- Script Sync connected between the documented roots and local source files.
- The active place saved into this project directory without changing the unrelated starter place.
- A blank M0 playtest with server/client bootstrap messages and no unexplained errors or warnings.

**Exit gate**

1. Git status contains only the intended project files.
2. All Script Sync roots point to this project.
3. The saved place reopens with the same project structure.
4. Start and stop Play succeeds.
5. Studio Output has the expected bootstrap messages and no unexplained errors or warnings.
6. M0 evidence is recorded in docs/MVP.md; then commit the milestone.

## M1 — Flight Sandbox

**Goal:** prove that piloting is clear, responsive, and enjoyable before adding combat.

**Deliverables**

- Spawn one custom ship model with a Root assembly, collision hull, placeholder visual, and muzzle markers reserved for later use.
- Six-axis translation and full pitch/yaw/roll rotation.
- Arcade acceleration, braking, speed caps, and damping.
- Collision response that lets the ship navigate enclosed geometry without tunneling or becoming trapped.
- Ship-relative camera, stable crosshair, and simple movement/debug HUD.
- Death/reset and respawn at a safe spawn point.
- Greybox room, linked horizontal tunnels, and vertical shaft with multiple routes.
- Tunable values in shared configuration rather than scattered constants.

**Acceptance checks**

- Confirm each translation axis independently, including reversal and braking.
- Confirm pitch, yaw, and roll remain controllable at different ship orientations.
- Fly through the complete greybox route in both directions without camera inversion or input lock.
- Hit walls at low and high speed; verify the ship remains controllable and can recover.
- Respawn and repeat the route several times.
- Inspect server and client Output; resolve runtime errors and document any remaining warning.
- Capture a viewport image showing the sandbox and record tuned values in docs/FLIGHT_MODEL.md.

No weapons, damage, pickups, matchmaking, or progression are part of M1.

## M2 — Combat sandbox

**Goal:** add a small authoritative combat loop to the verified flight slice.

**Deliverables**

- Health and a single primary laser.
- Client sends a fire intent; server checks alive state, cooldown, origin, aim plausibility, and performs the raycast.
- Server applies damage and decides death; client presents simple impact/death effects.
- Respawn and short spawn protection.

**Exit gate:** two test players can fire, hit, take server-applied damage, die, and respawn; malformed or out-of-cooldown fire intents are rejected.

**M2 acceptance:** passed in local Roblox Studio Server & Clients on 2026-10-12. See [evidence/M2_ACCEPTANCE_20261012.md](evidence/M2_ACCEPTANCE_20261012.md).

## M3 — Multiplayer foundation

**Goal:** make ships and their state behave correctly for 2–8 players.

**Deliverables**

- Per-player ship creation and cleanup on join/leave.
- Replicated flight and health state with validated input rates.
- Clear client/server ownership rules for assemblies and collision.
- Score, kill, death, and respawn replication.

**Exit gate:** Studio Server & Clients runs a two-player scenario without duplicate ships, stale instances, incorrect score, or server/client runtime errors. Increase to four and then eight only after the two-player gate passes.

**M3 status:** two-client acceptance passed in local Studio on 2026-10-12. The owner deferred four- and eight-client scale runs until Windows resources have been cleaned up; the earlier four-client attempt failed with `not enough memory`, and eight clients were not attempted. Those checks remain pending and are not reported as passed. Studio was recovered from the stuck Play session and is now in Edit. M3 source was restored and saved with the current place; the owner explicitly authorized beginning M4 while scale checks wait. See [evidence/M3_ACCEPTANCE_20261012.md](evidence/M3_ACCEPTANCE_20261012.md).

## M4 — PvP greybox arena

**Goal:** build a compact, legible map that supports pursuit and escape in 6DOF.

**Deliverables**

- Central room, side rooms, horizontal and diagonal tunnels, vertical shafts, upper and lower routes, and a reactor-like landmark.
- Multiple route choices through important zones; reduce forced dead ends.
- Spawn points and collision tested from several orientations.
- Map dimensions and sightlines tuned with multiplayer playtests.

**Exit gate:** players can navigate the full loop, recognize major landmarks, and find more than one route out of each central combat area.

**Implementation status:** M4 acceptance passed in local Studio on 2026-10-12. The saved and reopened place contains a connected arena with 925 interior cells, 845 merged wall panels, eight indexed spawn markers, and the reactor landmark; the M1 sandbox, Baseplate, and SpawnLocation remain present. A one-client flight run traversed the main, upper, and lower loops and diagonal shortcut in both directions, and tested all five vertical shafts upward and downward. Wall contacts were recoverable, spawn protection matched its configured two-second interval, and a separate two-client run assigned distinct spawn markers. Final Play Output contained only the expected M3 readiness messages. A viewport overview is saved at [evidence/m4-arena-overview-20261012.jpg](evidence/m4-arena-overview-20261012.jpg). The owner-deferred four/eight-client scale tests remain open from M3; they were not run. See [M4_ARENA_LAYOUT.md](M4_ARENA_LAYOUT.md) and [evidence/M4_BUILD_20261012.md](evidence/M4_BUILD_20261012.md). M5 pickups are next.

## M5 — Pickups

**Goal:** add a small set of map pickups with server-controlled collection.

**Initial set:** Shield, Energy, Laser Upgrade, Missile Pack, Rapid Fire.

**Deliverables**

- Spawn markers discovered by CollectionService tags or documented attributes.
- Server validates distance, availability, cooldown, and effect.
- Replicated pickup visuals and respawn timing.

**Exit gate:** each pickup can be collected once per availability window, applies only its intended effect, and cannot be duplicated by repeated or remote client requests.

**Implementation status:** M5 runtime acceptance passed in one-client local Studio on 2026-10-12. All five effects, server-side distance/rate checks, one-time availability, timed respawn, HUD state, and clean game Output were verified. A byte-for-byte M5 place snapshot is preserved at `../snapshots/ProjectDescent-M5-before-M6-20261012.rbxlx`; its reopen check was not completed before work moved to M6. The current `ProjectDescent.rbxlx` contains the M6 update and retains the five tagged pickup markers. See [evidence/M5_PICKUPS_20261012.md](evidence/M5_PICKUPS_20261012.md) and [evidence/M6_ANARCHY_20261012.md](evidence/M6_ANARCHY_20261012.md). The M3 four/eight-client checks remain deferred and were not run.

## M6 — Anarchy match loop

**Goal:** deliver the first complete playable mode.

**Rules:** 2–8 players, seven-minute rounds, first to 20 kills wins, otherwise most kills at timeout, three-second respawn, brief spawn protection.

**Deliverables**

- Waiting/active/results state machine, timer, scoreboard, end-of-round results, and automatic restart.
- Deterministic tie behavior and handling for disconnects or too few players.

**Exit gate:** a full local multiplayer round can start, score, end by target or timer, present a result, and restart without stale state.

**Implementation status:** M6 runtime acceptance passed locally with exactly two test clients. The score-target branch ended at 20 server-recorded kills, published the correct winner result, restarted, and reset round stats. A separate shortened local timer run ended in a deterministic draw and restarted; the production timer is restored to 420 seconds. The result HUD text was verified separately in one-client Play with a server-emitted test snapshot; a two-client visual acknowledgement attempt did not start because its clients failed to join in the probe window. The saved place passed XML/source consistency checks and the owner confirmed it reopened and looked correct on 2026-10-12. The M5 file remains a byte-for-byte backup. The owner-deferred four/eight-client scale checks remain open and were not run. See [evidence/M6_ANARCHY_20261012.md](evidence/M6_ANARCHY_20261012.md).

## M7 — Readability and closed test

**Goal:** make the existing loop understandable and comfortable to play.

**Deliverables:** original sounds and effects, hit and damage feedback, accessibility/readability pass, basic onboarding, performance pass, and a closed test checklist.

**Exit gate:** test players can understand controls, health, score, and round state without developer explanation; record issues and prioritize only those that block play.

**Implementation status:** M7 acceptance passed locally. The first-run briefing, readable HUD, hit/damage indicators, and four original audio cues are connected. After reboot, a two-client local Studio session verified an accepted server-raycast hit: server hull health fell from 100 to 65; the shooter received a visible `HitConfirm`; the target received a visible `HULL HIT`; and the corresponding cues played. The owner confirmed the uncoached walkthrough and human listening check passed on 2026-10-12. Detailed participant notes were not supplied. The measured arena view had 1,394 triangles and 8 draw calls with 1,227 arena Parts; counts are view-dependent. Four/eight-client M3 scale checks remain deferred and were not required for M7. See [M7 two-client evidence](evidence/M7_TWO_CLIENT_20261012.md), [M7 audio evidence](evidence/M7_AUDIO_20261012.md), and the [closed-test checklist](M7_CLOSED_TEST_CHECKLIST.md).

## M8 — Meltdown mode

**Goal:** add an original escape phase on top of the proven arena systems.

**Deliverables:** reactor warning, timed escape phase, discoverable exit, score for kills and escape/survival, and round results.

**Exit gate:** a complete match includes a readable transition from combat to escape and server-verified end conditions.

**Acceptance details:** keep combat live during a configurable reactor warning and the 45-second escape window. A player must fly through the arena's reactor exit while alive; the server derives the ship and checks the live phase and exit distance. Award +100 per kill, +300 for a successful escape, +200 to the first escaper, and +100 to each escaped pilot who survives until the window closes. The server resolves final results from replicated score/kills and resets escape state for the next round.

**Implementation status:** the M8 phase-flow gate passed in local Studio using an accelerated one-client server harness. It exercised Active → Warning → Escape → Results, the server's actual exit `Touched` path, escape/first-escape/survival awards, missed-escape elimination, Results-phase respawn blocking, and round restart/reset. Warning and Escape HUD states, exit colors, and expected Output messages were checked. A production-config single-client smoke stayed in Waiting at 1/2 pilots and displayed the current briefing. Temporary test settings were restored; `ProjectDescent.rbxlx` was saved and its XML/source contents checked. M8 did not receive a two-client end-to-end run; M3 four/eight-client scale checks remain deferred by owner direction. See [M8 evidence](evidence/M8_MELTDOWN_20261012.md).

## Design improvement pass — 2026-10-13

Implemented and saved: corrected pickup coordinates, three active pickups, safer spawn/respawn selection, original station readability accents, a more visible ship, compact HUD and Tab scoreboard, H briefing/P local settings, immediate shot audio, bounded cosmetic pools, escape navigation and continuous same-life survival eligibility. Base damage 35 and +15 upgrade were explicitly retained by the owner.

Technical checks passed in local Studio: a complete two-client intent/damage/escape scenario, a separate one-client physical pickup route, three desktop viewport inspections, and all 34 saved-source comparisons. The saved place has no test fixtures or temporary timer values. See [DESIGN_IMPLEMENTATION_20261013.md](DESIGN_IMPLEMENTATION_20261013.md). Four/eight-client scale runs remain deferred; uncoached feedback on the new landmarks and a matched render-performance comparison remain follow-ups.

## Future cosmetics and monetization

The owner requested a local hangar on 2026-10-14. It includes the supplied
backgrounds, a real ship preview, cosmetic pilot palette, equipment and future
upgrade views, existing settings/help/credits, and server-controlled launch and
return. This UI slice does not enable missiles, teleports, traps, persistent
progression or purchases. Read [HANGAR.md](HANGAR.md) and its acceptance evidence.

The next requested weapon slice is a three-missile homing salvo on right click,
using +3 Missile Pack pickups and controlled weaving. It is designed in
[HOMING_MISSILES.md](HOMING_MISSILES.md), and is not yet enabled or implemented.

Only consider progression or monetization after the core mode has been playtested. Keep competitive power out of paid advantages. This work is outside the current M0/M1 scope.

## Verification policy

For each milestone, record the Studio version/place state where relevant, exact playtest scenario, Output result, screenshot or other evidence, known warnings, and commit hash. Do not mark a milestone complete based on code inspection alone.
