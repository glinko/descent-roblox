# Licensed sci-fi art selection — 2026-10-13

The owner explicitly authorized third-party model integration for this pass.
Downloads are from the authors' official sites. Geometry only is used; no Toolbox
scripts, engine projects, installers, paid models, or gameplay logic were imported.

| Source | Selected model | Triangles | Use |
|---|---|---:|---|
| [Kenney Space Kit](https://kenney.nl/assets/space-kit) | craft_speederD | 322 | Previous player visual, retained |
| [Kenney Space Kit](https://kenney.nl/assets/space-kit) | machine_generatorLarge | 126 | Four reactor-room generators |
| [Kenney Space Station Kit](https://kenney.nl/assets/space-station-kit) | display-wall | 86 | Four wall terminals |
| [Quaternius MegaKit Standard](https://quaternius.com/packs/modularscifimegakit.html) | WallAstra_Straight_Flat | 124 | 55 repeatable wall skins across seven zones |
| [Quaternius MegaKit Standard](https://quaternius.com/packs/modularscifimegakit.html) | Prop_Vent_Small | 210 | Seven ventilation grilles |
| [Quaternius MegaKit Standard](https://quaternius.com/packs/modularscifimegakit.html) | Prop_Crate3 | 204 | Four service/storage crates |

All selected sources list **CC0-1.0**. Author license copies are in
`assets/import/KENNEY_LICENSE.txt` and `QUATERNIUS_LICENSE.txt`; exact selection,
dimensions and triangle counts are in `assets/import/manifest.json`.

## Other evaluated collections

### Default ship: Spaceship (CC BY 4.0)

- **Spaceship** by **Darren McNerney 3D**, selected and supplied by the owner.
  [Original model](https://sketchfab.com/3d-models/spaceship-70e786969e70447c86bc4168df8ccbcd).
- Embedded GLB metadata identifies CC BY 4.0. Source, SHA256, atlas, manifest and
  attribution notice are retained in assets/ship/. This is not CC0.
- All 1,733 triangles and UVs are retained; 29 static components become one
  MeshPart. Albedo is resampled to 512px; normal, roughness and emissive maps are
  omitted. Scale fits the unchanged flight hull; source forward is -Z.
- Author, exact source URL, license URL and adaptation notice are in C CREDITS.
  Preserve attribution in future distributions. Kenney PilotSpeeder is retained
  as a prior asset, rather than the current player visual.

### Installed separately: SciFi Reactor Core (CC BY 4.0)

- **SciFi Reactor Core**, author **iedalton** ([author](https://sketchfab.com/iedalton),
  [original model](https://sketchfab.com/3d-models/scifi-reactor-core-b3fe00d6b73841a0b6b3a288efc03668)).
- License: [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/),
  identified in the supplied GLB metadata. This is not CC0.
- Original GLB, SHA256, geometry manifest and attribution are in assets/reactor/.
- Full 61,296 triangles in nine mesh parts replace the sphere/rails. Scale,
  orientation and materials were adapted for Roblox; texture colour samples
  become vertex colours, with original PBR maps omitted from runtime.
- C CREDITS exposes author, exact source URL, license URL and modification notice.
  Retain attribution in future distributions. See REACTOR_REPLACEMENT.md.

- [Quaternius Ultimate Spaceships](https://quaternius.com/packs/ultimatespaceships.html): 10 ships with five variants each, CC0. Suitable for later cosmetic variety; the compact 322-triangle Kenney speeder fits our current 3-stud hull with a smaller rendering budget.
- [Quaternius Sci-Fi Essentials](https://quaternius.com/packs/scifiessentialskit.html): useful animated robots and props, CC0; its free Standard tier contains a subset. Robots require an AI/PvE milestone and are not installed into the current PvP rules.
- [Quaternius Ultimate Space Kit](https://quaternius.com/packs/ultimatespacekit.html): 92 assets, CC0; broader outdoor/planetary content has lower priority for an enclosed station.
- MegaKit Pro/Source are paid tiers. Only the author's free Standard archive was downloaded, through its official itch.io page.
- [Sci-Fi Power Reactor by Just-Peeps](https://sketchfab.com/3d-models/sci-fi-power-reactor-442645aaebe74e648ec1460f429ee1ba) matches the brief's 8.6k triangles and lists CC Attribution. It is a possible later hero asset, but adds nearly as many triangles as this entire first station detail pass and requires its own attribution record. The current integration uses the lighter CC0 generator. Missile/turret titles and approximate counts were not enough to verify exact matching author assets; neither is needed by the current gameplay slice.

## Import and runtime

This Studio build's Import Queue returned "Failed to open the selected file" for
both an original GLB and a prepared glTF. The implemented path retains real mesh
geometry: `PrepareCC0Assets.py` extracts the six selected meshes, transforms their
vertices/normals, centres their bounds, and samples author material colours into
vertex colours. It does not replace geometry with primitive approximations.

Large PBR maps and extra material splits are omitted for this computer. Each
template becomes one static MeshPart through EditableMesh and
`AssetService:CreateDataModelContentAsync`; its clones share the baked content.
The six meshes have 1,072 triangles in total. The 74 placed station meshes have
9,954 triangles; the existing 845 collision wall parts are preserved.

**Persistence:** opaque content is scoped to the current DataModel session.
Generated vertex/face data is saved in `ServerScriptService.Assets.CC0MeshData`.
ServerBootstrap builds templates and restores the scene every time the game
starts, before ships spawn. It does not upload the place or the models. A newly
opened place restores the art when Play starts; run `tools/ApplyLicensedArt.luau`
through Edit MCP to restore the editor preview before Play.

For a future published experience, revisit Roblox's mesh/image API permissions
and verify this pipeline in a live server, or replace templates with ordinary
uploaded meshes once the Import Queue works. This pass verifies local Studio;
it does not claim published-game readiness or four/eight-client performance.

## Collision and gameplay

Station meshes are cosmetic: anchored, non-colliding, non-queryable, shadow-free.
Thin wall skins protrude at most about 0.13 studs beyond the existing hull surface.
The ship's visual bounding sphere is 2.85 studs, inside the unchanged radius-3
collision sphere. Muzzle locations, server raycasts, 35 base laser damage, heat
rules, pickups, escape trigger and arena connectivity remain governed by the
existing gameplay geometry and services.
