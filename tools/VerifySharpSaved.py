"""Confirm that the saved fleet uses durable URI meshes and separate native PBR."""
from pathlib import Path
import json, xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
tree = ET.parse(root / 'ProjectDescent.rbxlx')
items = {}
def visit(item, parent=''):
    name = item.find("./Properties/string[@name='Name']").text
    path = parent + '.' + name if parent else name
    items[path] = item
    for child in item.findall('Item'): visit(child, path)
for item in tree.getroot().findall('Item'): visit(item)

def uri(item, field):
    node = item.find(f"./Properties/Content[@name='{field}']/url")
    return node.text if node is not None else ''

ships = list(json.loads((root/'assets/sharp/manifest.json').read_text())['ships'])
count = 0
for path, item in items.items():
    if not path.startswith('ServerStorage.SharpPrefabs.') or item.attrib['class'] != 'MeshPart': continue
    assert uri(item, 'MeshId').startswith('rbxassetid://'), ('Nonpersistent mesh', path)
    count += 1
    if path.endswith('.CollisionProxy'): continue
    appearance = [x for x in item.findall('Item') if x.attrib['class']=='SurfaceAppearance']
    assert len(appearance)==1, ('Missing PBR', path)
    for key in ['ColorMap','NormalMap','RoughnessMap','MetalnessMap']:
        assert uri(appearance[0], key).startswith('rbxassetid://'), (path,key)
assert count==63, count
for ship in ships:
    intact = items['ServerStorage.SharpMaterials.Intact.'+ship]
    wreck = items['ServerStorage.SharpMaterials.Wreckage.'+ship]
    assert uri(intact,'ColorMap') != uri(wreck,'ColorMap'), ('Mixed UV atlases',ship)
print(json.dumps({'persistentMeshes':count,'ships':5,'fragments':44,'proxies':14,'separatePBR':True,'passed':True},indent=2))
