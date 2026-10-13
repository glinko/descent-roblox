# Architecture

## Principles

- Roblox Studio is the editor and runtime authority for the DataModel and scene.
- Luau files live under src and are synchronized with Studio Script Sync.
- Keep dependencies plain: ModuleScripts, small service modules, and explicit interfaces.
- Shared modules define configuration and data contracts; they do not make server decisions.
- Client code handles input and presentation. Server services validate and decide gameplay outcomes.
- Do not build a generic framework before the game needs it.

## Intended DataModel

ReplicatedStorage

- Shared
  - Config
  - Types
  - Math
  - Weapons
  - Net
- Remotes

ServerScriptService

- ServerBootstrap
- Services
  - ShipService
  - CombatService
  - MatchService
  - SpawnService
  - PickupService
  - ScoreService
  - AntiCheatService

ServerStorage

- Ships
- Weapons
- Pickups
- Maps

StarterPlayer/StarterPlayerScripts

- ClientBootstrap
- Controllers
  - InputController
  - FlightController
  - CameraController
  - WeaponController
  - HUDController
  - AudioController
  - FXController

Workspace

- Arena
- Ships
- Projectiles
- Runtime

Preserve the M1 sandbox and starter scene. M4 adds the separately named `Workspace.Arena.PvPArena`; M5 places tagged pickup markers inside that arena and creates its replicated visuals under `Workspace.Runtime.Pickups`.

## Source-to-DataModel mapping

- src/shared maps to ReplicatedStorage/Shared.
- src/server/Services maps to ServerScriptService/Services.
- src/server/ServerBootstrap.server.luau maps to ServerScriptService/ServerBootstrap as an individual synced script.
- src/client/Controllers maps to StarterPlayer/StarterPlayerScripts/Controllers.
- src/client/ClientBootstrap.local.luau maps to StarterPlayer/StarterPlayerScripts/ClientBootstrap as an individual synced script.

Roblox Script Sync supports syncing a folder or an individual script. Folder roots sync child script/folder structure, which keeps non-code scene objects out of the synced source tree.

## Startup

M0 bootstraps are preserved in Git tag m0-foundation. M3 starts ScoreService and FlightService before ShipService and CombatService on the server; M6 starts MatchService after those dependencies. FlightService owns the ship assemblies and simulates validated input on the server. The client FlightController samples controls and sends sequenced input snapshots; it does not write force, angular velocity, or assembly position. CameraController follows replicated physics. HUDController displays server-published score, kills and deaths, while MatchHUDController displays the server's round snapshot. Modules have explicit Start/Attach interfaces; bootstrap code only wires them together.

## Implemented M1 slice

- Shared.Config: ProjectConfig and FlightConfig. Shared.Math: FlightMath for vector clamping, finite checks and bounded acceleration steps.
- Server Services: SpawnService discovers FlightSpawn tags; ShipService builds the original welded ship, assigns ownership/replication focus, handles server reset and out-of-bounds recovery, and removes disconnected players' runtime ships.
- Client Controllers: input capture and axis mapping; physical acceleration/rotation; ship-relative camera with wall clearance; crosshair, speed/status and reset UI.
- Workspace.Arena.FlightSandbox: a persistent original greybox, four room/shaft markers, two horizontal corridors and two vertical shafts forming a reversible loop. The original starter baseplate/spawn are retained outside the sandbox.
- Ship Root and its attachments/constraints are generated at runtime. Visual geometry has no collision; CollisionHull is a frictionless ball. No Humanoid is created.
- Studio-only acceptance LocalScripts are installed into the Client DataModel during Play and are not part of StarterPlayer or the saved place. The test override in InputController rejects non-Studio calls and exposes no network endpoint.

## Implemented M2 slice

- Shared.Config.CombatConfig holds hull health, laser damage/fire rate/heat and recovery timings/range/aim limit, spawn shield, respawn delay, and multiplayer test spacing.
- Server Services.CombatService accepts normalized aim updates and trigger release from FirePrimary, then schedules shots at the server-owned cadence. It derives the muzzle from the current ship, validates alive state and aim, performs the raycast, and updates server-owned player health. A hit on world geometry blocks damage. Studio-only shot and interval counters expose timing evidence.
- ShipService owns `Health`, `MaxHealth`, `Alive`, and `SpawnProtected`; a short ForceField bubble and HUD status show spawn protection. It destroys an eliminated ship and schedules its respawn. Reset requests cannot override a death timer.
- WeaponController sends camera aim intent immediately and at the configured cadence while left mouse is held; an empty `FirePrimary` event marks release. CombatService schedules base laser shots at 10/sec, tracks heat and early-release cooling on the server, and applies Rapid Fire's higher cadence without trusting client shot timing. The HUD renders replicated heat and recovery. CombatFXController draws local impact and explosion effects; the server's short tracer replicates to clients. The HUD reads replicated health attributes.
- AudioController keeps four reusable client-local Sound objects under `SoundService.ProjectDescentAudio`. Original audio asset IDs and volumes live in Shared/Config/AudioConfig. Accepted shots, confirmed hits, and incoming shield/hull damage use server-originated CombatFX messages; audio loading runs separately from controller startup.
- No score, kill attribution, pickups, match loop, or server-authoritative ship movement is part of M2.

## Implemented M3 slice

