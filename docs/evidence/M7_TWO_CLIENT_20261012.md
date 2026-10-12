# M7 two-client authoritative hit — 2026-10-12

## Environment

- After the Windows reboot, ran two local Roblox Studio **Server and Clients** sessions, each with exactly Player1 and Player2. No four/eight-client run was started.
- The test place remained local and unpublished. Both sessions were ended with **End Session**; only the project window remained connected, and Studio returned to Edit.

## Authoritative damage run

- In Active round 2, both players were alive, with no shield and no spawn protection. Player1 and Player2 ships faced each other at approximately 16 studs apart. A server raycast from Player1's muzzle hit `Workspace.Ships.Ship_-2.CollisionHull` after about 10.6 studs.
- Player1 sent the normal `FirePrimary` intent with the ship's aim vector. The server accepted the shot and applied 35 hull damage: Player2's server player/ship health changed from 100 to 65. Player2 remained alive. The target's client HUD showed `HULL 65/100` and the two-player scoreboard.
- A preceding shot was fired in round 1, then the automatic round transition reset health before it could be measured. It is not counted as damage evidence; the round-2 shot above produced the observed 100-to-65 change.

## Feedback capture

- In a second two-client session, repeated one shot with runtime-only probes already attached to each client. The server raycast again hit Player2's collision hull, and server health changed from 100 to 65 while score, kills, and deaths remained zero.
- Player1's client probe received `LaserShot`, `Impact`, and `HitConfirm`; it sampled the hit-marker label as visible. `LaserShot` and `HitConfirm` sounds played on Player1.
- Player2's client probe received `Impact` and `HullHit`; its damage-notice label read `HULL HIT` and was visible in the event callback. The `HullHit` sound played on Player2.
- Server Output contained only the expected M5/M6 ready messages; Player1 client Output contained only `[Project Descent] M6 client ready`.
- The feedback probes were temporary runtime state. The banner's text and visibility were read directly from the target client's UI; that short-lived state was not saved as a screenshot. No probe was saved into the place.

## Scope and remaining checks

- This verifies a two-client server-raycast hit, authoritative damage, shooter hit marker, target hull notice, health replication, and the corresponding sound playback events. It covers a hull hit; the shield-only notice is covered by the separate server-to-client UI probe in [M7 readability evidence](M7_READABILITY_20261012.md).
- A human listening assessment and the uncoached participant walkthrough remain open. Four/eight-client M3 scale checks remain deferred by the owner.
