# Verification

Milestone acceptance runs in local Roblox Studio, using its built-in MCP.

## M1 engine acceptance

FlightAcceptance.client.luau is a Studio-only test LocalScript. During Play, create an unparented LocalScript, copy the file into Source, set its Suite attribute to axes, route, collisions, respawn or fullTurns, then parent it to LocalPlayer.PlayerScripts. Run suites sequentially. The script creates a child M1AcceptanceResults folder with Status, Error and Records JSON. Inspect and save those results through MCP before stopping Play.

The fixture runs in the actual client script context and exercises the live controllers and Roblox physics. Isolated axis tests reset pose/velocity; route tests fly continuously between waypoints without teleporting. Collision tests apply thrust into real walls and reverse away. Respawn tests use the server RemoteEvent and verify the replacement ship.

These test scripts are not synchronized into StarterPlayer and must not be saved into the place. Stop Play to dispose of all test-only instances. Also test the real W/S/A/D/Space/Ctrl/Q/E keys and mouse input through Studio MCP, because the physical suites inject a Studio-only InputController override and do not validate device mapping by themselves.

ServerRespawnOwnership.server.luau runs as a temporary server Script with RunContext.Server in ServerScriptService during Play. It checks reset rate limiting, one ship per player, ownership, replication focus, no Humanoid and reserved muzzle markers. Read workspace.Runtime.M1ServerResult before stopping.

Do not call stateful controller/service modules directly from MCP's command context: it has a different require cache from running gameplay scripts. Install the actual LocalScript/Script fixtures to exercise the real module state. Keep Studio's game viewport active during client simulation and capture.
