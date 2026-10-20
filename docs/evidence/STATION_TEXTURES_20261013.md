# Generated station wall textures — 2026-10-13

## Delivery

Two new steel-panel textures were generated with the built-in image_gen tool
using the owner's three supplied pictures as style references. Original PNGs,
generation prompts, hashes and runtime dimensions are in assets/textures/station.
Original artwork is 1254×1254; runtime images are resampled to 512×512 RGBA.
Pixel data is Zstandard-compressed into nine small source modules so each is
below Studio's 200,000-character direct Source assignment limit.

StationTextureService creates two shared static DataModel image contents and
tiles them over all 845 interior hull faces at 32 studs per repeat. Thin edges
and outside faces are unchanged. A cached interior-cell lookup selects the
visible side; offsets align the pattern across neighbouring wall panels.

- 429 light faces in the main/upper station.
- 416 dark faces in the service area and lower/reactor zones.
- Existing wall colours provide a slight zone tint.
- No new collision parts, lights, particles, remote streams or frame callbacks.
- Original reactor, escape trigger and 35 laser damage retained.

The generated pattern is repeated with Texture; no assertion of pixel-perfect
opposite-edge equality is made. Original large material maps and normal maps
are not loaded. Images are session-scoped and regenerate on Play; the existing
ApplyLicensedArt helper now restores the texture preview in Edit as well.

## Local acceptance

Normal production-config one-player Play. A temporary LocalScript fixture under
the actual PlayerScripts checked all 845 faces, opaque client image replication,
content reuse, 32-stud scale, hull collision, exit, damage and actual-controller
strafe. Server ship was temporarily placed in the central room before the test.
Stop Play disposed of the fixture before saving.

**PASS:** flight displacement 9.77 studs; short three-second solo render sample
59.99 FPS, maximum frame 19.46 ms. Output had only expected readiness messages
and PASS, with no runtime errors or warnings. See STATION_TEXTURES_20261013.json.
This is not a multiplayer benchmark; four/eight-player checks remain deferred.

![Main station](station-textures-light-20261013.png)

![Reactor room](station-textures-reactor-20261013.png)

## Persistence

Studio's Ctrl+S hit a Windows rename access error. Studio successfully wrote
ProjectDescent_AutoRecovery_drofCl.rbxlx under its AutoSaves folder. The read-only
saved-file verifier checked that recovery XML before copying it over canonical
ProjectDescent.rbxlx; the canonical file was then verified again.

Result: 58 maintained sources match, 845 walls, 845 textured faces, 47 original
accent parts, damage 35, no temporary scripts/test attributes. Saved file size:
12,456,152 bytes. See STATION_TEXTURES_SAVED_20261013.json. The pre-change place
is retained in snapshots/ProjectDescent-before-wall-textures-20261013.rbxlx.

The experience and images were not uploaded. Future public deployment must
validate image/mesh API permissions and the live-server content pipeline.

## Regeneration

Run PrepareStationTextures.py with bundled Python/Pillow, then
PackStationTextures.cjs with Node >=24. Synchronize Assets and Services into
Studio, then use ApplyLicensedArt for Edit preview or start Play.

API references: [Texture](https://create.roblox.com/docs/reference/engine/classes/Texture),
[EditableImage](https://create.roblox.com/docs/reference/engine/classes/EditableImage),
[AssetService](https://create.roblox.com/docs/reference/engine/classes/AssetService).
