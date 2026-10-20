--!strict
-- Install in PlayerScripts only during Studio Play; observes actual server events.
local Http=game:GetService("HttpService")
local D=require(game.Players.LocalPlayer.PlayerScripts.Controllers.ShipDestructionController)
local records={}
local impacts=0
local impactErrors={}
game.ReplicatedStorage.Remotes.ShipImpact.OnClientEvent:Connect(function(data)
	impacts+=1
	task.delay(.08,function()
		for _,e in workspace:GetDescendants()do
			if e:IsA("ParticleEmitter") and e.FlipbookLayout==Enum.ParticleFlipbookLayout.Grid4x4 and e.FlipbookIncompatible~=""then table.insert(impactErrors,e.FlipbookIncompatible)end
		end
	end)
end)
game.ReplicatedStorage.Remotes.ShipDestruction.OnClientEvent:Connect(function(data)
	task.delay(.4,function()
		local wreck=workspace:FindFirstChild("LocalWreckage_"..data.shipId)
		local colliders=0;local parts=0;local incompatible={};local moving=false;local flipbooks=0;local animated=false
		if wreck then for _,x in wreck:GetDescendants()do
			if x:IsA("BasePart")then
				parts+=1;if x.CanCollide then colliders+=1 end
				if x.AssemblyLinearVelocity.Magnitude>1 and not x.Anchored then moving=true end
			elseif x:IsA("ParticleEmitter") and x.FlipbookLayout==Enum.ParticleFlipbookLayout.Grid4x4 and x.FlipbookIncompatible~=""then table.insert(incompatible,x.FlipbookIncompatible)
			elseif x:IsA("BillboardGui") and x:GetAttribute("FlipbookFrames")==16 then
				flipbooks+=1;local image=x:FindFirstChild("FlipbookFrame");if image and image:IsA("ImageLabel") and image.ImageRectOffset~=Vector2.zero then animated=true end
			end
		end end
		D.DestroyShip(data) -- same event must be deduplicated
		local duplicateCount=0;for _,x in workspace:GetChildren()do if x.Name=="LocalWreckage_"..data.shipId then duplicateCount+=1 end end
		local record={id=data.shipId,parts=parts,colliders=colliders,moving=moving,flipbookErrors=incompatible,flipbooks=flipbooks,animated=animated,deduplicated=duplicateCount==1,core= wreck and wreck:FindFirstChild("CollapsingPlasmaCore")~=nil}
		table.insert(records,record)
		task.delay(3.7,function()
			-- Debris destruction is serviced on engine steps; allow a bounded grace under Studio load.
			local deadline=os.clock()+1
			while wreck and wreck.Parent and os.clock()<deadline do task.wait(.05)end
			record.cleaned=not wreck or wreck.Parent==nil
			workspace:SetAttribute("DestructionClientAcceptance",Http:JSONEncode({ships=records,stats=D.GetStats(),impacts=impacts,impactErrors=impactErrors}))
		end)
	end)
end)
