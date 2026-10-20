# Design implementation — 2026-10-13

The owner authorized the design improvements and explicitly retained laser damage at 35. The existing upgrade bonus +15, 10 shots/s, 3-second heat/cooling and 6-second overheat lock are preserved.

## Implemented

- Rapid Fire and Missile Pack markers moved from outside the closed arena into the lower side rooms. A verified connected flight-volume index checks marker membership and hull clearance, including the pickup visual height. Energy/Missile Pack definitions are retained but inactive until they have consumers; the playable rotation is Shield, Laser Upgrade and Rapid Fire.
- SpawnService scores distance, blocked sightlines, occupied space, recent marker use and short spawn reservations. Stable player-to-marker assignment is removed. ShipLife increments on every spawn.
- The original station design pass preserves all 845 collision walls and adds 47 non-colliding original decorative parts. Steel palettes distinguish the levels; portal borders, shaft bands, seven named room landmarks and reactor ribs improve orientation. No lights or particles are added. DepthOfField and SunRays are disabled.
- The ship gains a contrasting light hull, nose and small side gun rails, while keeping the collision sphere and muzzle contract.
- Combat HUD shows hull/shield, heat near the reticle, active upgrades, personal score and phase/time. Hold Tab for the scoreboard, H for the shorter briefing, P for settings. Settings adjust mouse sensitivity, FOV, HUD scale and reduced flashes for the local session.
- UIState gives input ownership to one modal. UITheme scales an anchored canvas to the viewport. Resource/score updates use events; heat remains smoothly interpolated from server timing. Match text refreshes at 10 Hz.
- Predicted shots play local audio using three reusable voices. Hit/damage/kill confirmation stays authoritative. Reliable per-shot LaserShot acknowledgements are removed. Incoming damage uses the server-derived muzzle origin to show a direction. Cosmetic pools cap each client at 24 tracers, 24 impacts and 8 explosion parts.
- Escape remains a one-time checkpoint with combat live afterwards. Survival requires remaining alive with the same ShipLife through the end; death/respawn permanently loses the survival bonus. The 20-kill target still ends Active, but no longer interrupts Warning/Escape. An objective marker and route accents activate during those phases.

## Startup correction found during verification

The initial runtime volume calculation could yield inside SpawnService. Two overlapping ShipService.Spawn calls could both observe no previous ship and leave two same-owner models. Ship spawning now resolves the potentially yielding position lookup before any ship/life mutation, making the remaining replacement operation atomic. The Edit builder bakes the checked 925-cell volume into FlightInteriorJSON (approximately 13 KB) so the current saved arena avoids startup spherecasts. Fire/FX remotes are initialized before scene-dependent startup work.

Re-run ArenaGeometry.Bake after editing HullWalls geometry. ApplyArenaDesign performs that check automatically. Styling edits do not change the collision topology.

## Verification evidence

The original analysis and before images are in [DESIGN_REVIEW_20261013.md](DESIGN_REVIEW_20261013.md).

- [Combat HUD](evidence/design-pass-hud-20261013.png).
- [Settings](evidence/design-pass-settings-20261013.png).
- [Desktop preset 1280×720](evidence/design-pass-desktop1280-20261013.png); measured live viewport was 1279×700.
- [Desktop preset 1440×900](evidence/design-pass-desktop1440-20261013.png); measured live viewport was 1440×879. A genuine Return activation on FOV Plus changed the displayed value and live camera FOV from 85 to 90.
- The default 812×613 view was also inspected. Desktop screenshots showed no HUD/menu overlap or truncation; a TextFits scan at the 1280 preset found no clipped labels. These checks do not establish phone/gamepad support.

Managed integration checks use exactly two clients. Early attempts timed out during slow Windows client startup or exposed the yielding-spawn race. A stale zero-player test server from this session was identified and terminated; the next complete two-client run passed. The harness waits for client readiness, starts with clean test state and checks server-authoritative intents independently of rendering.

The passing [two-client record](evidence/DESIGN_TWO_CLIENT_20261013.json) confirms: exactly two ships after startup, all 925 connected cells, three active pickups, 181.02-stud occluded spawns, changed respawn point, accepted pickup intents, one authoritative shot causing exactly 35 damage, FOV 90/sensitivity 1.2/UI scale 1.05/reduced flashes on both clients, no clipped labels, uninterrupted Escape at 20 kills, and scores 500/400 after first-escaper death versus second-escaper survival.

The [focused single-client record](evidence/DESIGN_SOLO_20261013.json) separately confirms actual flight into all three active pickups, checkpoint death/respawn losing survival eligibility, and the expected 500-point result. Its Output contained only service readiness, accepted escape and the passing probe message.

Controlled repositioning in the two-client harness checks server distance/availability/effects and remote handling; it does not by itself prove an uninterrupted flight route. Four/eight-client scale tests remain deferred. The pass adds a bounded amount of scene content, but there is no matched before/after GPU/FPS benchmark.

## Saved-state and final integration result

All 34 maintained script sources match the final Edit DataModel and the saved XML. Production MatchConfig is restored (two pilots, 420-second combat, 10-second warning, 45-second escape, ready 5/results 8). Both Edit probes and test attributes are removed. The final scene has 845 hull walls, 47 decorative parts and a 13,337-byte baked interior; PrimaryDamage remains 35. The local file was saved through Studio and passed `python tools/VerifySavedDesign.py`; see [saved-place evidence](evidence/DESIGN_SAVED_20261013.json). Studio is in Edit with its default viewport. No public upload or publishing was performed.

The first visual pass is ready for owner review. Uncoached landmark/navigation feedback and a matched render-performance comparison are still useful follow-ups; their completion is not claimed here. Existing uncommitted prediction work was preserved and no unrelated changes were discarded.

## Rollback

The prior saved place and the pre-pass source/docs/tools archive are retained under `snapshots/design-before-20261013/`. Existing uncommitted prediction/performance work was preserved. Test fixtures live under tests, outside production Script Sync roots, and must be removed from Studio before saving.
