# Blender assets for Descent destruction

Prepared on PC 192.168.88.122. Canonical output directory:
`/home/user/ai/trellis2/exports/Descent_Destruction_Blender/`

The two previously unnamed ships are **Tideborne Hunter** (teal/white) and **Venom Crest** (dark green/gold). Brood Talon uses the newer Simple generation.

## Contents

Each of Striker, BroodTalon, TideborneHunter, VenomCrest and AetherSphere has:

- An editable *_Destruction.blend with assembled wreckage, a hidden intact reference, optional hidden collision hulls and pivot/core markers.
- *_Wreckage.glb: the entire assembled wreckage, with separately named mesh nodes and preserved source offsets.
- fragments/Fragment_*.glb: each piece centered at its own local origin. Reassemble using manifest.json offsets.
- *_CollisionProxies.glb: separate convex hulls matching the fragment names and offsets.
- *_Intact_REFERENCE.glb: the repaired reference used for fracture preparation.
- textures/Color.png, Normal.png and ORM.png at 1024x1024, also embedded in GLB and packed in .blend.
- assembled.png and exploded.png previews; manifest.json and validation.json.

The combined wreckage can exceed 20,000 triangles in total. Every individual fragment is below 20,000. Each fragment uses one material, including its exposed cut surfaces. The dark cut surface occupies a reserved strip in the same texture atlas.

## Source geometry and visual matching

These are derived assets. The source GLBs were not replaced or renamed.

The earlier low-poly GLBs contained disconnected UV patches after decimation, so an ordinary face split would have left open shards. The new assets were prepared from the raw TRELLIS meshes using CPU voxel surface repair, relaxation, removal of tiny degenerate components and reduction before fracture. New UVs and Color/ORM/tangent Normal maps were baked from the raw surface with Cycles. Broad spatial cuts produce the major hull, wing, shell and tail regions; region names are identification hints, rather than a reconstruction of real internal machinery.

The assembled envelope is restored to the raw source bounds. Local detail can differ slightly from the earlier decimated intact model. See the supplied assembled preview and the existing-intact transform fields in each manifest when integrating.

Source mappings:

| Asset ID | Existing source folder |
| --- | --- |
| Striker | Striker |
| BroodTalon | Brood_Talon_Simple |
| TideborneHunter | Teal_White_Ship |
| VenomCrest | Emerald_Gold_Ship |
| AetherSphere | Aether_Sphere |

## Coordinates and pivots

GLB coordinates are right-handed, +Y up, and retain the source orientation. In Blender this is +Z up; Blender (x,y,z) maps to GLB (x,z,-y).

Use the same complete-model transform as the intact visual. Do not scale or fit each fragment separately.

For standalone fragment GLBs:

1. Read offsetSource from that fragment's manifest entry.
2. Add that offset to the local mesh coordinates.
3. Subtract existingIntactSourceCenter.
4. Apply the intact model's existing scale, including any additional hull fit.
5. Apply the existing forward rotation. The current Striker/Brood fleet maps source +Z to flight -Z with a 180-degree Y rotation.
6. Apply the ship's world transform.

existingIntactTemplateScale5_5 matches the 5.5-stud horizontal-span normalization used by the existing fleet preparation. Any additional ShipService fit must be shared by intact and wreckage. templateScale5_5 is the repaired raw-envelope reference; prefer the existing-intact fields when matching an already imported airframe.

The combined wreckage already contains offsetSource in its node translations, so do not apply those offsets twice. Importing tools may recenter individual nodes; compare the imported result with the manifest and assembled preview.

massFraction is a geometric-volume estimate for distributing a cosmetic debris mass budget. It is not a measured ship mass.

## Collision and effects

Only 2-3 of the larger fragments are marked physicsRecommended. Their optional convex hulls are supplied separately; the Studio agent can use these or Roblox's convex collision generation. All other shards should normally be cosmetic and non-colliding. Collision hulls are construction aids and must not be rendered as extra debris.

Aether Sphere has a separately isolated Fragment_01_EnergyCore with collapseInsteadOfScatter=true. This generated core assembly also contains integral collar surfaces. AetherSphere_EnergyCore_FX.glb is an additional clean emissive sphere for the plasma collapse; optionalEnergyCoreFX in the manifest provides its source-space center and radius. Shrink/fade it instead of scattering it as ordinary wreckage. Scatter/fade the outer cage and crystal fragments; only two large cage pieces are recommended for collisions.

FX_Core in the .blend and vfxCoreOffsetSource in the manifest mark a common effect origin. Per-fragment pivot markers are hidden in the authoring scene and their coordinates are also recorded in JSON.

No Roblox scripts, Place files, gameplay rules, network ownership logic or existing fleet integration were modified. The Studio agent owns authoritative destruction decisions, local cosmetic playback, impulses, collision configuration, light/sound, engine fade and cleanup.

## Flipbook artwork

VFX/EffectCatalog.json lists all textures, editable Blender animation sources and suggested durations.

Five final destruction styles:

- Striker_MechanicalBurst — orange mechanical blast.
- BroodTalon_OrganicBurst — red/orange organic burst.
- TideborneHunter_IonBurst — cyan ion burst.
- VenomCrest_CorrosiveBurst — green corrosive burst.
- AetherSphere_CoreCollapse — blue/violet core collapse with a wave ring.

Shared artwork:

- Shared_LaserHit
- Shared_ShieldHit
- Shared_MissileHit
- Shared_Smoke

Every final atlas is PNG RGBA, 1024x1024, 4x4 tiles, 256x256 per frame, top-left row-major. There are 16 frames; the last is transparent. Alpha is straight, not premultiplied. Transparent background noise is removed by the packing step. Suggested playback is one-shot; durations are artwork timing guides, not gameplay settings.

The .blend sources contain editable 16-frame procedural geometry/material animation and a sprite camera. Their raw renders are on black; tools/pack_flipbooks.py derives straight alpha and packs the final atlas. These are procedural starter VFX, not a fluid-simulation explosion or a complete game effect. Combine them with lighting, spark emitters, smoke, sound and the prepared fragments in Studio.

## Verification

VALIDATION.json records fresh Blender re-import checks of the delivered GLBs: fragment names/counts, triangle budgets, UV/material presence, closed topology after welding float32 export seams at 1e-7 source units, standalone pivots, assembled bounds and closed convex proxies. The .blend files are opened during validation.

VFX/atlas_validation.json records size, alpha content and the transparent final frame of every atlas. CONTACT_SHEET.png previews the actual fracture assets; VFX_PREVIEW.png shows sample frames on a dark background.

The exporter can warn about repeated image-node use while packing ORM channels; the maps use identical sampler settings. The delivered GLBs were re-imported with one material per fragment and the supplied renders show the exported material layout.

Roblox Studio import and playback are for the integration agent. Review the assembled-to-wreckage transition against the existing intact visual before publishing.

## Rebuilding

Blender 4.5.14 LTS on PC122:
`/home/user/ai-video-lab/tools/blender-4.5.14-linux-x64/blender`

Build sources and validation scripts are in tools/. The build runs on CPU and reads the existing raw GLBs; it does not require unloading Qwen or loading TRELLIS. Example:

```text
blender --background --threads 6 --python-exit-code 1 --python tools/build_wreckage.py -- --only Striker
blender --background --threads 2 --python-exit-code 1 --python tools/build_vfx.py
/home/user/ai-video-lab/envs/comfy/bin/python tools/pack_flipbooks.py
blender --background --python-exit-code 1 --python tools/validate_wreckage.py
```

The scripts use the canonical PC122 output path. The release includes all five models; use --only with the asset ID for an isolated rebuild.
