# Network protocol

M3 sends flight intent to the server and gives ship assemblies to the server for simulation. M2 adds a separate reliable client firing intent and a server-only cosmetic event.

## Implemented messages

`ReplicatedStorage.Remotes.SandboxRespawn` is a RemoteEvent from client to server with no payload. The server derives the requesting player from OnServerEvent, rate limits replacement to once per 1.5 seconds, removes only that player's generated runtime ship and uses a server-allocated spawn slot anchored to the tagged FlightSpawn marker. Client-provided positions, target players and ship instances are not used. R, the HUD reset button and Roblox's reset menu share this request.

`ReplicatedStorage.Remotes.FirePrimary` is a reliable RemoteEvent from client to server with one `Vector3` argument: the normalized camera look direction. The client does not send an origin, target, hit result, damage, or player id. The server rate limits to one shot per 0.35 seconds; requires an alive player and current server-observed ship; rejects nonfinite or non-unit directions and directions more than 65 degrees from the ship's forward axis; reads `PrimaryMuzzle.WorldPosition` from the ship; raycasts 500 studs while excluding only that ship; and applies 35 damage only to another live player's current ship. Raycast hits on map geometry stop the shot. A 2-second spawn shield prevents damage, and a lethal hit removes the ship and schedules a server respawn after 3 seconds. R/manual reset continues to replace a live player's ship but cannot bypass a death respawn timer.

Player attributes `Health`, `MaxHealth`, `Alive`, `Shield`, `Energy`, `MissileAmmo`, `LaserUpgradeExpiresAt`, and `RapidFireExpiresAt` are replicated server state used by combat and the HUD. Timed upgrades use `Workspace:GetServerTimeNow()` so the client can display a synchronized countdown. `ReplicatedStorage.Remotes.CombatFX` is server-to-client cosmetic-only: it sends impact/explosion positions and cannot change gameplay. The short neon tracer is created on the server. In Studio, server-set `M2AcceptedShots`, `M2RejectedShots`, `M2LastShotRejection`, `M5AcceptedPickups`, and `M5RejectedPickups` attributes provide acceptance-test diagnostics; they are not set in published servers.

`ReplicatedStorage.Remotes.CollectPickup` is a client-to-server RemoteEvent with one integer `PickupIndex`. The server derives identity from the sender, requires their live current ship, rate-limits requests to at most one per 0.15 seconds, looks up the currently active server pickup by index, and checks the ship root is within 10 studs. A resource pickup that has no effect at its cap is not consumed. On acceptance the server removes the active tag and instance before it schedules that marker's respawn (25 seconds by default), applies the effect, and sends only a cosmetic toast string to that player through `ReplicatedStorage.Remotes.PickupFeedback`. Authored spawn markers are BaseParts tagged `PickupSpawn` under `Workspace.Arena.PvPArena.Markers.PickupSpawns`; each has a unique positive `PickupIndex` and one supported `PickupType`. If an older saved M4 place has no tagged pickup markers, PickupService creates the defaults at configured arena cell offsets around the existing central spawn marker, tags them with the same contract, then loads them through CollectionService. Dynamic visuals live under `Workspace.Runtime.Pickups` and are tagged `ActivePickup`. The client only sends proximity intent; all positions, availability, effects, and cooldowns are decided on the server.

`ReplicatedStorage.Remotes.ShipInput` is an `UnreliableRemoteEvent` from client to server with `(sequence: number, translation: Vector3, rotation: Vector3)`. The target send rate is 30 packets/s. Sequence values are positive, integral, strictly increasing per client, and limited to the exactly representable integer range. The server applies a token-bucket limit of 45 packets/s with a burst of 8, rejects non-finite or out-of-range vectors and rejects input from dead players or players without their current ship. Translation is bounded to unit magnitude; pitch/yaw input is bounded to twice maximum angular speed and roll to configured roll speed. Accepted controls expire after 0.2 seconds without a fresh packet. Because unreliable messages may be lost or reordered, stale sequence numbers are ignored and a lost packet is not retransmitted. The server applies the same arcade acceleration, damping, angular response and collision sweep to the ship assembly. `ShipService` sets assembly network ownership to the server with `SetNetworkOwner(nil)`.

`ReplicatedStorage.Remotes.ScoreUpdated` is server-to-all-clients and carries `(userId, score, kills, deaths)`. `ReplicatedStorage.Remotes.PlayerKilled` carries `(killerUserId, victimUserId)` after a server-confirmed lethal hit. The server owns the corresponding replicated Player attributes. A kill currently awards one score point and one kill; the victim receives one death. Join/leave cleanup destroys only the departing player's generated ship and releases its spawn slot.

