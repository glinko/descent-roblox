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

## Later mode: Meltdown

After Anarchy works, a later mode can add a reactor critical warning and a timed escape phase. Players can continue fighting during the escape. Escape and survival scores must be tuned and server-verified. This mode is outside M0/M1.

## Map design

The first PvP arena should be compact enough to learn and should combine large rooms, narrow corridors, horizontal/diagonal links, vertical shafts, loops, and landmarks. Important zones should have multiple routes so a player can pursue or break line of sight.

The M4 layout keeps the existing M1 flight course and adds a separate compact arena with a central cross, four cardinal hubs, an outer loop, a diagonal shortcut, upper/lower loops, five vertical shafts, eight indexed spawn positions, and a reactor landmark. See [M4_ARENA_LAYOUT.md](M4_ARENA_LAYOUT.md) for the route and DataModel contract.

## Originality

Use original naming, geometry, code, music, sound, and UI. Do not import a classic game's map, models, textures, audio, or branding.
