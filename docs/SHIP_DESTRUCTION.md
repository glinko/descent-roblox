> 2026-10-14 Sharp update: the current fleet now uses Intact_Sharp and separate published PBR for intact/wreckage. See [SHARP_ASSETS.md](SHARP_ASSETS.md). Older counts and 512px notes below describe the previous release.

# Five-airframe destruction

## Assets and transforms

Owner authorization: all five ships, their Blender wreckage and nine flipbooks from PC 192.168.88.122. Source: `/home/user/ai/trellis2/exports/Descent_Destruction_Blender/`. The handed-off release and original GLBs remain unchanged. Source hashes/counts/transforms are recorded in `assets/destruction/manifest.json`; each generated module has a hash in `payload-index.json`. `HANDOFF.md` preserves the author's preparation notes.

The intact visuals now use the release's repaired `*_Intact_REFERENCE.glb`, rather than the previous disconnected decimated meshes. Blender rebuilt UVs and baked maps, so small details differ. Wreckage uses actual closed fragment GLBs, not primitive substitutes. Source +Z is rotated to flight -Z. Every fragment uses the complete intact model's center/scale, then the same ShipService hull fit; pieces are never individually fitted. Fragment pivots and source offsets are retained. Fourteen supplied convex proxies are baked separately; at most two are collidable per explosion.

Five complete meshes: Striker 15,990 triangles; Brood Talon 15,992; Tideborne Hunter 15,998; Venom Crest 15,998; Aether Sphere 15,920. Fragments: 8/10/8/9/9 (44 total), each below 20k triangles. Albedo is reduced to 512; original Normal/ORM maps remain in the Blender release but are omitted by the current local pipeline. The nine flipbook atlases retain their original 1024x1024 resolution: this installed Studio rejects 512 particle flipbooks, despite accepting their layout properties.

`PrepareDestructionAssets.py` packs geometry and RGBA on CPU using the existing numpy/Pillow environment on PC122. Qwen, ComfyUI and VRAM are untouched. Derived modules live under `src/server/Assets/DestructionData` and are embedded under `ServerScriptService.Assets.DestructionData`. `StaticContentService` bakes static shared content one mesh/image at a time and releases Editable resources. `FleetVisualService` builds intact meshes. `DestructionAssetService` builds 44 fragment templates, 14 proxy templates and nine image carriers in `ReplicatedStorage.DestructionAssets`.

## Gameplay authority

`ShipService.Eliminate(player, scheduleRespawn?, context?)` remains the sole death/respawn transition. Before removing the ship it sends an authoritative destruction snapshot through `ShipDestructionService.DestroyShip`. Duplicate elimination is rejected. Score remains in CombatService/ScoreService. Context optionally contains damageType, position and normal; none of these can be requested by a client through the new presentation remotes.

Laser raycasts, cooldown, shield absorption and 35 damage are unchanged. A confirmed hit emits a separate cosmetic impact. The old generic Explosion broadcast is removed from the laser death path, preventing duplicate explosions. Meltdown deaths also pass through ShipService and get the appropriate airframe visual.

## Client presentation

`ShipDestructionController` plays small laser sparks, a shield wave, a stronger missile impact, and five species-specific destruction presets. Impacts attach in ship-local coordinates, so the effect follows the currently displayed/predicted ship. A lethal snapshot prefers the owner's current predicted pose when its life ID matches, hides the intact visual, and stops its visible engine trails.

Timeline: internal flash immediately; burst, sparks, inherited velocity and rotating fragments at 0.12s; smoke at 0.4s; fragment fade from 2.4s; full cleanup at 3.6s. EnergyCore is shrunk/faded rather than scattered; the optional clean plasma sphere is recreated from the supplied center/radius. Aether's cage/crystals scatter. All nine supplied flipbooks play 16 frames once and end transparent.

This installed Studio accepts ParticleEmitter.TextureContent but fails to resolve local Opaque/Object image content for flipbooks (Texture remains empty and FlipbookIncompatible reports a dimension error, even though CreateEditableImageAsync confirms the baked image is 1024x1024). The renderer therefore uses camera-facing BillboardGui/ImageLabel objects with the same atlas and 256px frame rectangles, advanced by one shared render callback. World occlusion and attachment motion are preserved. URI-backed textures can still use native Grid4x4/OneShot ParticleEmitter playback. Sparks remain native ParticleEmitters. This is a local-content workaround, not a cloud upload.

Debris is created locally. At most four explosions and 20 transient impacts are active; effects beyond 220 studs are skipped. There are at most two collidable fragments per explosion. Cosmetic collision proxies collide with station walls, not ships or each other. All debris has CanQuery/CanTouch disabled, so it cannot affect laser hits, pickups or gameplay. No replicated fragment motion, Roblox Explosion damage, hit-stop or gameplay knockback is added. ReducedFlashes reduces pulses/particles. Destruction sound reuses the already configured HullHit cue at a lower pitch as a spatial placeholder layer.

## Scope and evidence

The five airframes remain cosmetic with identical hull, health, movement and equipment. The missile-impact effect and damage-type interface are ready; missile firing/damage remains the separate planned weapon feature. No progression, matchmaking or publication is added. This static-content pipeline is verified in local Studio and still needs published-server API/content validation before release.

Runtime fixtures under `tests/DestructionAcceptance.*.luau` check each selection, template count, launch/death/respawn, deduplication, local moving fragments, collision limits, all three impact presets, flipbook compatibility and cleanup. Install only during Play and remove test state by stopping. `VerifySavedDesign.py` checks saved sources and preservation of the arena, reactor proxies and laser damage. Four/eight-player scale runs remain deferred.

The five-airframe solo suite passed, including 15 impact events and animated
flipbooks, zero residual sprites/debris, a four-explosion saturation limit, and
an actual supplied collision proxy bouncing off station wall Panel_270. Captured
Striker/Aether frames are frozen runtime animation snapshots for visual review.

The attempted two-client firing/death/score test did not reach scene readiness:
one native Studio client exhausted Windows commit/pagefile memory (1455 / 0x5AF),
then the companion disconnected. A combined solo/AddPlayers attempt did not
create a second peer. No two-client or published-server pass is claimed for this
change. Repeat DestructionNetwork fixtures after more memory/commit capacity is
available. Temporary fixtures and Editor result attributes are removed before saving.
