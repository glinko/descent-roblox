# Network protocol

## Design pass — 2026-10-13

Cosmetic LaserShot acknowledgements were removed from CombatFX; the owner's predicted shot plays local audio. HullHit/ShieldHit now include the server-derived muzzle origin for directional feedback, and KillConfirm is sent only after a server-recorded lethal hit. FirePrimary inputs and server damage authority are unchanged. ShipLife and EscapeSurvivalEligible are server-owned replicated attributes. UI settings and objective markers add no gameplay remotes.

The server owns ship physics and gameplay decisions. Clients predict their own ship's rendered pose and draw speculative laser visuals for responsiveness; neither prediction nor cosmetic events can change authoritative state.

## Implemented messages

`ReplicatedStorage.Remotes.SandboxRespawn` is a RemoteEvent from client to server with no payload. The server derives the requesting player from OnServerEvent, rate limits replacement to once per 1.5 seconds, removes only that player's generated runtime ship and uses a server-allocated spawn slot anchored to the tagged FlightSpawn marker. Client-provided positions, target players and ship instances are not used. R, the HUD reset button and Roblox's reset menu share this request.

`ReplicatedStorage.Remotes.FirePrimary` is a reliable RemoteEvent from client to server. While left mouse is held, the client sends only a `Vector3` camera look direction at the configured aim-update cadence; releasing sends the same event with no payload. The server, rather than the client, schedules each laser shot. The client does not send an origin, target, hit result, damage, or player id. The base laser fires at 10 shots/second; Rapid Fire doubles this to 20. The server validates each fresh aim intent, requires an alive player and current server-observed ship, rejects nonfinite or non-unit directions and directions more than 65 degrees from the ship's forward axis, reads `PrimaryMuzzle.WorldPosition` from the ship, raycasts 500 studs while excluding only that ship, and applies 35 damage only to another live player's current ship. Raycast hits on map geometry stop the shot. Continuous fire from cold overheats after `PrimaryOverheatSeconds`; releasing early starts proportional cooling for heatFraction × `PrimaryCoolingSeconds`. Ordinary cooling never locks firing: a fresh press immediately resumes at the remaining heat, with time to overheat equal to (1 − remainingHeat) × `PrimaryOverheatSeconds`. Releasing preserves the next-shot deadline, so tapping cannot bypass fire cadence. Only a full overheat locks the weapon for `PrimaryOverheatLockSeconds`. The HUD displays server-synchronized heat and recovery. A 2-second spawn shield prevents damage, and a lethal hit removes the ship and schedules a server respawn after 3 seconds. R/manual reset continues to replace a live player's ship but cannot bypass a death respawn timer.

Player attributes `Health`, `MaxHealth`, `Alive`, `Shield`, `Energy`, `MissileAmmo`, `LaserUpgradeExpiresAt`, `RapidFireExpiresAt`, `PrimaryWeaponState`, `PrimaryHeat`, `PrimaryStateStartedAt`, and `PrimaryStateDuration` are replicated server state used by combat and the HUD. Timed upgrades and weapon phases use `Workspace:GetServerTimeNow()` so the client can render synchronized timers. `ReplicatedStorage.Remotes.CombatFX` is a reliable, cosmetic-only channel for explosion and accepted-shot/hit audio and HUD cues. `ReplicatedStorage.Remotes.LaserFX` is an `UnreliableRemoteEvent` carrying `(origin, endpoint, shooterUserId, didHit)` after the server has raycast a shot. Other clients draw that server-derived tracer; the shooter skips the delayed duplicate because it already drew a speculative local tracer from its predicted muzzle. Clients may also draw an impact flash from the server's `didHit` flag. No tracer Part is replicated from the server. Losing a cosmetic packet cannot change damage or hit results. In Studio, server-set `M2AcceptedShots`, `M2RejectedShots`, `M2LastShotRejection`, `M2FirstAcceptedShotAt`, `M2LastAcceptedShotAt`, and `M2LastAcceptedShotInterval` plus pickup counters provide acceptance-test diagnostics; they are not set in published servers.

