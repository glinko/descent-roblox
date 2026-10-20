# Local hangar

The hangar is a screen in the existing Place. It uses the supplied hangar and pilot-bay backgrounds, procedural interactive controls inspired by the supplied sheets, the actual default ship in a ViewportFrame, and an original local pilot mannequin. The experience remains local; the Sharp fleet assets were uploaded under the owner authorization.

## Current interactions

- PLAY: inspect ship and pilot, then request launch from the server.
- SHIPS: choose Striker, Brood Talon, Tideborne Hunter, Venom Crest or Aether Sphere using the carousel. All are cosmetic airframes with identical gameplay stats; the server confirms selection before launch. Intact visuals use Intact_Sharp with native published PBR. See FLEET.md and SHIP_DESTRUCTION.md.
- PILOT: three accent colors for the local cosmetic preview. These are not persisted and do not change gameplay.
- LOADOUT: actual laser settings and four equipment slots. Homing missiles, teleport and traps are explicitly planned, unavailable modules.
- UPGRADES: explains live temporary pickups and future permanent progression. No invented currency or fake purchase buttons.
- SETTINGS / HELP / ASSET CREDITS: existing overlays; closing an overlay restores the hangar and keeps flight input blocked.
- PLAY launches the existing arena. The first successful launch opens the pilot briefing. B / HANGAR returns during Waiting or Results; return is denied during a live competitive round.

## Preview inspection

Hold the left mouse button and drag inside the ship preview to rotate freely with an arcball, including underside/rear views. The pilot preview rotates around world Y only. Orientation remains after release; a double-click resets the current preview. Selecting another ship resets ship inspection. The ship keeps a small hover motion; automatic yaw is removed.

Only viewport gestures capture input. Carousel arrows, pilot colors and modal buttons remain separate. Release anywhere, focus loss, tab changes and opening overlays cancel capture. Narrow-screen scrolling pauses during preview dragging and resumes afterward. A single touch is supported through the same pointer tracking. Ship camera framing follows the rotated bounds to prevent clipping. PreviewOrbit disconnects input connections when its viewport is destroyed. No networking or gameplay parameters are involved.

## Ship and equipment data

Ship: speed, acceleration, angular speed, hull HP, braking. Shield is a separate temporary pickup resource, starts at zero and is capped at 100. Bars are relative to presentation reference ceilings (80 stud/s, 220 stud/s², 200°/s, 150 HP), not purchasable levels or upgrade claims.

Equipment: laser damage 35, 10 shots/s, 3s cold-to-overheat, 3s proportional normal cooling, 6s full-overheat lock. Values come directly from the existing config modules. No weapon settings are changed by the hangar.

## Server lifecycle and network

`HangarService.PrepareNetwork` initializes `InHangar=true` before ship/match startup. Hangar players have no ship and are not counted toward the 2–8 participant threshold, spawned at round start, or considered for winner/survival calculation. `ShipService.Spawn` requires an arena participant. Returning invalidates pending respawns and removes the runtime ship without awarding a death.

`Remotes.HangarAction` is a RemoteEvent. Client sends only `Launch` or `Return`; the server validates type, 0.75s request cooldown, service readiness, capacity and match phase. The response is `(success:boolean, message:string)`. It never accepts equipment stats or player identity from the client.

## Asset lifecycle

`tools/PrepareHangarAssets.py` copies the user-supplied originals and resizes them to 1024×576 and 576×768. `tools/PackHangarAssets.cjs` packs static RGBA pixels into server-only Zstd/base64 modules. `FleetVisualService` builds shared ship templates first. `HangarService.BuildAssets` bakes shared images once at startup and clones all five fleet templates into `ReplicatedStorage.HangarAssets.ShipTemplates`. Images are reused by the UI; no editable image remains allocated. This follows the existing local scene art pipeline.

## Layout

Wide view: 1280×720 design canvas, scaled to fit, ship/stats on the left and pilot/launch on the right. Narrow or portrait view: a scrollable 640-wide composition with two rows of navigation and stacked sections. Selection and HUD visibility follow player/state events. Only the visible ship preview has a lightweight frame update.

Portrait equipment cards use one column and larger text. The menu reserves at
least 60px for Roblox controls. Settings/help/credits have a pointer-blocking dark
backdrop. Roblox chat is hidden while inside the hangar and restored to its prior
enabled state after launch. The world camera moves away from the arena in the
hangar to avoid rendering the station behind the opaque background.

## Remaining work

Persistent cosmetic selection, devices, upgrades, economy and multiplayer scale acceptance remain future work. Airframe selection currently lasts for the server session and survives respawn. The pilot mannequin is a cosmetic preview, not a gameplay avatar. Four/eight-client testing remains deferred by the owner.