- `ShipService` explicitly sets each ship assembly's network owner to the server with `SetNetworkOwner(nil)` and preserves `Player.ReplicationFocus`. Ships and health/alive attributes remain server-created and are cleaned up on `PlayerRemoving`.
- `FlightService` receives `ShipInput` as an `UnreliableRemoteEvent` at a client target rate of 30 snapshots/s. It checks a token-bucket rate, strictly increasing sequence, finite bounded translation/rotation, alive state, and the current server ship before accepting controls. It applies the M1 acceleration, damping, rotation and wall-sweep logic to server-owned assemblies. Inputs expire after 0.2 seconds without a fresh packet.
- `ScoreService` owns `Score`, `Kills` and `Deaths` attributes and publishes `ScoreUpdated` and `PlayerKilled` events. A confirmed lethal server laser hit gives the attacker one kill/score and the victim one death. The HUD shows the replicated table and kill feed.
- Server ownership removes client authority over ship physics. This M3 slice does not include client prediction; latency feel must be evaluated before any prediction work is added.

## M4 arena

- The one-time scene builder in `tools/BuildPvPArena.luau` lays out a 336 × 176 × 336 stud compact arena at a separate world origin. It preserves existing scene content and aborts if a completed `PvPArena` already exists.
- Cells form a central hub and four side hubs, a main outer loop, an upper loop, a lower reactor loop, a diagonal shortcut, and five two-cell-wide vertical shafts. The builder checks connectivity and named room entrances before creating parts; adjacent boundary faces are merged into larger anchored panels.
- It creates eight tagged spawn markers with a higher `SpawnPriority`; `SpawnService` prefers this arena and assigns stable indexed markers to up to eight players. The M1 spawn remains the fallback.
- The M4 builder was applied and accepted in local Studio. Its 925-cell connected interior, 845 merged walls, eight player spawns, and tested routes are documented in `docs/M4_ARENA_LAYOUT.md` and `docs/evidence/M4_BUILD_20261012.md`.

## M5 pickups

- `PickupConfig` owns pickup amounts, limits, colors, collection distance, request throttling, timed-effect duration, and default respawn time.
- `PickupService` loads the CollectionService-tagged `PickupSpawn` markers, creates original neon pickup visuals, and handles `CollectPickup` intents. If an older saved M4 place has no pickup tags, it creates defaults from shared cell-offset configuration around the central player-spawn marker and tags those parts through the same contract. It validates the player, current live ship, active marker index, server-observed distance, request rate, and whether the effect changes state before consuming the pickup.
- Shield adds up to 50 points (capped at 100) and absorbs laser damage before hull health. Energy adds 25 (capped at 100). Missile Pack adds three reserve missiles (capped at 12); missile firing remains future work. Laser Upgrade adds 15 primary damage for 20 seconds; Rapid Fire doubles the base shot rate for 15 seconds. Laser heat and its recovery lock remain server-authoritative. Recollecting either timed upgrade extends its duration up to twice the base duration. Both timers reset on ship respawn.
- Pickup visuals replicate under `Workspace.Runtime.Pickups`, disappear server-side once collected, and respawn after 25 seconds by default. The client scans nearby active visuals and sends only the marker index; server distance/rate/state checks remain authoritative. Player attributes supply the HUD's resource and timer display.

## M6 Anarchy match loop

- `MatchConfig` sets the 2–8 player bounds, five-second ready countdown, 420-second round, 20-kill target, and eight-second results interval.
- `MatchService` publishes canonical `Waiting`, `Active`, and `Results` snapshots. It owns winner selection, deterministic timeout draws, no-contest handling, player-stat resets, and automatic restart. The client can request a snapshot but cannot submit match outcomes.
- `CombatService` and `PickupService` only accept gameplay intents while a round is Active. `ShipService` refuses the manual reset request during an active round; the server still handles death respawn.
- `MatchHUDController` renders the phase, countdown, kill target, player count, winner/draw, and restart time. It disables the manual reset control while a round is live.

## M7 readability and feedback

- `TutorialController` provides the first-run flight briefing. `HUDController` keeps controls, hull/shield/resources, scoreboard, and combat feed visible; `MatchHUDController` presents round state.
- `CombatService` emits feedback only after server-accepted shots/hits. `CombatFXController` routes cosmetic UI effects, while `AudioController` plays the original imported audio cues locally. Neither client controller decides damage or score.
- The M7 two-client technical gate and owner-reported uncoached walkthrough/listening checks passed on 2026-10-12. Four/eight-client M3 runs remain deferred.

## M8 Meltdown

- `MatchConfig` keeps phase durations and all point values in one shared module: 420 seconds of combat, 10 seconds of reactor warning, 45 seconds to escape, +100 per kill, +300 escape, +200 first escape, and +100 surviving escapees.
- `MatchService` owns `Active → Warning → Escape → Results`; it keeps server combat and pickups active through Warning and Escape, publishes all phase/countdown/escape-count changes in `MatchState`, resets escape state each round, and resolves the final board by score then kills.
- `Workspace.Arena.PvPArena.Landmarks.MeltdownExit` is authored original geometry with an invisible trigger. The server accepts `Touched` only from the player's current server-owned ship, while alive, in Escape, and inside the trigger bounds. Clients cannot submit an escape result.
- A missed escape causes a server-recorded environmental death without a mid-results respawn. An escaped player receives survival points only if still alive at the end of the window.

## Authority boundaries

Server authority applies to health, damage, deaths, kills, score, weapon cooldown and ammunition, pickup availability, respawn, match state, and M3 ship simulation. Clients send bounded input or intent and render the replicated result.
