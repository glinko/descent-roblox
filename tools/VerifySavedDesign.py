"""Read-only check of the saved Studio place against maintained Luau sources."""
from pathlib import Path
import base64
import json
import sys
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
place = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else root / "ProjectDescent.rbxlx"
tree = ET.parse(place)
items = {}
all_items = []

def crawl(item, prefix=""):
    name = item.find("./Properties/string[@name='Name']")
    name = name.text if name is not None else item.attrib["class"]
    path = f"{prefix}.{name}" if prefix else name
    items[path] = item
    all_items.append((path, item))
    for child in item.findall("Item"):
        crawl(child, path)

for item in tree.getroot().findall("Item"):
    crawl(item)

roots = {"shared": "ReplicatedStorage.Shared", "server": "ServerScriptService", "client": "StarterPlayer.StarterPlayerScripts"}
matched = 0
for source in (root / "src").rglob("*.luau"):
    rel = source.relative_to(root / "src")
    leaf = source.name.removesuffix(".luau").removesuffix(".server").removesuffix(".local")
    path = roots[rel.parts[0]] + "." + ".".join((*rel.parts[1:-1], leaf))
    assert path in items, f"Saved script missing: {path}"
    stored = items[path].find("./Properties/ProtectedString[@name='Source']")
    assert stored is not None, f"Saved script has no Source: {path}"
    assert (stored.text or "").replace("\r\n", "\n").rstrip() == source.read_text(encoding="utf-8-sig").replace("\r\n", "\n").rstrip(), f"Source differs: {path}"
    matched += 1

for path in items:

    assert not any(name in path for name in ("DestructionServerProbe", "DestructionClientProbe", "DestructionNetworkServerProbe", "DestructionNetworkClientProbe", "DestructionShowcase")), f"Temporary destruction fixture saved: {path}"
    assert not any(name in path for name in ("HangarLifecycleProbe", "HangarStateProbe", "HangarEditPreview")), f"Temporary hangar fixture saved: {path}"
    assert not any(name in path for name in ("PlasmaReactorServerProbe", "PlasmaReactorClientProbe", "PlasmaFPSProbe", "PlasmaReactorTest")), f"Plasma/reactor fixture saved: {path}"
    assert not any(name in path for name in ("DefaultShipAcceptanceProbe", "DefaultShipEditPreview", "DefaultShipPreview")), f"Temporary ship script saved: {path}"
    assert not any(name in path for name in ("StationTextureAcceptanceProbe", "StationTextureEditPreview")), f"Temporary texture script saved: {path}"
    assert not any(name in path for name in ("ReactorAcceptanceProbe", "CC0EditPreview", "ReactorEditPreview")), f"Temporary reactor script saved: {path}"
    assert not any(name in path for name in ("DesignServerProbe", "DesignClientProbe", "PickupDiagnosis", "HeatFixServerProbe", "HeatFixClientProbe", "CC0ArtAcceptance", "CC0ClientProbe", "CC0ImportCapabilityProbe", "CC0BakedProbe")), f"Test fixture saved: {path}"
workspace_attrs = items["Workspace"].find("./Properties/BinaryString[@name='AttributesSerialize']")
if workspace_attrs is not None and workspace_attrs.text:
    attrs = base64.b64decode(workspace_attrs.text)
    assert b"DesignTest" not in attrs and b"DesignSoloResult" not in attrs, "Test attributes saved"
    assert b"HeatFix" not in attrs, "Laser test attributes saved"
    assert b"HangarLifecycleResult" not in attrs, "Hangar test attributes saved"
walls = sum(p.startswith("Workspace.Arena.PvPArena.HullWalls.") and item.attrib["class"] in ("Part", "MeshPart", "WedgePart") for p, item in all_items)
decor = sum(p.startswith("Workspace.Arena.PvPArena.Design.") and item.attrib["class"] == "Part" for p, item in all_items)
assert walls == 845 and decor == 47, (walls, decor)
textures = [(p, i) for p, i in all_items if p.startswith("Workspace.Arena.PvPArena.HullWalls.") and i.attrib["class"] == "Texture" and ".StationSkin_" in p]
if (root / "src/server/Services/StationTextureService.luau").exists():
    assert len(textures) == 845, f"Missing saved station textures: {len(textures)}"
    for path, item in textures:
        assert item.find("./Properties/float[@name='StudsPerTileU']").text == "32", path
        assert item.find("./Properties/float[@name='StudsPerTileV']").text == "32", path
combat = (root / "src/shared/Config/CombatConfig.luau").read_text(encoding="utf-8-sig")
assert "PrimaryDamage = 35" in combat
reactor_collision_parts = 0
if (root / "src/shared/Config/ReactorConfig.luau").exists():
    mount = "Workspace.Arena.PvPArena.Obstacles.ReactorWallMount."
    collision = [(p, i) for p, i in all_items if p.startswith(mount) and i.attrib["class"] == "Part"]
    assert len(collision) == 6, "Missing reactor vessel/mount collision"
    for path, item in collision:
        assert item.find("./Properties/bool[@name='CanCollide']").text == "true", path
    vessel = items[mount + "PressureVessel"].find("./Properties/CoordinateFrame[@name='CFrame']")
    assert [float(vessel.find(axis).text) for axis in ("X", "Y", "Z")] == [524, 96, 520.5]
    reactor_collision_parts = len(collision)
result = {"place": str(place), "matchedSources": matched, "wallParts": walls, "decorativeParts": decor,
          "noTestFixtures": True, "noTestAttributes": True, "laserDamage": 35, "stationTexturedFaces": len(textures), "reactorCollisionParts": reactor_collision_parts, "fileBytes": place.stat().st_size}
print(json.dumps(result, indent=2))