`ReplicatedStorage.Remotes.MatchState` is server-to-all-clients and carries a snapshot with `revision`, `phase` (`Waiting`, `Active`, `Warning`, `Escape`, or `Results`), `round`, `phaseEndsAt`, player bounds/count, `scoreLimit`, winner identity/name, `winningKills`, `winningScore`, `escapedCount`, and `reason`. `Workspace:GetServerTimeNow()` anchors each countdown. `ReplicatedStorage.Remotes.GetMatchState` is a client-to-server RemoteFunction used once on HUD startup to fetch the current snapshot; it accepts no client-supplied state. The server mirrors phase, end time, round, winner, score, escape count, and end reason to `Workspace` attributes for inspection.

`MatchService` starts a round only with 2–8 players, resets server score/kill/death/escape attributes and ships, and ends immediately at 20 server-recorded kills. If 420 seconds expire first, it enters a 10-second reactor warning and then a 45-second escape phase. Combat and pickups remain active in both phases. A server `Touched` listener accepts the reactor exit only when the hit belongs to that player's current ship, the player is alive, the phase is `Escape`, and the ship root is within the trigger bounds. It awards +300 escape points and +200 to the first escaper; escaped pilots still alive when time ends receive +100. Other living players are eliminated by the reactor and receive a death, without respawning before Results. The final winner is selected by score, then kills; equal values draw. If player count leaves the supported 2–8 range, the match ends as a no contest. Results last eight seconds, followed by a fresh five-second ready countdown. `FirePrimary` and `CollectPickup` are accepted during Active, Warning, and Escape; manual ship reset is disabled for all three. No client sends an escape result, winner, score, phase, or timer result.

## Message direction

Client to server messages express input or intent. The client never reports authoritative outcomes such as damage dealt, a pickup collected, a kill, or score awarded.

| Message | Direction | Planned transport | Server responsibility |
|---|---|---|---|
| ShipInput | Client → Server | UnreliableRemoteEvent | M3 implemented: validate sequence/shape/range/rate/alive ship; server simulates physics |
| FirePrimary | Client → Server | RemoteEvent | Implemented in M2: check alive state, cooldown, aim; derive muzzle; authoritative raycast and damage |
| CollectPickup | Client → Server | RemoteEvent | M5 implemented: validate integer index, sender's live ship, request rate, active state and server-observed distance; apply the configured effect |
| PickupFeedback | Server → Client | RemoteEvent | M5 implemented: display-only confirmation after the server applies a pickup |
| MatchState | Server → All Clients | RemoteEvent | M8 implemented: publish canonical phase, score target, timer, escape count, and results |
| GetMatchState | Client → Server | RemoteFunction | M6/M8 implemented: request the current server snapshot; no payload |
| PlayerKilled / ScoreUpdated | Server → Client | RemoteEvent | M3 implemented: publish server-decided kills and scoreboard values |
| CombatFX | Server → All / Individual Clients | RemoteEvent | Impact/explosion presentation to all clients; accepted `LaserShot` and `HitConfirm` cues to the shooter, `ShieldHit` / `HullHit` to the target; never changes gameplay |

Match state updates are server-originated; clients only request an initial snapshot. The snapshot has no client-to-server rate-limited mutation path. The reactor exit has no client remote: the server observes a ship touching its trigger and checks the player, phase, alive state, and server-owned ship position before awarding anything.

M7 audio and feedback reuse `CombatFX`. `LaserShot` is emitted only after the firing player's request passes the server checks. `HitConfirm` and incoming-damage cues follow a successful authoritative hit with spawn protection checked. The target's shield absorbs damage; any remainder reduces the target's hull. `ShieldHit` means the shield absorbed all damage; `HullHit` takes priority when any damage reaches the hull, including partial shield overflow. Clients use these messages for UI and local audio only.

## Validation rules

- Reject malformed, NaN, infinite, out-of-range, and stale inputs.
- Apply server-side per-player rate limits.
- Derive player identity from the remote sender, never from a client-supplied user id.
- Derive muzzle and origin from the player's current server-observed ship; clients do not supply an origin.
- Ship movement accepts only bounded, sequenced controls at a server-enforced rate. Server simulation owns the assembly; clients never submit a position or velocity.
- Check cooldown server-side.
- Perform server raycast and apply damage on the server.
- Revalidate pickup distance and availability on the server.
- Keep round transitions, score-target decisions, timeout winner/draw selection, and no-contest handling on the server.
- Keep reactor phase transitions, exit proximity/alive checks, escape awards, environmental deaths, and final score resolution on the server.
- Ignore or log invalid requests without changing gameplay state.

UnreliableRemoteEvent is suitable only for frequent replaceable input snapshots. Reliable RemoteEvents carry discrete actions and outcomes. Reconfirm current Roblox API behavior before implementing networking.
