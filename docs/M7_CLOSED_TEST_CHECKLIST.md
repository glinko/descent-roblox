# M7 closed-test checklist

Use this with a fresh participant who has not received verbal control instructions. Record what they understand before offering hints. This is a local Studio test; do not publish the experience.

## Session setup

- Candidate place: `ProjectDescent.rbxlx`.
- Current supported test setup: local Windows PC with keyboard and mouse.
- Use two local players for the match walkthrough. Keep the deferred four/eight-client M3 scale runs out of this test until the owner frees Windows resources.
- Record Studio version, display resolution, test date, and the source revision.

## Uncoached participant check

Before answering questions, ask the participant to:

- [ ] Close and reopen the Flight Briefing with **H**.
- [ ] Explain movement, vertical movement, aiming, rolling, firing, and releasing/capturing the cursor.
- [ ] Identify current hull health and explain what the shield does.
- [ ] Explain how to collect a pickup.
- [ ] Identify the match score, kill/death columns, round timer, and win condition.
- [ ] Explain the `HULL HIT` and `SHIELD HIT` notices and the confirmed hit marker.
- [ ] Find out that missile packs currently store reserve ammo and the launcher is not implemented.

Do not coach during this first pass. Record the first point where the participant hesitates or gives an incorrect answer.

## Match walkthrough

- [ ] Start a two-player local Studio session and verify the waiting/starting/active text is clear.
- [ ] Fly and fire for one minute; verify the help overlay does not leave movement or the mouse captured behind it.
- [ ] Confirm a server-validated hit shows a hit marker to the shooter and a shield or hull notice to the target.
- [ ] Confirm spawn protection does not show a damage notice when damage is rejected.
- [ ] Observe health, resources, scoreboard, timer, and kill feed at the target display resolution.
- [ ] End the session and note Output warnings/errors, frame-rate concerns, UI overlap, and confusing wording.

## Feedback record

- Participant / date:
- Display resolution / device:
- What was unclear without explanation:
- Any text that was hard to read:
- Any feedback that was missing, misleading, or too distracting:
- Blocking issue that prevented play:
- Nice-to-have issue:
- Retest needed:

## Owner sign-off — 2026-10-12

The owner confirmed in chat that the uncoached walkthrough and human listening check were completed and passed. Detailed participant comments, device/resolution, and observations were not provided, so this record does not infer that no usability issues were found.

## Current constraints

- Four original synthesized WAV cues were imported with the owner's approval and connected to accepted-shot and confirmed-damage feedback. Their asset IDs and playback evidence are recorded in [M7 audio evidence](evidence/M7_AUDIO_20261012.md). The game remains unpublished. The two-client server damage, shooter marker, target notice, and sound playback paths passed. The owner confirmed the human listening and uncoached participant checks passed; detailed notes were not supplied.
- Controls are currently keyboard/mouse. Touch and gamepad controls are not part of this closed test.
- Four/eight-client scale checks remain deferred by the owner.
