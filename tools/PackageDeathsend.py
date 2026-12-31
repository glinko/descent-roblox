"""Package the verified Unity player from VerifyDeathsend.ps1 and check the extracted files."""
import hashlib
import os
from pathlib import Path
import sys
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / "Builds/Windows"
ALLOWED = {"DEATHSEND.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
           "DEATHSEND_Data", "MonoBleedingEdge", "D3D12"}


def package(archive):
    guide = (ROOT / "docs/PLAY_DEATHSEND_RU.txt").read_text(encoding="utf-8")
    index = ROOT / "Unity/Assets/Deathsend/Resources/DeathsendFiles.txt"
    for row in index.read_text(encoding="utf-8").splitlines():
        expected, name = row.split("  ", 1)
        path = BUILD / "DEATHSEND_Data/StreamingAssets/Deathsend" / name
        if path.parent != BUILD / "DEATHSEND_Data/StreamingAssets/Deathsend" or path.name != name:
            raise ValueError("Invalid resource name")
        if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
            raise ValueError(f"Incorrect resource {name}")
    if not (BUILD / "DEATHSEND_Data/Managed/Assembly-CSharp.dll").is_file():
        raise ValueError("Missing game assembly")
    for name in ALLOWED - {"D3D12"}:
        if not (BUILD / name).exists():
            raise ValueError(f"Missing {name}")

    # Keep the player layout and include the reactor credits. Never include editor
    # projects, debugging symbols, test logs, user profiles or the source models.
    files = {}
    dest = archive.parent / "Unpacked"
    dest.mkdir()
    with ZipFile(archive, "x", compression=ZIP_DEFLATED, compresslevel=5) as z:
        for f in sorted(BUILD.rglob("*")):
            rel = f.relative_to(BUILD)
            if not f.is_file() or rel.parts[0] not in ALLOWED or f.suffix.lower() in {".pdb", ".log", ".meta"}:
                continue
            if BUILD.resolve() not in f.resolve().parents:
                raise ValueError(f"Unexpected link {rel}")
            data = f.read_bytes()
            key = "DEATHSEND/" + rel.as_posix()
            files[key] = hashlib.sha256(data).digest()
            z.writestr(key, data)
        data = guide.replace("\n", "\r\n").encode("utf-8-sig")
        files["DEATHSEND/PLAY_RU.txt"] = hashlib.sha256(data).digest()
        z.writestr("DEATHSEND/PLAY_RU.txt", data)
    with ZipFile(archive) as z:
        if set(z.namelist()) != set(files) or len(z.namelist()) != len(files):
            raise ValueError("Archive inventory mismatch")
        # Finish writing the entire tree before validating the copy the player opens.
        for entry in files:
            path = dest / entry
            path.parent.mkdir(parents=True, exist_ok=True)
            with path.open("xb") as target:
                target.write(z.read(entry))
                target.flush()
                os.fsync(target.fileno())
        for entry, expected in files.items():
            if hashlib.sha256((dest / entry).read_bytes()).digest() != expected:
                raise ValueError(f"Extracted file differs from original: {entry}")
    print(f"Checked {len(files)} extracted files ({archive.stat().st_size:,} bytes compressed)")


if __name__ == "__main__":
    package(Path(sys.argv[1]).resolve())
