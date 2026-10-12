# M2 Combat Sandbox — acceptance

Date: 2026-10-12. Place: local `ProjectDescent.rbxlx`. Test mode: Roblox Studio **Test → Start Test Session → Server and Clients**, one server and two local clients (`Player1`, `Player2`). The original project was saved before the test and returned to Edit mode afterward. No test fixtures remain in the saved place.

## Implemented slice

- Shared `CombatConfig`: 100 hull health, 35 damage, 0.35-second primary cooldown, 500-stud range, 65-degree aim limit, 2-second spawn protection, 3-second respawn delay.
- `FirePrimary` carries only the camera's normalized aim direction. The server derives the current ship and muzzle, validates alive/cooldown/direction/aim, raycasts while excluding the shooter's ship, resolves only another live player's current ship, and applies damage itself.
- Server-owned `Health`, `MaxHealth`, and `Alive` player attributes drive the HUD. `CombatFX` is cosmetic-only. The server creates the brief laser tracer; clients create impact flashes and the lethal-hit pulse.
- `SpawnProtected` replicates from the server; a brief ForceField bubble around the ship and a `SPAWN SHIELD` HUD label show the protected window.
- Reset still works for a living player and cannot bypass the death timer.

## Scenarios and results

1. **Two-player spawn and shot:** server spawned `Player1` at `(0, 160, 0)` facing `+X` and `Player2` at `(18, 160, 0)` facing `-X`. The camera/ship aim dot was `0.998`. One valid shot changed Player2's server player attribute and ship attribute from 100 to 65; Player2's HUD showed `HULL 65 / 100`. A simulated left click at the crosshair also fired successfully and produced the same server-applied 35 damage. The damage HUD screenshot is `m2-combat-sandbox-20261012.png`.
2. **Cooldown and malformed input:** an immediate duplicate request was rejected with reason `cooldown`. A `nil` direction sent after the cooldown was rejected as `invalid-direction`; health stayed unchanged. In the two-client run, the Studio-only rejection counter recorded both rejects.
3. **Wall occlusion:** inserted a temporary anchored collidable part named `M2TestWall` between the two ships. Server raycast reported that part as the first hit; a valid shot was accepted but Player2 stayed at 100 health. Removed the temporary part and verified `Workspace.Runtime` was empty.
4. **Death and respawn:** three spaced shots reduced Player2 to 0 health, set `Alive=false`, and removed its ship. Player2's client observed the `ShipExplosion` effect. The server restored one ship with `Health=100` and `Alive=true` after about 2.93 seconds from observing the death (the observation followed the lethal shot by about 0.15 seconds), matching the 3-second timer within polling precision.
5. **Spawn protection:** immediately after respawn, another valid shot was accepted, but Player2 remained at 100 health. In a follow-up local Play check, the server attribute was `SpawnProtected=true`, the generated ship contained `SpawnShield`, and the HUD read `HULL 100 / 100 / SPAWN SHIELD`. After 2.2 seconds, the attribute was false, the bubble was gone, and the HUD returned to `HULL 100 / 100`. The visible shield capture is `m2-spawn-shield-20261012.png`.
6. **Effects and cleanup:** the wall test object was destroyed before ending the local test session. `Server & Clients` was ended; the main project Studio window returned to Edit mode.
7. **Self/stale target guards:** reviewed and verified in the server path: raycast params exclude the firing ship, and damage requires a different live `Player` whose registered current ship is exactly the hit model. The client cannot send a target instance or user id. These guards were code-reviewed; no separate fake-player fixture was added.

## Output review

- Server Output contained `[Project Descent] M2 server ready` and no project errors or warnings.
- The client controllers started and the HUD, replicated health, shot remotes, death, and respawn all worked.
- In the local multi-client simulation, Roblox CoreGui emitted `Invalid value for enum CreatorType` from `CoreGui.RobloxGui.Modules.PlayerPermissionsModule`, followed by dependent PlayerList/TopBar/InspectAndBuy CoreScript load messages. The simulated users have Studio test IDs `-1` and `-2`; these messages name Roblox CoreGui modules, not Project Descent scripts. They did not prevent the custom game HUD from running.
- One `AssistantCommand:1: attempt to perform arithmetic (add) on string` appeared in Player2 Output after an MCP `execute_luau` probe. Its stack named only the injected `AssistantCommand`, with no Project Descent source frame; it did not appear in server Output or during the mouse-fire scenario. Recorded as test-tool noise rather than a game-source failure.

## Scope boundary

No score, kill attribution, pickups, round loop, or server-authoritative flight physics were added. The M3 networking milestone still owns flight validation/authority and score replication.
