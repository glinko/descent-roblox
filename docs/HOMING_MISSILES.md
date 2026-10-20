# Three-missile salvo — next implementation slice

Status: design only, requested as the next step after engine/reactor polish.
MissilePack remains disabled until the weapon's acceptance gate passes.

## Player-facing rules

- Pick up a Missile Pack to receive three missiles; existing capacity is twelve.
- Right mouse click fires a salvo of three and consumes three rounds atomically.
- The three missiles leave on slightly separated paths, then home toward one
  selected opposing ship. Laser damage remains 35.
- Show a small lock indicator and missile reserve in the side HUD. No valid
  target means no lock/no homing; decide before implementation whether to allow
  a straight unguided salvo or require a lock.
- Flights weave smoothly around the pursuit direction, with different phases
  for the three missiles. Bounded curves make them lively and still dodgeable.

## Initial tuning to evaluate, not implemented values

| Parameter | Candidate |
|---|---:|
| Target cone half-angle | 20 degrees |
| Acquire range | 160 studs |
| Missile speed | 72 studs/s |
| Maximum steering rate | 110 degrees/s |
| Lifetime | 6 seconds |
| Salvo cooldown | 2 seconds |
| Damage per missile | 15 (45 if all three hit) |
| Weave offset | roughly 1–2 studs, tapered near target |

Use pursuit with limited lead, bounded angular steering and deterministic
sinusoidal offsets (120-degree phase differences). Avoid independent random
direction jumps. Tune weaving down near impact to avoid circling a target.

## Server and client responsibilities

- Client sends fire intent and aim direction. Server chooses a living opposing
  target inside the acquisition cone with clear line of sight.
- Server validates life, match permissions, reserve and cooldown, derives
  launch positions from the real ship and consumes three rounds only once.
- Server simulates missiles with swept collision against ships, walls and the
  new reactor housing. Resolve impacts once; server owns damage, kills and score.
- A blocked/dead/out-of-range target loses tracking. Missiles continue along
  their last trajectory until impact/lifetime expiry, without magically acquiring
  a ship through walls. They cannot lock their owner or hit them immediately.
- Replicate launch/impact events and sparse correction snapshots; clients render
  smooth predicted/interpolated flight and bounded trails. No reliable event
  for every missile on every frame.
- Bound active missiles and FX pools. No explosions through walls, infinite
  pursuit, free ammo or client-reported hits.

## Vertical slices and acceptance

1. One straight server-owned missile: ammo/cooldown, swept impacts and lifetime.
2. Server target acquisition and capped homing; two-client dodge/obstruction test.
3. Three-round salvo with phased weaving and immediate local launch feedback.
4. Enable the existing +3 pickup, add lock/reserve HUD and tune damage/steering.

Check malformed intents, dead/own target, lost line of sight, wall/reactor impact,
three launches/three ammo, no duplicate damage, death/respawn cleanup and ordinary
laser coexistence. Use exactly two Studio clients first; four/eight-client scale
checks remain deferred. Public deployment is a separate task.
