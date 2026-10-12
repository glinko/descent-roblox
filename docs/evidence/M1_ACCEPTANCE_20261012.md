# M1 Flight Sandbox — acceptance

Date: 2026-10-12. Revision: Git tag m1-flight-sandbox. Local place: ProjectDescent.rbxlx.

## Implemented

- Original welded ship with Root, spherical CollisionHull, Visual, PrimaryMuzzle and SecondaryMuzzle attachments. No Humanoid or avatar is used for movement.
- Six independent translation directions; mouse pitch/yaw; Q/E roll; bounded acceleration, strong idle braking, normalized diagonal input and angular acceleration smoothing.
- Ship-relative chase camera, full roll, wall clearance, crosshair, speed/status HUD, cursor toggle and reset button.
- Server-created replacement ships, reset rate limiting, join/leave cleanup, tagged safe spawn and out-of-bounds recovery.
- Original greybox: 173 interior cells, 332 anchored wall tiles, four colored room/shaft markers, two horizontal passages and two vertical shafts. Main route centers are (0,160,0), (160,160,0), (160,240,0), (0,240,0).
- All 11 maintained Luau sources synchronize through the five M0 roots. The test fixtures and scene builder are stored on disk outside those roots.

## Engine checks

Detailed measured records are in M1_RESULTS_20261012.json and M1_FINAL_CHECKS_20261012.json. All physics checks run in actual client LocalScripts with the live FlightController and Roblox physics. Isolated axis fixtures set initial pose/velocity; route traversal applies input continuously and does not teleport between waypoints.

| Scenario | Evidence |
|---|---|
| Six translation directions at three orientations | 18 checks passed, including arbitrary tilt and upside-down roll. About 12.3–13.1 studs of movement during 0.4-second thrust; negligible cross-axis drift. |
| Braking after each translation | Speed below 0.041 studs/s after 0.6-second idle. |
| Pitch/yaw/roll at three orientations | 9 checks passed; measured rotation axis dot product at least 0.9999999. Angular velocity nearly zero after release. |
| Diagonal speed | About 49.1 studs/s during initial acceleration, below the 52-stud/s cap. |
| Continuous full pitch/yaw/roll turns | Each exceeded 2π radians with no camera inversion. Minimum ship/camera up-vector dot remained above 0.98. |
| Complete loop in both directions | All eight waypoints reached, including both shafts. Maximum measured route speed 44.2 studs/s; arrival error about 1.1 studs. Repeated after server replacement. |
| Slow and full-thrust wall contact | Hull stayed inside the wall at Z≈36.01; reverse input moved it to Z≈15.24 without trapping or tumbling. |
| Roof contact away from shaft opening | Reversed away from the ceiling and retained control. |
| Respawn | Replaced ship in about 0.07 seconds, kept one ship, restored safe position/camera and flew again. |
| Real keyboard mapping | W/S/A/D/Space/Ctrl moved along the expected independent axes; Q/E produced opposite roll signs. |
| Real mouse mapping | Relative Win32 SendInput +48 X produced negative local yaw; +48 Y produced negative local pitch. |
| F cursor toggle | Cursor-free W did not move the ship; HUD reported cursor free and MouseBehavior.Default. F restored flight input. |
| R and HUD RESET | Returned to the tagged safe start. A marker on the old ship disappeared after clicking RESET, confirming replacement. |
| Server reset/ownership | First reset accepted, immediate second rejected; exactly one ship; correct network owner and ReplicationFocus; no Humanoid; both muzzle markers present. |

## Fixes and test context

- Initial character-free streaming left Root unavailable. ShipService now sets ReplicationFocus to Root; ships stream atomically and the compact arena is persistent.
- Client binding waits for replicated ownership attributes, preventing model-arrival races.
- Studio's game viewport must be active for client rendering. The early viewport capture stalled while inactive; native Computer Use activated it and subsequent viewport captures succeeded.
- MCP command context has a separate module require cache. Early direct module-state probes did not inspect live gameplay state; actual runtime LocalScript/Script fixtures replaced that method. A direct server-module probe generated temporary duplicate runtime ships; stopping Play discarded that diagnostic state. It is not in the saved place.
- Virtual absolute mouse input did not emit locked-cursor deltas. Added relative SendInput mouseDelta to the existing local desktop controller and verified real yaw/pitch with it.
- Standard player list overlaid RESET; M1 hides that list. Bootstrap Output and the final runtime fixture report passed, with no unexplained error or warning.

## Save and reopen

- Saved ProjectDescent.rbxlx through Studio, closed it and reopened the canonical repository file.
- Reopened local MCP session d96fbe66-c2df-4f0b-bd8b-6b1b8e62c4da retained all five Script Sync icons, 11 maintained script instances, the persistent sandbox and the FlightSpawn tag.
- Parsed the saved XML and compared all 11 script sources with disk files after normalizing line endings: all matched. Runtime Ships/Runtime folders were empty in Edit and no acceptance fixture was saved.
- Started Play from the reopened file, verified real W movement and braking, R reset and Scriptable camera, then stopped and confirmed Edit mode.
- Clean final Output contained exactly `[Project Descent] M1 server ready` and `[Project Descent] M1 client ready`, with no warnings/errors.

## Scope and limits

This gate verifies a functional local flight sandbox and measured response. Player judgement of subjective flight feel remains welcome. Client-owned physics is not competitive anti-cheat; multiplayer/authority validation remains M3. No weapons, health, combat, pickups, matchmaking, progression or publishing were added.

## Viewport

![M1 flight sandbox](m1-flight-sandbox-20261012.jpg)
