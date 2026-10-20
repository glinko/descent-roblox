# Flight model

## Target feel

Fast, precise arcade flight through enclosed spaces. The player should redirect motion quickly, brake intentionally, and rotate around all three ship axes. The ship should not behave like a realistic spacecraft with long, uncontrolled drift.

## Controls

- W/S: forward/backward
- A/D: left/right strafe
- Space/Ctrl: up/down
- Mouse: yaw/pitch
- Q/E: roll

Input signs and mouse sensitivity must be confirmed in Studio. Keep the world free of a meaningful gameplay up direction.

## Motion pipeline

Input vector → normalize/clamp → desired local velocity or acceleration → acceleration/braking → maximum speed → damping → collision response.

Use consistent local ship axes and document any camera-relative behavior. Rotation should use a stable orientation representation and avoid Euler-angle accumulation where it causes gimbal problems.

## Tunable parameters

Keep the following in shared configuration: linear acceleration, brake acceleration, maximum linear speed, damping, angular acceleration, maximum angular speed, mouse sensitivity, roll speed, collision recovery, camera distance, and camera smoothing.

Initial values are provisional. Tune from in-Studio feel and repeatable route tests rather than treating guessed numbers as final design.

## Ship assembly

Ship Model

- Root: primary assembly part.
- CollisionHull: collision geometry, simplified and stable.
- Visual: original placeholder geometry; cosmetic parts should not change the collision envelope.
- PrimaryMuzzle and SecondaryMuzzle: reserved attachment points for later milestones.

The M1 ship has no Humanoid. Its Root is the primary assembly part; a massless ball CollisionHull supplies a stable contact envelope. Original cosmetic geometry is welded to Root and cannot collide.

VectorForce applies acceleration at the center of mass in world space. AngularVelocity receives the smoothed ship-local pitch/yaw/roll command transformed into world space. Orientation is integrated by Roblox physics; no accumulated Euler angles are used. A short Spherecast removes only inward contact velocity and retains tangential sliding. Physical contact remains the final collision response.

## Camera and HUD

The camera communicates ship orientation without implying a fixed world up. The crosshair remains stable relative to aim. Minimal speed/status text may aid tuning but must not obscure the view.

## M1 acceptance

Record tuned values and verify each independent translation and rotation axis, acceleration and braking, wall contact, full-route navigation, camera behavior, reset, and respawn. No weapon or combat behavior belongs in this milestone.

## Implemented M1 parameters

| Parameter | Value |
|---|---|
| Maximum speed | 52 studs/s |
| Acceleration / braking limit | 155 / 220 studs/s² |
| Moving response / idle damping | 9 / 12 per second |
| Maximum angular speed | 145 degrees/s |
| Roll speed | 120 degrees/s |
| Angular acceleration limit | 700 degrees/s² |
| Mouse sensitivity | 0.0038 radians/pixel |
| Mouse smoothing response | 18 per second |
| Hull radius / sweep skin | 3 / 0.12 studs |
| Chase camera distance / height | 11 / 5.3 studs |
| Camera response / FOV | 20 per second / 85 degrees |
| Reset rate limit | 1.5 seconds |

Local forward is -Z, local right +X, local up +Y. Positive mouse X produces negative local yaw (turn right); positive mouse Y produces negative pitch (look down). Q rolls positively about local Z; E reverses it. Diagonal translation is normalized before applying the speed target. Reversing input uses the larger braking limit.

F toggles mouse capture. Focus loss, an open Roblox menu or text entry clears held keys and mouse deltas and commands braking. R, the RESET button and Roblox's reset menu request a server-generated replacement ship at the tagged FlightSpawn marker. Out-of-bounds/nonfinite positions also trigger server recovery.

## Camera and replication

The chase camera uses the ship's up vector, including full roll. Sphere sweeps clamp both desired and smoothed camera positions against solid walls. When forced inside the hull, cosmetic geometry becomes locally invisible. Camera state resets when a new ship attaches.

The chase camera looks 24 studs ahead of the ship. Raising its local height from 2.2 to 5.3 studs adds approximately 5 degrees of downward viewing elevation, placing the ship lower in the view so it obscures less of the central reticle and laser impacts. This offset rotates with the ship; it does not tilt the ship's flight orientation.

M1 initially assigned network ownership of the physical ship to its player. M3 superseded that choice: the server owns the physical assembly, and clients send bounded controls. For responsiveness, the owning client advances a separate anchored visual copy and reconciles it with server snapshots; this copy has no collision and does not affect gameplay. ReplicationFocus points at Root because there is no character. Ships use atomic streaming; the compact sandbox model is persistent.

## Local visual prediction

`FlightController` keeps a short timestamped input history, advances a client-only clone for camera/HUD/pickup presentation, then replays inputs newer than the latest owner-only server snapshot. Snapshot corrections fade over time. If snapshots stop arriving for 0.3 seconds, it resynchronizes once from the replicated physical root and continues predicting until a new snapshot arrives. This should be judged by in-Studio multi-client playtests for responsiveness and visible correction; the predictor is not a source of gameplay truth.

## Engine references

- [Mover constraints](https://create.roblox.com/docs/physics/mover-constraints)
- [VectorForce](https://create.roblox.com/docs/reference/engine/classes/VectorForce)
- [AngularVelocity](https://create.roblox.com/docs/reference/engine/classes/AngularVelocity)
- [WorldRoot / Spherecast](https://create.roblox.com/docs/reference/engine/classes/WorldRoot)
- [Network ownership](https://create.roblox.com/docs/physics/network-ownership)
