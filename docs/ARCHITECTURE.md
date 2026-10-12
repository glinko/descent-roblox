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

Preserve the M1 sandbox and starter scene. M4 adds only the separately named `Workspace.Arena.PvPArena`; do not add M5 pickups, M6 match rules, or later systems before their gates pass.

## Source-to-DataModel mapping

- src/shared maps to ReplicatedStorage/Shared.
- src/server/Services maps to ServerScriptService/Services.
- src/server/ServerBootstrap.server.luau maps to ServerScriptService/ServerBootstrap as an individual synced script.
- src/client/Controllers maps to StarterPlayer/StarterPlayerScripts/Controllers.
- src/client/ClientBootstrap.local.luau maps to StarterPlayer/StarterPlayerScripts/ClientBootstrap as an individual synced script.

Roblox Script Sync supports syncing a folder or an individual script. Folder roots sync child script/folder structure, which keeps non-code scene objects out of the synced source tree.

## Startup

M0 bootstraps are preserved in Git tag m0-foundation. M3 starts ScoreService and FlightService before ShipService and CombatService on the server. FlightService owns the ship assemblies and simulates validated input on the server. The client FlightController samples controls and sends sequenced input snapshots; it does not write force, angular velocity, or assembly position. CameraController follows replicated physics. HUDController displays server-published score, kills and deaths. Modules have explicit Start/Attach interfaces; bootstrap code only wires them together.

## Implemented M1 slice

- Shared.Config: ProjectConfig and FlightConfig. Shared.Math: FlightMath for vector clamping, finite checks and bounded acceleration steps.
- Server Services: SpawnService discovers FlightSpawn tags; ShipService builds the original welded ship, assigns ownership/replication focus, handles server reset and out-of-bounds recovery, and removes disconnected players' runtime ships.
- Client Controllers: input capture and axis mapping; physical acceleration/rotation; ship-relative camera with wall clearance; crosshair, speed/status and reset UI.
- Workspace.Arena.FlightSandbox: a persistent original greybox, four room/shaft markers, two horizontal corridors and two vertical shafts forming a reversible loop. The original starter baseplate/spawn are retained outside the sandbox.
- Ship Root and its attachments/constraints are generated at runtime. Visual geometry has no collision; CollisionHull is a frictionless ball. No Humanoid is created.
- Studio-only acceptance LocalScripts are installed into the Client DataModel during Play and are not part of StarterPlayer or the saved place. The test override in InputController rejects non-Studio calls and exposes no network endpoint.

## Implemented M2 slice

- Shared.Config.CombatConfig holds hull health, laser damage/cooldown/range/aim limit, spawn shield, respawn delay, and multiplayer test spacing.
- Server Services.CombatService accepts only normalized aim direction from FirePrimary, derives the muzzle from the server's current ship, validates alive/cooldown/aim, performs the raycast, and updates server-owned player health. A hit on world geometry blocks damage. Studio-only shot counters expose accepted/rejected requests for gate evidence.
- ShipService owns `Health`, `MaxHealth`, `Alive`, and `SpawnProtected`; a short ForceField bubble and HUD status show spawn protection. It destroys an eliminated ship and schedules its respawn. Reset requests cannot override a death timer.
- WeaponController sends camera aim intent on left click. CombatFXController draws local impact and explosion effects; the server's short tracer replicates to clients. The HUD reads replicated health attributes.
- No score, kill attribution, pickups, match loop, or server-authoritative ship movement is part of M2.

## Implemented M3 slice

- `ShipService` explicitly sets each ship assembly's network owner to the server with `SetNetworkOwner(nil)` and preserves `Player.ReplicationFocus`. Ships and health/alive attributes remain server-created and are cleaned up on `PlayerRemoving`.
- `FlightService` receives `ShipInput` as an `UnreliableRemoteEvent` at a client target rate of 30 snapshots/s. It checks a token-bucket rate, strictly increasing sequence, finite bounded translation/rotation, alive state, and the current server ship before accepting controls. It applies the M1 acceleration, damping, rotation and wall-sweep logic to server-owned assemblies. Inputs expire after 0.2 seconds without a fresh packet.
- `ScoreService` owns `Score`, `Kills` and `Deaths` attributes and publishes `ScoreUpdated` and `PlayerKilled` events. A confirmed lethal server laser hit gives the attacker one kill/score and the victim one death. The HUD shows the replicated table and kill feed.
- Server ownership removes client authority over ship physics. This M3 slice does not include client prediction; latency feel must be evaluated before any prediction work is added.

## M4 arena construction in progress

- The one-time scene builder in `tools/BuildPvPArena.luau` lays out a 336 × 176 × 336 stud compact arena at a separate world origin. It preserves existing scene content and aborts if a completed `PvPArena` already exists.
- Cells form a central hub and four side hubs, a main outer loop, an upper loop, a lower reactor loop, a diagonal shortcut, and five two-cell-wide vertical shafts. The builder checks connectivity and named room entrances before creating parts; adjacent boundary faces are merged into larger anchored panels.
- It creates eight tagged spawn markers with a higher `SpawnPriority`; `SpawnService` prefers this arena and assigns stable indexed markers to up to eight players. The M1 spawn remains the fallback.
- M4 is not installed in the live place yet. The source builder and static topology checks are ready; Studio application, visual inspection, and flight/collision acceptance remain open.

## Authority boundaries

Server authority applies to health, damage, deaths, kills, score, weapon cooldown and ammunition, pickup availability, respawn, match state, and M3 ship simulation. Clients send bounded input or intent and render the replicated result.
