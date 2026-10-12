"""Generate short original mono PCM cues for the M7 combat feedback pass."""

from __future__ import annotations

import math
import random
import struct
import wave
from pathlib import Path


SAMPLE_RATE = 22_050
OUTPUT_DIR = Path(__file__).resolve().parents[1] / "assets" / "audio"


def write_tone(name: str, duration: float, synthesize) -> Path:
    frame_count = round(SAMPLE_RATE * duration)
    samples = [synthesize(index / SAMPLE_RATE, index / max(1, frame_count - 1)) for index in range(frame_count)]
    peak = max((abs(sample) for sample in samples), default=1.0)
    gain = min(1.0, 0.84 / max(peak, 1e-9))
    pcm = b"".join(struct.pack("<h", round(max(-1.0, min(1.0, sample * gain)) * 32767)) for sample in samples)
    path = OUTPUT_DIR / name
    with wave.open(str(path), "wb") as audio:
        audio.setnchannels(1)
        audio.setsampwidth(2)
        audio.setframerate(SAMPLE_RATE)
        audio.writeframes(pcm)
    return path


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    noise = random.Random(20261012)

    write_tone(
        "laser-shot.wav",
        0.09,
        lambda t, p: (math.sin(2 * math.pi * (920 - 430 * p) * t)
                      + 0.18 * math.sin(2 * math.pi * (1840 - 860 * p) * t)) * (1 - p) ** 1.8,
    )
    write_tone(
        "hit-confirm.wav",
        0.075,
        lambda t, p: math.sin(2 * math.pi * (1480 - 420 * p) * t) * (1 - p) ** 2.4,
    )
    write_tone(
        "shield-hit.wav",
        0.16,
        lambda t, p: (math.sin(2 * math.pi * 680 * t) + 0.55 * math.sin(2 * math.pi * 1030 * t)
                      + 0.15 * noise.uniform(-1, 1)) * (1 - p) ** 3,
    )
    write_tone(
        "hull-hit.wav",
        0.18,
        lambda t, p: (math.sin(2 * math.pi * (150 - 78 * p) * t)
                      + 0.22 * noise.uniform(-1, 1)) * (1 - p) ** 2.2,
    )

    for path in sorted(OUTPUT_DIR.glob("*.wav")):
        print(f"{path.name}\t{path.stat().st_size} bytes")


if __name__ == "__main__":
    main()