`ReplicatedStorage.Remotes.CollectPickup` is a client-to-server RemoteEvent with one integer `PickupIndex`. The server derives identity from the sender, requires their live current ship, rate-limits requests to at most one per 0.15 seconds, looks up the currently active server pickup by index, and checks the ship root is within 10 studs. A resource pickup that has no effect at its cap is not consumed. On acceptance the server removes the active tag and instance before it schedules that marker's respawn (25 seconds by default), applies the effect, and sends only a cosmetic toast string to that player through `ReplicatedStorage.Remotes.PickupFeedback`. Authored spawn markers are BaseParts tagged `PickupSpawn` under `Workspace.Arena.PvPArena.Markers.PickupSpawns`; each has a unique positive `PickupIndex` and one supported `PickupType`. If an older saved M4 place has no tagged pickup markers, PickupService creates the defaults at configured arena cell offsets around the existing central spawn marker, tags them with the same contract, then loads them through CollectionService. Dynamic visuals live under `Workspace.Runtime.Pickups` and are tagged `ActivePickup`. The client only sends proximity intent; all positions, availability, effects, and cooldowns are decided on the server.

`ReplicatedStorage.Remotes.ShipInput` is an `UnreliableRemoteEvent` from client to server with `(sequence: number, translation: Vector3, rotation: Vector3)`. The target send rate is 30 packets/s. Sequence values are positive, integral, strictly increasing per client, and limited to the exactly representable integer range. The server applies a token-bucket limit of 45 packets/s with a burst of 8, rejects non-finite or out-of-range vectors and rejects input from dead players or players without their current ship. Translation is bounded to unit magnitude; pitch/yaw input is bounded to twice maximum angular speed and roll to configured roll speed. Accepted controls expire after 0.2 seconds without a fresh packet. Because unreliable messages may be lost or reordered, stale sequence numbers are ignored and a lost packet is not retransmitted. The server applies the same arcade acceleration, damping, angular response and collision sweep to the physical ship assembly. `ShipService` sets assembly network ownership to the server with `SetNetworkOwner(nil)`.

`ReplicatedStorage.Remotes.ShipState` is an owner-only `UnreliableRemoteEvent` sent at 20 snapshots/s with `(acknowledgedInputSequence, serverTime, rootCFrame, linearVelocity, filteredMouse, angularVelocity)`. The owning client advances an anchored, non-colliding visual copy locally, retains a short history of its input, and replays the remaining history from each server snapshot. A decaying render offset smooths corrections. The copy never applies force to, moves, or owns the server assembly; the server's physical ship continues to decide collisions, pickups, muzzle position, hits, health, and score. If snapshots go stale, the client resynchronizes once from the replicated root and keeps predicting until a fresh snapshot arrives. This reduces input-to-display delay while retaining server authority, at the cost of a small owner-only state stream.

`ReplicatedStorage.Remotes.ScoreUpdated` is server-to-all-clients and carries `(userId, score, kills, deaths)`. `ReplicatedStorage.Remotes.PlayerKilled` carries `(killerUserId, victimUserId)` after a server-confirmed lethal hit. The server owns the corresponding replicated Player attributes. A kill currently awards one score point and one kill; the victim receives one death. Join/leave cleanup destroys only the departing player's generated ship and releases its spawn slot.

`ReplicatedStorage.Remotes.MatchState` is server-to-all-clients and carries a snapshot with `revision`, `phase` (`Waiting`, `Active`, `Warning`, `Escape`, or `Results`), `round`, `phaseEndsAt`, player bounds/count, `scoreLimit`, winner identity/name, `winningKills`, `winningScore`, `escapedCount`, and `reason`. `Workspace:GetServerTimeNow()` anchors each countdown. `ReplicatedStorage.Remotes.GetMatchState` is a client-to-server RemoteFunction used once on HUD startup to fetch the current snapshot; it accepts no client-supplied state. The server mirrors phase, end time, round, winner, score, escape count, and end reason to `Workspace` attributes for inspection.

