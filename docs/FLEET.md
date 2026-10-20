> 2026-10-14 Sharp update: the current fleet now uses Intact_Sharp and separate published PBR for intact/wreckage. See [SHARP_ASSETS.md](SHARP_ASSETS.md). Older counts and 512px notes below describe the previous release.

# Cosmetic fleet

The local hangar now offers Striker, Brood Talon, Tideborne Hunter, Venom Crest and Aether Sphere. All are owner-supplied TRELLIS.2 ships. Striker is default. Selection lasts for the current server session and survives respawn; no persistent progression is added.

| Airframe | Intact triangles | Wreckage fragments | Style |
| --- | ---: | ---: | --- |
| Striker | 17944 | 8 | Mechanical |
| BroodTalon | 19500 | 10 | Organic |
| TideborneHunter | 17887 | 8 | Ion |
| VenomCrest | 17811 | 9 | Corrosive |
| AetherSphere | 17953 | 9 | Energy |

The repaired intact references and closed fragments share the same center/scale and ship hull fit. Flight, 6x6x6 collision hull, 100 health and 35 laser damage are unchanged. Only 2 collidable fragments are simulated per explosion, locally.

Canonical source, hashes and transforms: assets/destruction/manifest.json. All generated modules are present under src/server/Assets/DestructionData and embedded in the local Place. Old fleet source/manifests remain preserved as historical inputs. Qwen/ComfyUI and original GLBs on PC122 were untouched.

See [SHIP_DESTRUCTION.md](SHIP_DESTRUCTION.md) for rendering, the local flipbook workaround, authority, budgets and verification. The pipeline remains a local Studio integration; no assets or experience were published. Four/eight-client tests remain deferred.

## Brood Talon low-poly update — 2026-10-15

The owner-generated Brood Talon from `Brood_Talon_LowPoly_AI/Review_Release` replaces the intact Brood mesh. The Roblox-ready GLB is `assets/fleet/BroodTalon_LowPoly_Roblox.glb`: 19,500 triangles (under the 20,000 per-mesh limit), 29,104 imported vertices, 2K color plus 1K normal/roughness/metalness maps, and dimensions 4.478 × 1.917 × 5.518 studs. Roblox MeshPart `rbxassetid://96869304530067`; its PBR maps are attached as a native SurfaceAppearance. The existing 6-stud gameplay hull, flight and weapon stats are unchanged. This delivery has no new fracture set, so the existing Brood wreckage remains the Sharp Blender set. See `docs/evidence/BROOD_TALON_LOWPOLY_20261015.json`.
