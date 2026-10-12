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

Use a custom ship controller rather than Humanoid movement. M1 must settle whether movement uses constraints or direct assembly control after an instrumented Studio slice; test collision behavior and ownership assumptions before choosing the final approach.

## Camera and HUD

The camera communicates ship orientation without implying a fixed world up. The crosshair remains stable relative to aim. Minimal speed/status text may aid tuning but must not obscure the view.

## M1 acceptance

Record tuned values and verify each independent translation and rotation axis, acceleration and braking, wall contact, full-route navigation, camera behavior, reset, and respawn. No weapon or combat behavior belongs in this milestone.
