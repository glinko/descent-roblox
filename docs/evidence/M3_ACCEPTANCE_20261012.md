# M3 Multiplayer Foundation — acceptance status

Date: 2026-10-12. Place: local `ProjectDescent.rbxlx`. Source: M3 files under `src/`. The two-client scenario passed. The owner has deferred four- and eight-client scale runs until Windows resources have been cleaned up; the earlier four-client attempt failed to start because the local machine ran out of memory. Eight-client testing was not attempted.

## Clean two-client acceptance

Tested in local Roblox Studio using **Test → Start Test Session → Server and Clients** with `Player1` and `Player2`.

- The server reported exactly two players and exactly two ships (`Ship_-1` and `Ship_-2`). Each ship had `FlightAuthority="Server"`; `GetNetworkOwner()` returned `nil` for both Root assemblies.
- Both clients saw both ships. A normal W-key input moved Player1's ship from `(0, 160, 0)` to approximately `(34.9, 167.7, 0)` over the input and braking interval. Server accepted-input count increased by 46; the rejection count stayed at zero during normal input.
- Sending an out-of-order sequence value (`0`) increased the server rejection count from 0 to 1 while regular input continued. The server did not accept that packet or rewind the input sequence.
- For a deterministic laser check, the server test setup placed the two ships face-to-face 20 studs apart. Player1 sent three valid fire intents. Server health for Player2 went from 100 to 0, Player2 became dead and its ship was removed; Player1 gained one kill and one score point, and Player2 gained one death.
- Both client HUDs showed the same table (`Player1 1/1/0`, `Player2 0/0/1`) and the same `Player1 > Player2` kill feed.
- After the configured respawn delay, the server reported Player2 alive with 100 HP and one replacement ship. The total returned to two ships.
- Kicking Player2 for the disconnect check and waiting for `PlayerRemoving` to settle left one player and one ship; no `Ship_-2` remained.

## Output and warnings

- Server Output contained `[Project Descent] M3 server ready`; the two clients printed `[Project Descent] M3 client ready`. The clean two-client rerun had no Project Descent runtime errors, including no error from the earlier temporary diagnostic fixture.
- Studio's simulated users use negative local UserIds, and Roblox CoreGui emitted `Invalid value for enum CreatorType` plus dependent PlayerList/TopBar module messages. These are Roblox CoreScripts messages in local Server & Clients testing; the custom HUD and replication checks above worked.
- Studio's simulated clients printed `[Project Descent] Roblox reset menu unavailable; use R or RESET button`. The custom Reset/R fallback remained available. This known Studio warning does not affect the tested flight/combat path.
- The first preliminary M3 run had a temporary fixture ordering error. It is not counted as the clean two-client run above. The diagnostic LocalScript remains in the unsaved Edit DataModel and must not be included in the saved place; it is absent from the saved `ProjectDescent.rbxlx` and from Git/source files.

## Four-client attempt and resource limit

Studio's local player-count control was set to four. Startup produced `RunService:fireRenderStepEarlyFunctions unexpected error while invoking callback: not enough memory`; after waiting, the server DataModel reported zero players and zero ships. This is a failed scale test, not a four-client pass. At the time, Windows reported 7.9 GB total RAM, 1.6 GB free physical RAM, and 1.9 GB free virtual memory. The observed Roblox Studio processes were already using about 9 GB of combined private memory, including the editor, server and partially launched local clients.

Eight clients were not attempted because the prerequisite four-client session did not pass and the local Studio run hit the machine's memory limit.

After the OOM, the Studio MCP stop command returned `Game Stopped`, but `get_studio_state` continued to report Play with Server and Client DataModels. The local computer-use runtime then failed with `failed to write kernel assets: The system cannot find the path specified`, so I could not confirm **Test → End Session** or return the editor to Edit mode. The current Studio session needs a clean end before another scale attempt or place save.

## Gate status

- [x] Two distinct players and exactly one server-owned ship per player.
- [x] Normal client movement reaches the server simulation and replicates to the shared place.
- [x] A stale input sequence is rejected; normal controller traffic had no rejection during the movement sample.
- [x] Server-authoritative damage, death, score, kills, deaths, kill feed and respawn were observed across both clients.
- [x] Disconnect cleanup removes the departing player's ship.
- [x] Clean two-client Project Descent Output; remaining Roblox CoreGui and Studio reset-menu messages are described above.
- [ ] Four-client ship count, ownership, movement and cleanup — startup failed with `not enough memory`.
- [ ] Eight-client ship count, ownership, movement and cleanup — not attempted after the four-client failure.
- [ ] End the failed Studio test session and return to Edit mode; the MCP stop command did not end the test session.
- [ ] Save the cleaned M3 DataModel. The saved place is still pre-M3; the temporary in-memory diagnostic fixture has not been deleted or saved.
- [ ] Commit M3 after the project scaling and save gates are resolved.

M3 scale acceptance remains pending by owner direction. After Windows resources are cleaned up and Studio is recovered to Edit mode, rerun four clients and then eight. The owner explicitly authorized M4 work to proceed before those scale runs. The saved place is still pre-M3 and must be brought current before the next milestone is tested in Studio.
