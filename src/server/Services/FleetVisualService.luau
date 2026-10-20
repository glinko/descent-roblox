--!strict
local Catalog=require(game.ReplicatedStorage.Shared.Config.ShipCatalog)
-- Full-resolution PBR and sharp geometry are baked in Edit, cloned at startup.
local Fleet={}
function Fleet.BuildTemplate(id:string):MeshPart
 local spec=Catalog.Definitions[id];assert(spec,"Unknown fleet ship")
 local prefabs=game.ServerStorage:WaitForChild("SharpPrefabs")
 assert(prefabs:GetAttribute("Ready")==true and prefabs:GetAttribute("Revision")=="Sharp.20261014","Sharp fleet is not baked")
 local source=prefabs.Intact:FindFirstChild(id)
 assert(source and source:IsA("MeshPart"),"Missing sharp airframe: "..id)
 local part=source:Clone();part.CFrame=part:GetAttribute("MeshRotation") or CFrame.identity
 assert(part.MeshId~="","Sharp airframe must use a persistent mesh asset")
 assert(part:GetAttribute("TriangleCount")==spec.Triangles and part:GetAttribute("VertexCount")==spec.Vertices,"Incomplete intact model")
 assert(part:FindFirstChildOfClass("SurfaceAppearance"),"Missing ship PBR material")
 return part
end
function Fleet.Start()
 local folder=Instance.new("Folder");folder.Name="FleetTemplates"
 for _,id in Catalog.Order do local part=Fleet.BuildTemplate(id);part.Parent=folder;print(("[Project Descent] sharp fleet ready: %s / %d triangles / published PBR"):format(id,Catalog.Definitions[id].Triangles)) end
 local old=game.ServerStorage:FindFirstChild(folder.Name);if old then old:Destroy()end;folder.Parent=game.ServerStorage;return folder
end
return Fleet
