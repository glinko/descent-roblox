# Triple plasma engines and solid wall reactor — 2026-10-13

## Implemented

- Three Neon nozzle caps aligned to the supplied Spaceship's two side jets and
  larger central jet. Positions/radii come from source geometry and scale with
  the current ship mesh.
- Three short Beam plumes and three Trails fade with ship speed; idle caps stay
  illuminated. Trail lifetime 0.085 seconds, maximum length 3.5 studs. Large
  corrections/teleports clear history; respawns rebuild one effect set.
- Owner effects follow the predicted visual; opponent effects follow replicated
  ship motion. Cosmetic parts are local, anchored, non-colliding and non-queryable.
  No extra network stream, nozzle PointLights or per-frame instance creation.
- ReducedFlashes disables small plume modulation.
- Reactor scale is now 26, double its previous 13. The source is rotated 90
  degrees about Y and centred at (524,96,512), exposing its core to the room.
  Approximate full bounds: (498,83.62,489.48) to (550,108.38,534.52).
- Cyan vertex colours replace the source bulb's black colours. The bulb is Neon
  and has one shadow-free PointLight; the old anchor lamp is disabled.
- East-wall backing plate and four struts physically connect the reactor.
  A simple solid pressure-vessel proxy blocks flight and laser rays. The visual
  mesh remains cosmetic; cable geometry uses no expensive mesh collision.
- Spawn_Reactor moved from (512,96,512) to (496,96,512) to clear the new vessel.
  The exit remains (512,96,488), and original hull/texture/accent counts remain.
- Client prediction now sweeps accelerated travel before applying displacement,
  clamps contact and checks the remaining slide, preventing visual travel through
  the new obstacle. Server physics remains authoritative.

![Moving triple plasma](triple-plasma-20261013.png)

![Wall-mounted reactor and glowing core](wall-mounted-reactor-20261013.png)

## Acceptance

Normal one-player Play, production match configuration. Actual server/client
scripts provided only temporary repositioning/test intent; no gameplay config
overrides. Full records: PLASMA_REACTOR_20261013.json.

- Three idle glowing caps; all three plumes/trails activate during movement and
  settle after release.
- Sustained full thrust into the reactor stopped the server root at max X=510.031
  and predicted visual at max X=510.189. The vessel front is X=513; the 3-stud
  collision sphere stayed in front. Reverse thrust moved clear again.
- Actual-controller flight crossed the exit plane without dying or becoming stuck.
- Respawn restored exactly three engine effects. Reactor scale/position, core
  material/light and 35 laser damage passed.
- Obstacle-aware grid check: original hull has 925 cells; four are obstructed by
  the new reactor. All remaining 921 cells are connected by clear spherecast
  edges. Eight spawn points are clear. Raycast hits PressureVessel.
- The first captured acceptance sample measured 46.99 FPS with a 101.63ms maximum
  frame and included viewport screenshot capture. A separate three-second same-view
  moving sample with no screenshot/tool capture measured **59.73 FPS**, max 26.06ms.
  These are short solo observations, not multiplayer benchmarks.
- A fresh production smoke after the preview/config-cache fix showed three
  nozzles, reactor position (524,96,512), scale 26, solid vessel and enabled core
  light. Output contained only expected readiness messages, no warnings/errors.

## Persistence and future work

Returned to Edit, restored the correctly configured reactor preview and saved
ProjectDescent.rbxlx with Ctrl+S. Saving completed asynchronously; the verifier
was rerun after the file write finished. All 66 maintained sources match saved
XML; 845 hull walls, 845 textured faces, 47 original accents and six reactor
collision parts remain. No test scripts/remotes/attributes were saved. File is
13,071,355 bytes. See PLASMA_REACTOR_SAVED_20261013.json.

Backup: snapshots/ProjectDescent-before-plasma-reactor-20261013.rbxlx.
No experience/assets were published or uploaded. Four/eight-client tests remain
deferred. Homing missile salvos are designed in HOMING_MISSILES.md; they are not
implemented/enabled in this pass.
