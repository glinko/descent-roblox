# M7 readability and performance notes — 2026-10-12

## Starting state

- Local place: `ProjectDescent.rbxlx`, connected Studio instance `ProjectDescent.rbxlx`.
- Studio was in Edit before the baseline. A one-client local Play run was started and stopped through Studio MCP.
- Startup Output contained the expected M5 pickup and M6 server/client readiness messages only; no Project Descent errors or warnings were returned.
- The owner confirmed that the saved M6 place had been reopened and checked before this M7 work. That reopen confirmation is user-reported, not a reload performed in this session.

## SceneAnalysisService baseline

Measured in one local Play client from the active viewport. Triangle and draw-call counts are view-dependent; keep the same camera view when comparing later captures.

| Measurement | Result |
|---|---:|
| Visible triangles, total | 1,394 |
| Opaque triangles / draw calls | 1,034 / 6 |
| UI triangles / draw calls | 360 / 3 |
| Runtime instances scanned | 1,598 |
| 3D object instances | 1,235 |
| Parts in the measured DataModel | 1,227 |
| Loaded animation clips | 0 |
| Audio memory | 116,522 bytes, all under Roblox CoreGui sounds |

The scene is well below the scene-analysis reference range of roughly 800k triangles and 600 draw calls for a 60 FPS target. The authored arena is mostly simple parts. The unparented-instance report contained 10 instances under Roblox's default `StarterPlayer.PlayerModule` tree; it did not name a Project Descent script. No cleanup change was indicated by this snapshot.

## M7 implementation and solo verification

- Added a first-run Flight Briefing for keyboard/mouse controls, match goal, health/shield, pickup use, cursor capture, and the current missile limitation. `H` toggles it; `F` releases/captures the cursor. A local W-key hold left the ship stationary while the briefing was open.
- Simplified the always-visible controls line, aligned scoreboard columns with a monospaced font, and enlarged the match subtitle. A Studio MCP capture showed the briefing, match banner, scoreboard, hull, and controls without overlap in the measured viewport.
- The final briefing body used 91 of its 116 vertical pixels; the full scoreboard header measured 198 pixels inside its 320-pixel panel. The labels explicitly explain `SCORE`, `KILLS`, and `DEATHS`.
- Added a shooter hit marker and a shield/hull notice for the damaged player. CombatService sends these only after the server raycast and damage/ship-state checks. A server-to-client event probe showed the marker and `SHIELD HIT` UI; it did not exercise a two-player raycast.
- Solo Play Output contained only the expected M5 pickup and M6 server/client ready messages. The briefing opened and closed with H, mouse behavior changed between Default and LockCenter as expected, and no Project Descent runtime error was reported.
- Added four original synthesized WAV cues under `assets/audio`: laser shot, hit confirm, shield hit, and hull hit. They were subsequently uploaded with the owner's approval and connected to AudioController; all four loaded and completed playback in a solo server-event probe. See [audio evidence](M7_AUDIO_20261012.md). The project remains unpublished.

## Post-change scene snapshot

- Total runtime instances: 1,618; 1,235 3D objects; 1,227 Parts; 90 script-category instances.
- The measured view remained at 1,394 visible triangles and 8 draw calls. The arena still has 1,227 Parts; M7 added UI/scripts, not world geometry.
- Loaded animation clips: 0. The unparented-instance report again named only 10 instances in Roblox's default `StarterPlayer.PlayerModule` tree; no Project Descent module was listed.
- Relative to the initial snapshot, visible triangles were unchanged and the scene remained far below the SceneAnalysisService reference range. No geometry optimization was indicated by this pass.

## Owner-reported manual checks

- The post-reboot two-client server-authoritative hit and UI feedback path passed: shooter confirmation/visible marker, target hull reduction, and visible `HULL HIT` notice are recorded in [M7 two-client evidence](M7_TWO_CLIENT_20261012.md).
- On 2026-10-12 the owner confirmed that the uncoached closed-test walkthrough and human listening check were completed and passed. Detailed participant comments and device/resolution were not supplied, so no issue-free result is inferred.
- The updated M7 DataModel is saved in `ProjectDescent.rbxlx`. All nine changed/new source scripts match the saved XML; the temporary session guard was removed before saving.
- Keep four/eight-client M3 runs deferred by owner direction.
