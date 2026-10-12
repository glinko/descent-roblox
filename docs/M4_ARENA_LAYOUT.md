# M4 PvP arena layout

## Layout

The arena is a second original play space. It is centered at `(512, 160, 512)` so it sits apart from the preserved M1 FlightSandbox. Its intended interior envelope is approximately `336 × 176 × 336` studs, with 16-stud grid cells and frictionless concrete boundary panels. The generated model's measured bounding box, including the outer wall thickness, is `338 × 178 × 338` studs.

The main level has a 5×5-cell central hub and four side hubs to the north, east, south, and west. A cross of tunnels joins the hubs; a square outer loop gives each side hub an alternate route. A two-cell-wide diagonal tunnel cuts across the southeast quadrant. Important rooms therefore have a cross route, a loop route, and—at the side hubs—vertical alternatives.

The upper loop is 64 studs above the main level. The lower loop is 64 studs below it and centers on an original reactor landmark. Two-cell-wide shafts at the central and four cardinal hubs connect the levels. The M1 map remains unchanged beside the new arena.

```text
                         NORTH VAULT
                      /       |       \
             WEST HUB ─── CENTRAL HUB ─── EAST HUB
                 |       \ diagonal /       |
                 |         SE bypass         |
                 └────── SOUTH BRIDGE ───────┘

        Upper loop: 4 hubs + central hub, connected by shafts
        Main level: cross + outer loop + diagonal shortcut
        Lower loop: 4 hubs + reactor chamber, connected by shafts
```

The 16-stud cells are converted to walls by collecting exposed cell faces and merging adjacent coplanar tiles into rectangular Parts. This keeps the voxel layout convenient to author while avoiding hundreds of tiny wall Instances. The Studio build produced 845 merged wall panels around 925 connected interior cells. A topology check rejects disconnected cells, missing named entrances, or dimensions outside the compact map range before writing the DataModel.

## Spawns

Eight markers are tagged `FlightSpawn`, assigned unique indices 1–8, and given priority 100. They cover two central positions, the four main side hubs, the upper hub, and the reactor. Studio inspection confirmed all eight tags and unique indices. `SpawnService` selects the highest-priority marker group, sorts it by `SpawnIndex`, and assigns a stable marker to each of up to eight player slots. The existing M1 marker stays tagged at priority 0 and remains the fallback if the new arena has not been built.

## Applying the builder

`tools/BuildPvPArena.luau` was run in the **local Roblox Studio Edit DataModel** through Studio MCP on 2026-10-12. It created only `Workspace.Arena.PvPArena`; inspection confirmed that it preserved the M1 sandbox, Baseplate, and SpawnLocation. It refuses to replace an already-complete arena. If a previous execution leaves its own model marked `BuildState="Building"` and `BuilderId="ProjectDescent.BuildPvPArena.v1"`, it removes only that incomplete generated model before retrying.

## Acceptance status — 2026-10-12

M4 acceptance passed in local Roblox Studio. The saved `ProjectDescent.rbxlx` was reopened before the final Play checks; inspection confirmed the arena and M3 services persisted. The builder reports one connected component, 925 interior cells, 845 merged wall panels, eight spawn points, and intended interior bounds of `336 × 176 × 336` studs. The measured model bounds are `338 × 178 × 338` studs.

- [x] Apply the builder and verify it preserves the existing M1 scene, Baseplate, and SpawnLocation.
- [x] Confirm one connected component, valid authored entrances, 925 interior cells, and 845 merged wall panels.
- [x] Confirm eight unique tagged spawn markers with indices 1–8, priority 100, and at least four studs of wall clearance.
- [x] In a one-client Play session, fly the main cross and outer loop clockwise and counterclockwise, the diagonal shortcut in both directions, and the upper and lower loops in both directions.
- [x] Traverse the central and four cardinal vertical shafts upward and downward. Health stayed at 100.
- [x] Verify spawn protection during its active interval: `SpawnProtected=true` and `SpawnShield` were present at 0.75 seconds; both cleared by 2.32 seconds, consistent with the configured 2-second duration.
- [x] In the two-client test, verify two live server-owned ships use distinct indexed spawn markers.
- [x] Contact the east boundary and a ceiling while rolled; the ship stayed alive, did not tunnel through the wall, and recovered under reverse input.
- [x] Review the viewport for the connected greybox layout and save an overview at [evidence/m4-arena-overview-20261012.jpg](evidence/m4-arena-overview-20261012.jpg).
- [x] Confirm final Play Output contains only the expected M3 server/client readiness messages, stop Play, and leave Studio in Edit mode.
- [x] Confirm the owner-saved place contains `PvPArena`, `FlightSandbox`, `FlightService`, `ScoreService`, and the updated `PROJECT DESCENT` HUD title; reopen it successfully.

The static overview shows the cross, outer loops, diagonal connection, and stacked levels. The levels overlap in a top-down view, as expected for this 3D layout; no sealed connector or colliding HUD label was visible, and the routes were confirmed by flying them. No geometry change was needed. Lighting, color coding, and in-world wayfinding remain polish work for a later milestone. The deferred four- and eight-client scale tests were not run.

Detailed runtime coordinates, collision observations, spawn protection timing, Output, and save/reopen evidence are in [evidence/M4_BUILD_20261012.md](evidence/M4_BUILD_20261012.md).
