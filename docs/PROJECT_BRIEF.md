# Project brief

## Vision

Build a small, playable Roblox arena shooter around fast six-degree-of-freedom ship movement through enclosed rooms, shafts, and tunnels. The game takes inspiration from classic 3D tunnel shooters without reusing their protected names, maps, art, models, sounds, or other assets.

The first deliverable is a movement sandbox that is satisfying to pilot. Weapons and match systems come only after that movement slice is verified.

## Player promise

Players pilot a compact ship through spaces with no fixed up direction, rotate freely, avoid walls, and later fight other players in short matches.

## Control target

- W/S: forward and backward thrust.
- A/D: left and right strafe.
- Space/Ctrl: vertical thrust.
- Mouse: pitch and yaw.
- Q/E: roll.
- Later: primary weapon and secondary weapon on mouse buttons.

Controls must be configurable or adapted for supported devices before a public release. Mouse-lock and the exact pitch sign are implementation details to validate during M1.

## First playable slice

M1 contains one ship, responsive arcade flight, collision, a clear chase/ship-relative camera, a crosshair, respawn, and a compact greybox route with horizontal passages and a vertical shaft. It contains no weapons or multiplayer match rules.

## Product boundaries

The initial game should stay small: one place, one flight sandbox, one compact arena, and a few well-defined systems. Do not begin with a lobby, matchmaking, ranked play, battle pass, daily quests, monetization, or a large framework.

## Design constraints

- Flight is arcade-like and damped; it is not a realistic inertial simulator.
- There is no gameplay Humanoid controller.
- Server-owned decisions are authoritative once combat and multiplayer exist.
- Greybox geometry and placeholder ship parts are original and built locally.
- All external models, sounds, and images require an explicit later decision.
