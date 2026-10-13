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

Hold left mouse to fire at 10 shots per second. Continuous fire reaches full heat after three seconds; releasing earlier cools in proportion to the heat reached, up to three seconds for a full heat bar. A full overheat locks the laser for six seconds. Keeping the trigger held resumes fire automatically after the lock. Rapid Fire doubles the rate to 20 shots per second. The server schedules every shot and owns heat, recovery, raycasts, and damage; the HUD shows the synchronized heat and cooldown.

## M8 mode extension: Meltdown

M8 keeps the proven Anarchy match and its first-to-20-kills target. If the seven-minute combat timer ends before someone reaches 20 kills, the reactor enters a 10-second critical warning, then a 45-second escape window. Combat and pickup collection stay live through both phases. The exit is a neon gate in the reactor room; it opens green for the escape phase, and a ship must pass through it while alive to escape.

The server awards +100 per kill, +300 for escaping, a one-time +200 bonus to the first escaper, and +100 to escaped pilots who are still alive when the window closes. Players who fail to escape are eliminated by the reactor. The server resolves the final winner from score, then kills; equal score and kills is a draw. These values are centralized in `MatchConfig`. The local experience is unpublished, so live ConfigService rollout is not configured.

## Map design

The first PvP arena should be compact enough to learn and should combine large rooms, narrow corridors, horizontal/diagonal links, vertical shafts, loops, and landmarks. Important zones should have multiple routes so a player can pursue or break line of sight.

The M4 layout keeps the existing M1 flight course and adds a separate compact arena with a central cross, four cardinal hubs, an outer loop, a diagonal shortcut, upper/lower loops, five vertical shafts, eight indexed spawn positions, and a reactor landmark. See [M4_ARENA_LAYOUT.md](M4_ARENA_LAYOUT.md) for the route and DataModel contract.

## Originality

Use original naming, geometry, code, music, sound, and UI. Do not import a classic game's map, models, textures, audio, or branding.
