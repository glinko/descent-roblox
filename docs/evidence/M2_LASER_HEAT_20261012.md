# Laser cadence and heat evidence — 2026-10-12

## Setup

- Local Roblox Studio, one player, `MatchConfig.MinimumPlayers = 1` and ready countdown = 1 second only during the test.
- Fire was held through the game viewport. The client sent aim updates; the server scheduled the actual raycasts and shots.
- Tested first with the proposed 5/5/10-second heat/cooling/lock values, then with 3/3/6. Base cooldown was 0.1 seconds throughout.
- Production match settings (minimum 2 players and a 5-second ready countdown) were restored after testing.

## 5/5/10-second candidate

- The server accepted 50 shots. First accepted shot: `1791856876.370881`; last: `1791856881.283869` (4.912988 seconds apart, 49 measured intervals averaging 0.100265 seconds). The last interval was 0.101487 seconds. No server shot rejections were recorded.
- The server changed to `Overheated` at `1791856881.370881`, exactly 5 seconds after firing began, and published a 10-second lock. After the lock elapsed, the weapon returned to `Ready`.
- An early-release HUD sample displayed 29% heat and 1.5 seconds remaining after some cooling had elapsed, consistent with the proportional recovery rule.

## 3/3/6-second candidate (selected)

- At early release, the server recorded heat fraction `0.606233` and a cooling duration of `1.818699 s`; `0.606233 × 3 = 1.818699`. At the probe, 1.063605 seconds remained. The HUD showed 59% and 1.8 seconds, matching the replicated state.
- In a complete continuous burst, the server accepted 30 shots, with no rejected shots. First accepted shot: `1791856995.927969`; last: `1791856998.831192` (2.903223 seconds apart, 29 intervals averaging about 0.100111 seconds). Overheat began at `1791856998.927969`, exactly 3 seconds after firing began, and published a six-second lock.
- With the trigger held through a complete overheat and recovery, the server recorded 42 shots total: 30 before overheat and 12 after automatic resumption. First accepted shot: `1791857020.578286`; resumed-phase last shot: `1791857030.678767`. After release, the server reported heat `0.400621` and a 1.201863-second proportional cooldown (`0.400621 × 3`). No rejected shots were recorded.
- The HUD displayed the heat bar, early cooling, and the overheat countdown. The briefing explains hold-to-fire, heat, and recovery. The production-config smoke remains a one-player waiting state rather than starting a match.

## Results and limits

The 3/3/6 configuration was selected: it retains the measured 10-shot/second cadence, limits a continuous burst to 30 shots rather than 50, shortens proportional cooling to at most 3 seconds, and reduces a full lock from 10 to 6 seconds. Rapid Fire remains twice the base rate (20 shots/second).

Studio Output contained the normal Project Descent readiness messages and no project runtime errors. It also contained Roblox Assistant TestAutomationUtils warnings that its virtual pointer intersected CoreGUI during automated input; these originated in Studio's test-input helper, not the experience scripts.

This single-player timing check does not measure multiplayer damage balance, network feel, or subjective weapon feel. Four/eight-player scale tests were not run, in accordance with the existing deferral.
