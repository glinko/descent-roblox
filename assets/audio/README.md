# Original M7 audio cues

These short mono WAVs are synthesized by `tools/GenerateM7Audio.py`; they contain no third-party samples.

| File | Intended use |
|---|---|
| `laser-shot.wav` | Local primary-laser shot |
| `hit-confirm.wav` | Server-confirmed damage dealt |
| `shield-hit.wav` | Incoming damage absorbed by shield |
| `hull-hit.wav` | Incoming damage to hull |

To regenerate them, run `python tools/GenerateM7Audio.py` from the project root. The files are 22.05 kHz, mono PCM WAV and each is under 8 KB.

All four cues were uploaded through local Studio's Import Queue on 2026-10-12 with the owner's explicit approval. Each import cost 0 Robux. The assets belong to the signed-in creator `videntiumbias`; the experience remains unpublished.

| Cue | Roblox asset ID |
|---|---|
| Laser shot | `79168356351508` |
| Hit confirm | `73462767631327` |
| Shield hit | `122141914056928` |
| Hull hit | `103995857628923` |

`ReplicatedStorage.Shared.Config.AudioConfig` stores the content IDs and volumes. `AudioController` keeps four reusable client-local sounds and plays them in response to server-confirmed `LaserShot`, `HitConfirm`, `ShieldHit`, and `HullHit` events. Import completion and playback verification are separate checks; see [M7 audio evidence](../../docs/evidence/M7_AUDIO_20261012.md).
