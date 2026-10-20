"""Pack supplied hangar backgrounds as static runtime images (no uploads)."""
from pathlib import Path
from PIL import Image
import shutil
root = Path(__file__).resolve().parents[1]
source = Path(r'C:\Users\admin\.codex\codex-remote-attachments\01a113dd-62e5-7870-a306-18c6fb3ec5ec\0FEEDD4A-C0FE-4A85-B3E1-478B028FDA78')
out = root / 'assets/hangar'
out.mkdir(parents=True, exist_ok=True)
for name, index, size in [('Hangar', 2, (1024,576)), ('PilotBay',3,(576,768))]:
    original = source / f'{index}-Photo-{index}.jpg'
    shutil.copyfile(original, out / f'{name}-original.jpg')
    im = Image.open(original).convert('RGBA').resize(size, Image.Resampling.LANCZOS)
    im.save(out / f'{name}.png')
    (out / f'{name}.rgba').write_bytes(im.tobytes())
