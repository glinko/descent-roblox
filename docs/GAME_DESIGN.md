# Game design

## Core loop

Fly through a compact 6DOF arena, find another player, engage, escape through alternate routes, respawn quickly, and compete for kills.

## First mode: Anarchy

- Players: 2–8.
- Match length: 7 minutes.
- Win: first to 20 kills; if time expires first, highest kill count wins.
- Respawn: 3 seconds.
- Spawn protection: 2 seconds and visible.
- Weapons: placed around the arena only after pickup systems pass their gate.

Two pilots are required to start. A five-second ready countdown precedes a round. If the timer expires with tied kill counts, the result is a draw. If the live player count leaves the 2–8 range during a round, the round ends as no contest. Results remain visible for eight seconds before the next ready countdown. The server owns match state, score, winner selection, and round resets.

## Primary laser

Hold left mouse to fire at 10 shots per second. From cold, continuous fire reaches full heat after three seconds; releasing earlier cools in proportion to the heat reached, up to three seconds for a full heat bar. Ordinary cooling can be interrupted: pressing again immediately resumes fire with the remaining heat, so shorter bursts still accumulate heat. Only a full overheat locks the laser for six seconds. Keeping the trigger held resumes fire automatically after the lock. Releasing and pressing cannot bypass shot cadence or the overheat lock. Rapid Fire doubles the rate to 20 shots per second. The server schedules every shot and owns heat, recovery, raycasts, and damage; the left-side HUD shows synchronized heat and recovery without covering the ship.

## M8 mode extension: Meltdown

M8 keeps the proven Anarchy match and its first-to-20-kills target. If the seven-minute combat timer ends before someone reaches 20 kills, the reactor enters a 10-second critical warning, then a 45-second escape window. Combat and pickup collection stay live through both phases. The exit is a neon gate in the reactor room; it opens green for the escape phase, and a ship must pass through it while alive to escape.

The server awards +100 per kill, +300 for escaping, a one-time +200 bonus to the first escaper, and +100 to escaped pilots who are still alive when the window closes. Players who fail to escape are eliminated by the reactor. The server resolves the final winner from score, then kills; equal score and kills is a draw. These values are centralized in `MatchConfig`. The local experience is unpublished, so live ConfigService rollout is not configured.

## Map design

The first PvP arena should be compact enough to learn and should combine large rooms, narrow corridors, horizontal/diagonal links, vertical shafts, loops, and landmarks. Important zones should have multiple routes so a player can pursue or break line of sight.

The M4 layout keeps the existing M1 flight course and adds a separate compact arena with a central cross, four cardinal hubs, an outer loop, a diagonal shortcut, upper/lower loops, five vertical shafts, eight indexed spawn positions, and a reactor landmark. See [M4_ARENA_LAYOUT.md](M4_ARENA_LAYOUT.md) for the route and DataModel contract.

## Design pass — 2026-10-13

The owner retained base laser damage 35 and upgrade bonus +15. The active pickup rotation contains Shield, Laser Upgrade and Rapid Fire; Energy/Missile Pack definitions and corrected markers are retained for future consumers but do not spawn or occupy the combat HUD.

The 20-kill target applies during Active. Once the reactor reaches Warning, combat remains live and the Warning/Escape finale completes before results. Passing the reactor gate is a one-time checkpoint award, not removal from the arena. The survival bonus requires the same ShipLife to remain alive through the end; dying or respawning after the checkpoint permanently loses that round's survival eligibility.

Spawn selection considers distance, blocked sightlines, recent use, and temporary reservations. The station uses a restrained steel palette, cyan portal/shaft landmarks, amber reactor structures and green only for an open escape objective. Room labels are independent of player spawn indices.

The combat HUD focuses on hull/shield, central heat and phase/time; hold Tab for scores, H for briefing, P for settings. Sensitivity, FOV, HUD scale and reduced flashes are local session settings. Shots use immediate local audio/visual prediction, while damage/hit/kill confirmation remains server-authoritative.

## Hangar preparation — 2026-10-14

One shared Place, with a menu before flight. The ship card shows speed,
acceleration, maneuverability and hull. Shield is a temporary pickup resource,
not another name for hull. Weapons own their damage/rate/heat parameters. Four
equipment slots reserve primary, secondary, tactical and support roles.
Homing missiles, teleport and traps remain planned. The upgrade workshop
distinguishes working match pickups from future permanent progression.
Pilot accent colors are a session-only visual preview with no combat effect.
Only launched pilots count toward the match. Return is available before a round
or during results. See [HANGAR.md](HANGAR.md).

## Original content

Use original naming, geometry, code, music, sound, and UI. Do not import a classic game's map, models, textures, audio, or branding.
