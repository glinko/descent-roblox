"""Reproducible staging for the six owner-supplied airframes and station reactor.
Only the particular static triangle GLBs in this repository are supported.
All image streams stay byte-identical to the originals. Python 3.9+, stdlib only.
"""
import hashlib
import json
from pathlib import Path
import shutil
import struct

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "assets"
DEST = ROOT / "Unity/Assets/StreamingAssets/Deathsend"
FLEET = ART / "incoming/fleet-lowpoly-20261015"


def stage_mesh(source, expected, key, span):
    raw = source.read_bytes()
    if hashlib.sha256(raw).hexdigest() != expected:
        raise ValueError(f"{source.name} hash mismatch. Run git lfs pull and check the asset.")
    header, version, size, chunk, kind = struct.unpack_from("<4sIII4s", raw)
    assert header == b"glTF" and version == 2 and size == len(raw) and kind == b"JSON"
    doc = json.loads(raw[20:20+chunk])
    data = memoryview(raw)[28+chunk:]

    def read(index, kind):
        acc = doc["accessors"][index]
        assert acc["type"] == kind
        view = doc["bufferViews"][acc["bufferView"]]
        fmt = "<" + {5126:"f", 5125:"I", 5123:"H"}[acc["componentType"]] * {"VEC3":3, "VEC2":2, "SCALAR":1}[kind]
        start = view.get("byteOffset",0) + acc.get("byteOffset",0)
        stride = view.get("byteStride",struct.calcsize(fmt))
        return [struct.unpack_from(fmt,data,start+i*stride) for i in range(acc["count"])]

    # The reactor has a cancelling pair of +/-90 degree parent rotations.
    # All other source nodes are identity. Re-review transforms for any new hash.
    batches = []
    for mesh in doc["meshes"]:
        for p in mesh["primitives"]:
            assert p.get("mode",4) == 4
            a = p["attributes"]
            xyz = read(a["POSITION"],"VEC3")
            normals = read(a["NORMAL"],"VEC3")
            uv = read(a["TEXCOORD_0"],"VEC2")
            idx = [i[0] for i in read(p["indices"],"SCALAR")]
            assert len(xyz) == len(normals) == len(uv) < 65536 and max(idx) < len(xyz) and len(idx)%3 == 0
            mat = doc["materials"][p["material"]]
            props = mat["pbrMetallicRoughness"]
            stem = f"{key}_{len(batches)}"
            for slot, tex in (("base",props["baseColorTexture"]),("orm",props["metallicRoughnessTexture"]),("normal",mat["normalTexture"])):
                img = doc["images"][doc["textures"][tex["index"]]["source"]]
                view = doc["bufferViews"][img["bufferView"]]
                start = view.get("byteOffset",0)
                ext = {"image/png":"png","image/jpeg":"jpg"}[img["mimeType"]]
                (DEST / f"{stem}_{slot}.{ext}").write_bytes(data[start:start+view["byteLength"]])
            batches.append((xyz,normals,uv,idx,mat["name"]=="Bulb" if "name" in mat else False))
    axes = list(zip(*(v for b in batches for v in b[0])))
    origin = [(min(a)+max(a))*0.5 for a in axes]
    scale = span / max(max(a)-min(a) for a in axes)
    with (DEST / f"{key}.rfm").open("wb") as f:
        f.write(struct.pack("<4sI",b"RFM1",len(batches)))
        for xyz,normals,uv,idx,bulb in batches:
            f.write(struct.pack("<III",len(xyz),len(idx),bulb))
            for pos,n,t in zip(xyz,normals,uv):
                x,y,z = [(v-o)*scale for v,o in zip(pos,origin)]
                # RH glTF -> LH game space, positive Z forward. UV origin at top.
                f.write(struct.pack("<8f",-x,y,z,-n[0],n[1],n[2],*t))
            for i in range(0,len(idx),3):
                f.write(struct.pack("<3H",idx[i],idx[i+2],idx[i+1]))
    print(key, sum(len(b[3])//3 for b in batches), "triangles,", len(batches), "materials")


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    for item in json.loads((FLEET/"manifest.json").read_text())["ships"]:
        stage_mesh(FLEET/item["file"],item["sha256"],item["id"],5.5)
    stage_mesh(ART/"fleet/BroodTalon_LowPoly_Roblox.glb",
               "ba37e54833501434f69f43a23266b43800adac219dea307a5fd37b0bfb834cfe","Brood_Talon",5.5)
    stage_mesh(ART/"reactor/scifi_reactor_core.glb",json.loads((ART/"reactor/manifest.json").read_text())["sourceSha256"],"Reactor",18)
    sounds = ["hit-confirm", "hull-hit", "laser-shot", "shield-hit"]
    for path in [ART/"textures/station/steel-panels-dark.png",
                 ART/"textures/station/steel-panels-light.png", *(ART/"audio"/(name+".wav") for name in sounds)]:
        if path.stat().st_size < 1000:
            raise ValueError(f"Missing {path}, run git lfs pull")
        shutil.copyfile(path,DEST/path.name)
    (DEST/"Credits.txt").write_bytes(b"SciFi Reactor Core by iedalton (CC BY 4.0)\n"
        b"https://sketchfab.com/3d-models/scifi-reactor-core-b3fe00d6b73841a0b6b3a288efc03668\n"
        b"https://creativecommons.org/licenses/by/4.0/\n"
        b"Recentered, rescaled, axes and winding converted, in-game lighting and core glow added.\n"
        b"Ships supplied by project owner. Original station panels and synthesized cues.\n")
    index = ROOT / "Unity/Assets/Deathsend/Resources/DeathsendFiles.txt"
    entries = index.read_text(encoding="utf-8").splitlines()
    staged = {p.name for p in DEST.iterdir() if p.suffix.lower() != ".meta"}
    if len(entries) != 50 or len(staged) != 50:
        raise ValueError("Expected exactly 50 indexed resources in StreamingAssets/Deathsend")
    for entry in entries:
        expected, name = entry.split("  ", 1)
        if name not in staged:
            raise ValueError(f"Missing or repeated resource: {name}")
        staged.remove(name)
        path = DEST / name
        if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != expected:
            raise ValueError(f"Asset mismatch: {name}. Check the source and the tracked resource index.")
    print(f"Verified {len(entries)} runtime resources")


if __name__ == "__main__":
    main()
