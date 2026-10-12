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

Only M0 baseline objects and M1 flight objects should exist until later milestones are approved by their gates.

## Source-to-DataModel mapping

- src/shared maps to ReplicatedStorage/Shared.
- src/server/Services maps to ServerScriptService/Services.
- src/server/ServerBootstrap.server.luau maps to ServerScriptService/ServerBootstrap as an individual synced script.
- src/client/Controllers maps to StarterPlayer/StarterPlayerScripts/Controllers.
- src/client/ClientBootstrap.local.luau maps to StarterPlayer/StarterPlayerScripts/ClientBootstrap as an individual synced script.

Roblox Script Sync supports syncing a folder or an individual script. Folder roots sync child script/folder structure, which keeps non-code scene objects out of the synced source tree.

## Startup

M0 server and client bootstrap scripts only require ProjectConfig and print a clearly prefixed readiness message. They do not create gameplay state. M1 will add explicit module initialization and teardown instead of a monolithic startup script.

## Authority boundaries

Server authority applies to health, damage, deaths, kills, score, weapon cooldown and ammunition, pickup availability, respawn, and match state. Clients send input or intent and render the replicated result. Network ownership and flight replication are an explicit M3 decision; do not treat local physics as authoritative merely because it feels responsive.
