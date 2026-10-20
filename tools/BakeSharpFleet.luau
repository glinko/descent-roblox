--!strict
-- Run in local Studio Edit, one ship per MCP call. PBR comes from native imports.
local Asset=game:GetService("AssetService")
local data=game.ServerScriptService.Assets.SharpData
local metadata=game:GetService("HttpService"):JSONDecode(require(data.Manifest))
local published=game:GetService("HttpService"):JSONDecode(require(game.ServerScriptService.Assets.SharpPublishedAssets))
local Bake={}
local rotation=CFrame.Angles(0,math.pi,0)
local function native(uri:string,spec:any,collision:boolean?):MeshPart
 assert(type(uri)=="string" and string.find(uri,"rbxassetid://",1,true)==1,"Missing published mesh")
 local content=Content.fromUri(uri)
 local editable=Asset:CreateEditableMeshAsync(content);assert(editable,"Native mesh could not be read")
 local triangles=#editable:GetFaces();local vertices=#editable:GetVertices();editable:Destroy()
 assert(triangles==spec.faceCount,"Importer changed triangle count")
 local p=Asset:CreateMeshPartAsync(content,{CollisionFidelity=Enum.CollisionFidelity.Hull,RenderFidelity=Enum.RenderFidelity.Precise})
 p.Size=Vector3.new(spec.size[1],spec.size[2],spec.size[3])
 local offset=spec.offset or {0,0,0};p.CFrame=CFrame.new(-offset[1],offset[2],-offset[3])*rotation
 p:SetAttribute("MeshRotation",rotation);p:SetAttribute("TriangleCount",triangles);p:SetAttribute("VertexCount",vertices)
 p.Color=Color3.new(1,1,1);p.Material=Enum.Material.SmoothPlastic;p.Anchored=true;p.Massless=true
 p.CanCollide=collision==true;p.CanQuery=false;p.CanTouch=false;p.CastShadow=false;p.DoubleSided=true
 return p
end
local function folder(parent:Instance,name:string):Folder
 local existing=parent:FindFirstChild(name)
 if existing then assert(existing:IsA("Folder"));return existing end
 local f=Instance.new("Folder");f.Name=name;f.Parent=parent;return f
end
function Bake.Ship(id:string)
 assert(not game:GetService("RunService"):IsRunning(),"Bake only in Edit")
 local spec=metadata.ships[id];assert(spec)
 local root=folder(game.ServerStorage,"SharpPrefabs");root:SetAttribute("Ready",false)
 root:SetAttribute("Revision",metadata.revision)
 local materials=game.ServerStorage.SharpMaterials
 local intact=folder(root,"Intact");local wreckage=folder(root,"Wreckage")
 local art=native(published[id].intact,spec);art.Name=id;art.CFrame=rotation
 art.RenderFidelity=Enum.RenderFidelity.Precise
 materials.Intact[id]:Clone().Parent=art
 art:SetAttribute("ShipId",id);art:SetAttribute("Revision",metadata.revision)
 art:SetAttribute("SourceLength",spec.size[3]);art:SetAttribute("SourceSha256",spec.sourceSha256)
 art:SetAttribute("SourceVertexCount",spec.vertexCount)
 art:SetAttribute("AssetKey","Sharp_"..id);art:SetAttribute("Author","Owner-supplied TRELLIS.2 / Sharp Blender release")
 art:SetAttribute("ColorSourcePixels",4096);art:SetAttribute("NormalSourcePixels",2048)
 if intact:FindFirstChild(id) then intact[id]:Destroy()end;art.Parent=intact
 local model=Instance.new("Model");model.Name=id;model.WorldPivot=CFrame.identity
 model:SetAttribute("Style",spec.style);model:SetAttribute("Revision",metadata.revision)
 model:SetAttribute("CoreOffset",Vector3.new(-spec.coreOffset[1],spec.coreOffset[2],-spec.coreOffset[3]))
 model:SetAttribute("CoreRadius",spec.coreRadius or 0)
 for _,f in spec.fragments do
  local fragment=Instance.new("Model");fragment.Name=f.name
  fragment:SetAttribute("Collapse",f.collapseInsteadOfScatter);fragment:SetAttribute("PhysicsRecommended",f.physicsRecommended)
  fragment:SetAttribute("MassFraction",f.massFraction)
  local mesh=native(published[id].fragments[f.name],f);mesh.Name="Art";mesh.RenderFidelity=Enum.RenderFidelity.Precise
  materials.Wreckage[id]:Clone().Parent=mesh;mesh.Parent=fragment
  local primary:BasePart=mesh
  if f.physicsRecommended then
   local proxy=native(published[id].collision[f.name],f.collision,true);proxy.Name="CollisionProxy";proxy.Transparency=1;proxy.Parent=fragment
   local weld=Instance.new("WeldConstraint");weld.Part0=proxy;weld.Part1=mesh;weld.Parent=proxy;primary=proxy
  end
  fragment.PrimaryPart=primary;fragment.Parent=model;task.wait()
 end
 if wreckage:FindFirstChild(id)then wreckage[id]:Destroy()end;model.Parent=wreckage
 return {id=id,triangles=art:GetAttribute("TriangleCount"),vertices=art:GetAttribute("VertexCount"),fragments=#model:GetChildren()}
end
function Bake.Finalize()
 local root=game.ServerStorage.SharpPrefabs
 local count=0
 for id,spec in metadata.ships do
  local art=root.Intact:FindFirstChild(id)
  assert(art and art:IsA("MeshPart") and art.MeshId==published[id].intact,"Missing persistent intact mesh")
  assert(#root.Wreckage[id]:GetChildren()==#spec.fragments,"Incomplete wreckage")
 end
 for _,p in root:GetDescendants()do
  if p:IsA("MeshPart")then
   assert(p.MeshId~="" and p.RenderFidelity==Enum.RenderFidelity.Precise,"Nonpersistent or simplified mesh")
   count+=1
  end
 end
 assert(count==63,"Incomplete five-ship release")
 root:SetAttribute("Revision",metadata.revision);root:SetAttribute("Ready",true)
 return count
end
return Bake
