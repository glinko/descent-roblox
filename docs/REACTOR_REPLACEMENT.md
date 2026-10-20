# SciFi Reactor Core integration — 2026-10-13

**Status: integrated, tested and saved in ProjectDescent.rbxlx.**

**Current placement upgrade:** scale 26 (twice the initial integration), 90-degree
Y rotation at (524,96,512), east-wall backing plate and four supports, cyan Neon
core with one shadow-free lamp. Solid vessel/mount proxies now block ships and
laser rays. Spawn_Reactor is (496,96,512); exit remains (512,96,488). The remaining
921 free hull cells are connected. See evidence/PLASMA_REACTOR_20261013.md for the
latest runtime and saved-file checks. The notes below describe the initial import.

## Source and license

The owner supplied the requested **SciFi Reactor Core by iedalton** as GLB.
Embedded metadata identifies the [original model](https://sketchfab.com/3d-models/scifi-reactor-core-b3fe00d6b73841a0b6b3a288efc03668)
and CC BY 4.0. Original source, SHA256, manifest and attribution are retained in
assets/reactor/. This license is separate from the existing CC0 ship/station art.

## Conversion and placement

- PrepareReactor.py reads GLB geometry, node transforms, normals and material textures.
  Texture colours are sampled into vertex colours; original PBR appearance is approximated.
- All 61,296 triangles are retained in nine material batches of at most 12,000 each.
  Packed geometry is saved in src/server/Assets/ReactorGeometry/.
- ReactorVisualService builds static DataModel-scoped mesh content and applies it at
  Workspace.Arena.PvPArena.Landmarks.ReactorLandmark.SciFiReactorCore.
- Scale 13 and -90-degree X rotation produce approximately 22.5 × 26 × 12.4 studs
  centred at (512, 96, 512). Bounds: (500.74, 83, 505.81) to (523.26, 109, 518.19).
- Original Core and ContainmentRail_1–4 become transparent only after successful
  construction. Core remains the stable anchor and lighting carrier.
- Geometry is anchored, non-colliding, non-queryable and shadow-free. The 845 hull
  walls and the separate exit at (512, 96, 488) are preserved.
- Bootstrap creates presentation remotes, including CollectPickup, before async
  construction. The final reactor build took 4.77 seconds.

## Attribution

C CREDITS in the HUD, or the C key, opens the author/source/license panel.
It includes iedalton, the exact Sketchfab URL, CC BY 4.0 URL and the adaptations.
Opening credits blocks flight input; C or Close dismisses it.
Credits also live in assets/reactor/ATTRIBUTION.txt and THIRD_PARTY_ASSETS.md.

## Verification and persistence

See evidence/REACTOR_20261013.md and JSON result. Final local one-player Play
had no Output errors or warnings: nine replicated meshes, preserved exit,
working flight/credits and 35 laser damage. A short solo sample was about 59 FPS;
four/eight-player checks remain deferred.

The saved XML matches all 48 maintained Luau sources and contains no temporary
acceptance/preview scripts. Backup: snapshots/ProjectDescent-before-reactor-20261013.rbxlx.

Opaque content is session-scoped. Every Play/server startup regenerates it from
saved data. Run tools/ApplyLicensedArt.luau through Edit MCP to restore preview
after reopening. Future public deployment still needs mesh API permission and a
live-server pipeline check; this delivery verifies local Studio only.
