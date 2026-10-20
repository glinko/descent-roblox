# Sharp fleet replacement — 2026-10-14

The owner requested replacement of all five intact ships and all 44 fragments with the Sharp release. It supersedes the repaired Intact_REFERENCE shells used by the first destruction integration. Gameplay stats remain identical.

## Sources

PC122: /home/user/ai/trellis2/exports/Descent_Sharp_Assets/Release. Original archive and master textures remain on that host. Local staging GLBs may be removed after upload to conserve Windows disk space. The preparation script runs on CPU only.

Use Intact_Sharp: original geometry/UVs and supplied split normals, without another smooth, bevel or decimation pass. Counts: Striker 17,944; Brood Talon 17,923; Tideborne Hunter 17,887; Venom Crest 17,811; Aether Sphere 17,953 triangles. Wreckage: 8/10/8/9/9 closed pieces, largest 14,486 triangles.

## Materials

Intact and wreckage have DIFFERENT UVs. Each airframe uses two separately imported SurfaceAppearance sets: intact_textures and textures for fragments. Four maps: Color, OpenGL tangent-space Normal, Roughness and Metalness. ORM is not assigned directly as a grayscale map.

The native Studio importer uploads the complete GLBs and their embedded master maps to the signed-in owner inventory. Intact color sources are 4096 square, normals 2048; wreckage maps 2048. No EditableImage path or 512 reduction is used for ships. Roblox texture streaming chooses actual resident detail according to device resources and view distance; 4K source does not guarantee 4K residency on this MacBook. No experience publication is required or performed.

## Saved assembly

ServerStorage.SharpMaterials stores the ten native SurfaceAppearance templates. ServerStorage.SharpPrefabs holds Intact (5 MeshParts) and Wreckage (5 models / 44 fragments / 14 simple proxies). BakeSharpFleet loads persistent native mesh asset IDs without rebuilding vertices. A MeshRotation attribute applies Y=180 degrees to flight -Z in ShipService and the hangar; fragment/proxy CFrames use the same rotation. Intact and every fragment share one manifest center/scale. Native import retains original UVs and supplied split normals. Triangle counts are checked by reopening each uploaded mesh as a temporary EditableMesh. Studio adds a small number of seam vertices; catalog counts reflect the imported mesh. RenderFidelity is Precise. Hull dimensions are unchanged.

Bake once in Edit with tools/BakeSharpFleet.luau, one ship per call, then call Bake.Finalize() to validate all 63 persistent meshes and mark the release ready. FleetVisualService and DestructionAssetService clone the saved prefabs at runtime instead of rebuilding every mesh on each Play. SharpData geometry and manifest remain in src/server/Assets for reproducibility; old release files are historical. Local opaque mesh content was found to disappear on reopen, so all 63 active meshes (5 intact, 44 fragments, 14 proxies) now reference persistent uploaded IDs. CreateAssetAsync is unavailable in this Studio build; all uploads used the native importer. The previous nine VFX atlases are unchanged.

## Verification

See docs/evidence/SHARP_20261014.json for actual completed checks. Four/eight-client runs remain deferred.

Final acceptance: all five launch/death/respawn cycles, 15 impacts, five animated destruction styles, duplicate suppression, at most two colliding fragments, and complete cleanup passed. No warnings/errors in the final client session. Saved XML matches 407 source modules; all 63 native meshes survived a real close/reopen. See SHARP_20261014.json.

## Brood Talon intact replacement — 2026-10-15

The owner requested the new AI-generated low-poly Brood Talon. The selected Roblox-ready asset from PC122 is `Brood_Talon_LowPoly_AI/roblox_import/BroodTalon_Roblox.glb`, not the 166,619-triangle web/master preview. It contains 19,500 triangles and native PBR texture maps. The locally staged GLB SHA256 is `ba37e54833501434f69f43a23266b43800adac219dea307a5fd37b0bfb834cfe`. Roblox mesh ID: `rbxassetid://96869304530067`; texture IDs: color `rbxassetid://135629776815222`, normal `rbxassetid://130758226843482`, roughness `rbxassetid://121010499823299`, metalness `rbxassetid://113873472603940`. Only the intact visual is replaced; the previous Sharp destruction fragments remain because no replacement fractures were included with the AI model. No experience publication was performed.
