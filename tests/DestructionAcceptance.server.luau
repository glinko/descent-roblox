--!strict
-- Install only in an active solo Studio session; never save this runtime fixture.
local Http=game:GetService("HttpService")
local H=require(game.ServerScriptService.Services.HangarService)
local S=require(game.ServerScriptService.Services.ShipService)
local D=require(game.ServerScriptService.Services.ShipDestructionService)
local Catalog=require(game.ReplicatedStorage.Shared.Config.ShipCatalog)
local p=game.Players:GetPlayers()[1]
local records={}
local ok,err=pcall(function()
	while not game.ReplicatedStorage.HangarAssets:GetAttribute("LaunchReady")do task.wait(.1)end
	local fragments=0;local colliders=0
	for _,id in Catalog.Order do
		local template=game.ReplicatedStorage.DestructionAssets.Wreckage[id]
		local intact=game.ServerStorage.FleetTemplates[id]:FindFirstChildOfClass("SurfaceAppearance")
		assert(intact,"Missing intact PBR") -- Map properties are Plugin-only; inspect them through Studio MCP.
		for _,f in template:GetChildren()do
			if f:IsA("Model")then
				assert(f.Art.MeshId~="","Nonpersistent fracture mesh")
				local material=f.Art:FindFirstChildOfClass("SurfaceAppearance")
				assert(material,"Missing wreckage PBR")
				fragments+=1;if f:FindFirstChild("CollisionProxy")then colliders+=1 end
			end
		end
	end
	assert(fragments==44 and colliders==14,"Incomplete fracture templates")
	assert(#game.ReplicatedStorage.DestructionAssets.VFX:GetChildren()==9,"Missing flipbooks")
	for _,id in Catalog.Order do
		assert(H.SelectShip(p,id));task.wait(.25);assert(H.Request(p,"Launch"));task.wait(.8)
		local ship=S.GetShip(p);assert(ship and ship:GetAttribute("ShipId")==id)
		assert(ship.Visual.DefaultSpaceship:GetAttribute("TriangleCount")==Catalog.Definitions[id].Triangles)
		assert(ship.Visual.DefaultSpaceship.MeshId~="","Intact mesh did not survive serialization")
		assert(ship.PrimaryPart.CFrame.LookVector:Dot(ship.Visual.DefaultSpaceship.CFrame.ZVector)>.999,"Native ship nose faces backward")
		assert(ship.CollisionHull.Size==Vector3.new(6,6,6));assert(ship:GetAttribute("Health")==100)
		local position=ship.PrimaryPart.Position
		D.Impact(ship,position,Vector3.yAxis,"Laser",false);task.wait(.25)
		D.Impact(ship,position,Vector3.yAxis,"Laser",true);task.wait(.25)
		D.Impact(ship,position,Vector3.yAxis,"Missile",false);task.wait(.25)
		S.SetHealth(p,0);assert(S.Eliminate(p,true,{damageType="Laser",position=position,normal=Vector3.yAxis}))
		assert(not S.Eliminate(p),"Duplicate destruction accepted")
		task.wait(3.5);local nextShip=S.GetShip(p);assert(nextShip and nextShip:GetAttribute("ShipId")==id)
		assert(p:GetAttribute("Health")==100);assert(H.Request(p,"Return"));task.wait(.8)
		table.insert(records,{id=id,triangles=Catalog.Definitions[id].Triangles,respawn=true,hullPreserved=true,persistentMesh=true,separatePBR=true,noseForward=true})
	end
	assert(require(game.ReplicatedStorage.Shared.Config.CombatConfig).PrimaryDamage==35)
end)
workspace:SetAttribute("DestructionServerAcceptance",Http:JSONEncode({passed=ok,error=if not ok then tostring(err)else nil,ships=records}))
print("[Destruction acceptance] "..workspace:GetAttribute("DestructionServerAcceptance"))
