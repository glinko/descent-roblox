# Verification

## Ship destruction

DestructionAcceptance.server.luau and DestructionAcceptance.client.luau are temporary
solo Play fixtures, installed as DestructionServerProbe and DestructionClientProbe.
The server cycles through five airframes, sends laser/shield/missile visual intents,
eliminates each through the real lifecycle and verifies selection/respawn/hull/damage.
The client observes actual events, frame advancement, fragment motion, two-collider
limit, deduplication, Aether core behavior and full cleanup. Record both workspace
result attributes before stopping Play. Never save the fixtures.

DestructionNetwork.server.luau / .client.luau are temporary Edit fixtures named
DestructionNetworkServerProbe / DestructionNetworkClientProbe, guarded by the
StudioTestService args kind DestructionNetwork. ExecuteMultiplayerTestAsync(2,...)
tests real client FirePrimary intents, authoritative kill/score/respawn and both
client presentations. Stop the test, remove both fixtures and result attributes,
then run VerifySavedDesign.py. Four/eight-client runs remain deferred.

## Plasma and solid reactor acceptance

PlasmaReactorAcceptance.server.luau and PlasmaReactorAcceptance.client.luau are
temporary Play fixtures (PlasmaReactorServerProbe / PlasmaReactorClientProbe).
Server places the ship in the central room, then fixtures exercise idle/moving
three-nozzle FX, settling, a sustained thrust into the reactor vessel, reverse
recovery, the exit approach, respawn, scale/core light and unchanged 35 damage.
The server probe creates only a temporary test remote; stop Play before saving.
Keep the client viewport active. Record FPS separately without screenshot capture
during the sample. Independently validate obstacle-aware clearance of all spawns
and connectivity of the remaining free hull cells.

## Default ship acceptance

DefaultShipAcceptance.client.luau is a temporary LocalScript named
DefaultShipAcceptanceProbe under the actual PlayerScripts during one-player Play.
After server readiness, position the server ship at (512,160,520), looking toward
(512,160,488), and keep the client viewport active. Read Result. It checks the
new default mesh and atlas replication, 1,733 triangles, attribution, unchanged
6-stud collision hull and muzzles, actual-controller strafe, respawn content reuse,
35 damage and a short solo frame sample. Stop Play before saving.

## Station texture acceptance

StationTextureAcceptance.client.luau runs as a temporary LocalScript named
StationTextureAcceptanceProbe under the actual player's PlayerScripts in normal
one-player Play. Put the server ship at (512,160,520), facing (512,160,488), and
keep the client viewport active. Read its Result attribute. It checks one textured
interior face on each of 845 collision walls, both shared opaque image contents,
32-stud tiling, unchanged exit/damage, actual-controller flight and a short solo
frame sample. Stop Play before saving. No production config override is needed.

## Reactor acceptance

ReactorAcceptance.client.luau runs as a temporary LocalScript named
ReactorAcceptanceProbe under the actual player's PlayerScripts in one-player Play.
Wait for server readiness, then put the server ship near (485, 96, 512), facing
the reactor centre. Keep the client viewport active. It checks nine opaque meshes,
61,296 triangles, batch limits, cosmetic collision flags, hidden old parts,
preserved exit, credits/modal input, real-controller flight and 35 damage.
Read its Result attribute. The three-second frame sample is a solo observation.
Also exercise the real C key and inspect the credits screen. Stop Play to dispose
of the fixture before saving; keep production match configuration unchanged.

## Licensed art acceptance

`CC0ArtAcceptance.client.luau` runs only as a temporary LocalScript under the actual player's PlayerScripts during normal one-player Play (production match remains Waiting). It checks opaque mesh replication, a ship visual inside the unchanged collision hull, a clear centre ray, real-controller strafe, all 74 non-colliding scene meshes, and model preservation after a server respawn. Read its `Result` attribute. Its three-second frame sample is a solo observation, not a multiplayer performance benchmark. Stop Play to dispose of the fixture before saving.

## Laser resume acceptance

`LaserResumeAcceptance.server.luau` and `LaserResumeAcceptance.local.luau` are temporary one-player Studio Play fixtures. Install them as `HeatFixServerProbe` in ServerScriptService and `HeatFixClientProbe` in StarterPlayerScripts; temporarily set only MatchConfig.MinimumPlayers to 1. Keep the Client viewport active. The client waits for the camera and viewport to finish loading before reporting readiness. Read `Workspace.HeatFixResult` for the server-authoritative result.

The run checks interrupting proportional cooling, residual heat and the remaining overheat deadline, the six-second full-overheat lock, automatic recovery while held, trigger-tap cadence, unchanged 35 damage, a clear camera center ray, and a side-mounted weapon panel. Separately exercise real mouse down/up/down to check local predicted tracers while ordinary cooling is interrupted. Stop Play, remove both probes and all HeatFix attributes, restore the two-player minimum, and compare maintained sources before saving. Never save fixtures into the place.

## Design acceptance

`DesignSoloAcceptance.server.luau` uses one temporarily enabled pilot with 20/2/12-second test timers and the same client probe. It flies through all three pickups with the real controller override, then exercises death/respawn after the escape checkpoint. Like the two-client probes it belongs only in a temporary test DataModel; restore production configuration and remove it before saving.

`DesignServerAcceptance.server.luau` and `DesignClientAcceptance.local.luau` are temporary StudioTestService fixtures for exactly two clients. Install them outside synced production source roots, use short test-only MatchConfig timers (35/2/12 seconds, ready 1/results 2), and call `ExecuteMultiplayerTestAsync(2, {kind="DesignAcceptance"})` from Edit. A client-ready handshake accounts for slow Windows client startup.

They verify connected hull membership, separated/occluded spawns, respawn selection, server-authoritative pickup intents after controlled repositioning, a genuine one-shot remote and 35 damage, local settings, checkpoint death/respawn survival eligibility and uninterrupted Escape. Restore production MatchConfig, remove both probes and test attributes, and confirm source consistency before saving. They must never be included in the saved place.

Milestone acceptance runs in local Roblox Studio, using its built-in MCP.

## M1 engine acceptance

FlightAcceptance.client.luau is a Studio-only test LocalScript. During Play, create an unparented LocalScript, copy the file into Source, set its Suite attribute to axes, route, collisions, respawn or fullTurns, then parent it to LocalPlayer.PlayerScripts. Run suites sequentially. The script creates a child M1AcceptanceResults folder with Status, Error and Records JSON. Inspect and save those results through MCP before stopping Play.

The fixture runs in the actual client script context and exercises the live controllers and Roblox physics. Isolated axis tests reset pose/velocity; route tests fly continuously between waypoints without teleporting. Collision tests apply thrust into real walls and reverse away. Respawn tests use the server RemoteEvent and verify the replacement ship.

These test scripts are not synchronized into StarterPlayer and must not be saved into the place. Stop Play to dispose of all test-only instances. Also test the real W/S/A/D/Space/Ctrl/Q/E keys and mouse input through Studio MCP, because the physical suites inject a Studio-only InputController override and do not validate device mapping by themselves.

ServerRespawnOwnership.server.luau runs as a temporary server Script with RunContext.Server in ServerScriptService during Play. It checks reset rate limiting, one ship per player, ownership, replication focus, no Humanoid and reserved muzzle markers. Read workspace.Runtime.M1ServerResult before stopping.

Do not call stateful controller/service modules directly from MCP's command context: it has a different require cache from running gameplay scripts. Install the actual LocalScript/Script fixtures to exercise the real module state. Keep Studio's game viewport active during client simulation and capture.
