"""Transcode generated station artwork to small RGBA runtime payloads.

This only resamples for the runtime image budget; original artwork is retained.
Use bundled Python (Pillow), then run PackStationTextures.cjs with Node >=24.
"""
from pathlib import Path
from PIL import Image
import hashlib
import json

root = Path(__file__).resolve().parents[1]
folder = root / "assets/textures/station"
records = []
for key in ("light", "dark"):
    source = folder / f"steel-panels-{key}.png"
    with Image.open(source) as artwork:
        assert artwork.width == artwork.height, "Texture must be square"
        pixels = artwork.convert("RGBA").resize((512, 512), Image.Resampling.LANCZOS)
        (folder / f"steel-panels-{key}.rgba").write_bytes(pixels.tobytes())
        records.append({"key": key, "source": source.name,
                        "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                        "originalSize": [artwork.width, artwork.height],
                        "runtimeSize": [512, 512], "tileStuds": 32})
(folder / "manifest.json").write_text(json.dumps({"origin": "Generated with built-in image_gen from user style references; original new artwork", "textures": records}, indent=2), encoding="utf8")
print(json.dumps(records, indent=2))
