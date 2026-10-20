--!strict
-- Server-only presentation gateway. Clients cannot request damage or destruction.
local RS=game:GetService("ReplicatedStorage")
local Physics=game:GetService("PhysicsService")
local Config=require(RS.Shared.Config.DestructionConfig)
local sequence=0
local Service={}
export type Context={damageType:string?,position:Vector3?,normal:Vector3?}
function Service.Start()
	for _,name in {Config.ShipCollisionGroup,Config.DebrisCollisionGroup}do
		if not Physics:IsCollisionGroupRegistered(name)then Physics:RegisterCollisionGroup(name)end
	end
	Physics:CollisionGroupSetCollidable(Config.DebrisCollisionGroup,Config.ShipCollisionGroup,false)
	Physics:CollisionGroupSetCollidable(Config.DebrisCollisionGroup,Config.DebrisCollisionGroup,false)
	for _,spec in {{"ShipDestruction","RemoteEvent"},{"ShipImpact","UnreliableRemoteEvent"}}do
		if not RS.Remotes:FindFirstChild(spec[1])then local r=Instance.new(spec[2]);r.Name=spec[1];r.Parent=RS.Remotes end
	end
end
function Service.Impact(ship:Model,position:Vector3,normal:Vector3,damageType:string,shield:boolean)
	local remote=RS.Remotes:FindFirstChild("ShipImpact") :: UnreliableRemoteEvent?
	local root=ship.PrimaryPart
	if remote then remote:FireAllClients({ship=ship,position=position,normal=normal,
		localPosition=if root then root.CFrame:PointToObjectSpace(position)else nil,
		localNormal=if root then root.CFrame:VectorToObjectSpace(normal)else nil,
		damageType=damageType,shield=shield})end
end
function Service.DestroyShip(ship:Model,context:Context?)
	local root=ship.PrimaryPart;if not root then return end
	sequence+=1
	local remote=RS.Remotes:FindFirstChild("ShipDestruction") :: RemoteEvent?
	if not remote then return end
	remote:FireAllClients({sequence=sequence,shipId=ship:GetAttribute("ShipId"),ownerUserId=ship:GetAttribute("OwnerUserId"),life=ship:GetAttribute("ShipLife"),
		cframe=root.CFrame,velocity=root.AssemblyLinearVelocity,scale=ship:GetAttribute("VisualScale") or 1,
		position=if context and context.position then context.position else root.Position,
		normal=if context and context.normal then context.normal else root.CFrame.UpVector,
		damageType=if context and context.damageType then context.damageType else "Unknown"})
end
return Service