`MatchService` starts a round only with 2–8 players, resets server score/kill/death/escape attributes and ships, and ends immediately at 20 server-recorded kills. If 420 seconds expire first, it enters a 10-second reactor warning and then a 45-second escape phase. Combat and pickups remain active in both phases. A server `Touched` listener accepts the reactor exit only when the hit belongs to that player's current ship, the player is alive, the phase is `Escape`, and the ship root is within the trigger bounds. It awards +300 escape points and +200 to the first escaper; escaped pilots still alive when time ends receive +100. Other living players are eliminated by the reactor and receive a death, without respawning before Results. The final winner is selected by score, then kills; equal values draw. If player count leaves the supported 2–8 range, the match ends as a no contest. Results last eight seconds, followed by a fresh five-second ready countdown. `FirePrimary` and `CollectPickup` are accepted during Active, Warning, and Escape; manual ship reset is disabled for all three. No client sends an escape result, winner, score, phase, or timer result.

## Message direction

Client to server messages express input or intent. The client never reports authoritative outcomes such as damage dealt, a pickup collected, a kill, or score awarded.

| Message | Direction | Planned transport | Server responsibility |
|---|---|---|---|
| ShipInput | Client → Server | UnreliableRemoteEvent | Validate sequence/shape/range/rate/alive ship; server simulates the physical ship |
| ShipState | Server → Owning Client | UnreliableRemoteEvent | 20 Hz authoritative snapshots for local visual prediction and reconciliation |
| FirePrimary | Client → Server | RemoteEvent | Implemented in M2: accept held/release intent and aim updates; server schedules base 10/s shots, checks heat and aim, derives muzzle, then raycasts and applies damage |
| CollectPickup | Client → Server | RemoteEvent | M5 implemented: validate integer index, sender's live ship, request rate, active state and server-observed distance; apply the configured effect |
| PickupFeedback | Server → Client | RemoteEvent | M5 implemented: display-only confirmation after the server applies a pickup |
| MatchState | Server → All Clients | RemoteEvent | M8 implemented: publish canonical phase, score target, timer, escape count, and results |
| GetMatchState | Client → Server | RemoteFunction | M6/M8 implemented: request the current server snapshot; no payload |
| PlayerKilled / ScoreUpdated | Server → Client | RemoteEvent | M3 implemented: publish server-decided kills and scoreboard values |
| CombatFX | Server → All / Individual Clients | RemoteEvent | Impact/explosion presentation to all clients; accepted `LaserShot` and `HitConfirm` cues to the shooter, `ShieldHit` / `HullHit` to the target; never changes gameplay |
| LaserFX | Server → All Clients | UnreliableRemoteEvent | Server-derived shot endpoints/hit flag for remote tracers and impact flashes; owner already predicts its tracer; cosmetic only |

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

## HangarAction

Reliable RemoteEvent: client sends the single action string `Launch` or `Return`.
Server derives the player, validates readiness, 0.75s rate limit, the eight-pilot
capacity and return phase (Waiting / Results only). Response is `(success,
message)`. Only server code sets `InHangar` and spawns/despawns a ship. Hangar
players do not count toward a round or receive round-start ships. No loadout,
damage, currency, upgrade or appearance gameplay data is accepted by this event.

## Ship destruction and impact presentation

`ShipDestruction` is a reliable server-to-client RemoteEvent. Its snapshot includes
sequence, shipId, ownerUserId, life, cframe, velocity, the shared visual scale,
damageType, hit position and normal. The server emits it once inside Eliminate;
clients deduplicate the sequence and simulate cosmetic debris locally.

`ShipImpact` is an UnreliableRemoteEvent for cosmetic confirmed hits. It carries
the ship instance, world/local hit position and normal, damageType and shield flag.
Local coordinates keep effects attached to the displayed ship despite latency.
Neither remote has a server listener; client messages cannot award damage/deaths.
No fragment transforms are streamed. LaserFX's impact flag now represents wall
hits; ship impacts use ShipImpact, avoiding duplicate effects.
