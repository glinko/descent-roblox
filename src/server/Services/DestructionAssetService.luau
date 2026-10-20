--!strict
local RS=game:GetService("ReplicatedStorage")
local Static=require(script.Parent.StaticContentService)
local Catalog=require(RS.Shared.Config.ShipCatalog)
local Assets={}
function Assets.Start()
	local data=script.Parent.Parent.Assets.DestructionData
	local metadata=game:GetService("HttpService"):JSONDecode(require(script.Parent.Parent.Assets.SharpData.Manifest))
	local prefabs=game.ServerStorage:WaitForChild("SharpPrefabs")
	assert(prefabs:GetAttribute("Ready")==true and prefabs:GetAttribute("Revision")==metadata.revision,"Sharp wreckage is not baked")
	local assets=Instance.new("Folder");assets.Name="DestructionAssets";assets.Parent=RS
	local wreckage=prefabs.Wreckage:Clone();wreckage.Parent=assets
	for _,id in Catalog.Order do
		local spec=metadata.ships[id];local model=wreckage:FindFirstChild(id)
		assert(model and #model:GetChildren()==#spec.fragments,"Incomplete sharp wreckage: "..id)
		print(("[Project Descent] wreckage ready: %s / %d fragments"):format(id,#spec.fragments))
	end
	local vfx=Instance.new("Folder");vfx.Name="VFX";vfx.Parent=assets
	for id,effect in metadata.effects do
		local decal=Instance.new("Decal");decal.Name=id;decal.ColorMapContent=Static.Image(data.VFX[id].Albedo,effect.size)
		decal:SetAttribute("Duration",effect.duration);decal.Parent=vfx;task.wait()
	end
	assets:SetAttribute("Ready",true);return assets
end
return Assets
