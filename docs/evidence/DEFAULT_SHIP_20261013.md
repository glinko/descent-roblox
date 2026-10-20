# Default Spaceship — 2026-10-13

## Delivered model

The owner's supplied Spaceship GLB is now the default player visual, including
respawns. Embedded metadata names **Darren McNerney 3D**, the
[original model](https://sketchfab.com/3d-models/spaceship-70e786969e70447c86bc4168df8ccbcd),
and CC BY 4.0. Source, SHA256, full atlas, manifest and attribution are retained
in assets/ship/. C CREDITS exposes author, source, license and adaptations.

All 1,733 triangles, normals and UVs from 29 components are retained in one
MeshPart. The original 1024px albedo atlas is resampled to 512px; normal,
roughness and emissive maps are omitted. PrepareDefaultShip.py and
PackDefaultShip.cjs create four packed source modules. DefaultShipVisualService
rebuilds one shared static mesh/image template at startup without uploading.

Source forward is already -Z. The visual fits a 2.85-stud bounding radius,
approximately 3.079 × 1.186 × 4.648 studs, inside the unchanged radius-3 hull.
It is welded to Root, massless and non-colliding. Muzzle attachments and
server-authoritative flight are unchanged. Kenney PilotSpeeder remains an
unused earlier asset.

![Default ship](default-spaceship-20261013.png)

## Local verification

Actual PlayerScripts fixture in normal one-player Play, production minimum
still two players. Server ship was temporarily positioned in the central room.

**PASS** — DEFAULT_SHIP_20261013.json:

- DefaultSpaceship visible; PilotSpeeder absent from the live ship.
- Mesh and albedo opaque content replicate to the client.
- Full 1,733 triangles, correct license and visible author/source credits.
- Visual radius 2.8499999; collision hull remains 6 × 6 × 6 studs.
- Primary muzzle (0,0,-2.4) and laser damage 35 unchanged.
- Actual-controller strafe moved 10.78 studs.
- Respawn retained the new model and shared mesh/image contents.
- Three-second solo sample: 60.15 FPS; max frame 22.64 ms.
- Output had expected readiness messages and PASS, with no errors or warnings.
- Real C key opened the complete credit panel, then closed it.

![After respawn](default-spaceship-in-play-20261013.png)

![Credits](default-spaceship-credits-20261013.png)

## Saved result and limits

Returned to Edit and saved ProjectDescent.rbxlx through native Ctrl+S.
Saved XML matches all 63 maintained sources; 845 hull walls, 845 textured faces
and 47 original accents remain. No temporary fixture/preview scripts or test
attributes were saved. File size: 13,030,939 bytes. See
DEFAULT_SHIP_SAVED_20261013.json. Backup:
snapshots/ProjectDescent-before-default-ship-20261013.rbxlx.

Close-up used a temporary anchored mesh under Runtime, removed immediately
after capture. No preview ship was added to the saved place.

This is local Studio verification, not a multiplayer benchmark. Four/eight-player
checks remain deferred. Opaque content regenerates on Play; ApplyLicensedArt
restores Edit templates. Future public deployment still needs mesh/image API
permission and live-server checks. Nothing was published or uploaded.
