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

Only objects for completed M0/M1 and the current M2 combat sandbox should exist until later milestones pass their gates.

## Source-to-DataModel mapping

- src/shared maps to ReplicatedStorage/Shared.
- src/server/Services maps to ServerScriptService/Services.
- src/server/ServerBootstrap.server.luau maps to ServerScriptService/ServerBootstrap as an individual synced script.
- src/client/Controllers maps to StarterPlayer/StarterPlayerScripts/Controllers.
- src/client/ClientBootstrap.local.luau maps to StarterPlayer/StarterPlayerScripts/ClientBootstrap as an individual synced script.

Roblox Script Sync supports syncing a folder or an individual script. Folder roots sync child script/folder structure, which keeps non-code scene objects out of the synced source tree.

## Startup

M0 bootstraps are preserved in Git tag m0-foundation. M2 starts ShipService and CombatService on the server and InputController, FlightController, CameraController, HUDController, WeaponController and CombatFXController on the client. Modules have explicit Start/Attach interfaces; bootstrap code only wires them together.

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

## Authority boundaries

Server authority applies to health, damage, deaths, kills, score, weapon cooldown and ammunition, pickup availability, respawn, and match state. Clients send input or intent and render the replicated result. Network ownership and flight replication are an explicit M3 decision; do not treat local physics as authoritative merely because it feels responsive.
