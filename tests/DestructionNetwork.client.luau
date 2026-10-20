--!strict
local T=game:GetService("StudioTestService");local args=T:GetTestArgs()
if typeof(args)~="table" or args.kind~="DestructionNetwork"then return end
local RS=game:GetService("ReplicatedStorage");local Players=game:GetService("Players")
local p=Players.LocalPlayer
local remote=RS:WaitForChild("DestructionTestReport",90);if not remote then return end
local seen=0
RS.Remotes:WaitForChild("ShipDestruction").OnClientEvent:Connect(function(data)
	seen+=1
	task.delay(.4,function()
		local wreck=workspace:FindFirstChild("LocalWreckage_"..data.shipId);local animated=false;local colliders=0
		if wreck then for _,x in wreck:GetDescendants()do
			if x:IsA("BasePart") and x.CanCollide then colliders+=1
			elseif x:IsA("ImageLabel") and x.Name=="FlipbookFrame" and x.ImageRectOffset~=Vector2.zero then animated=true end
		end end
		task.delay(3.7,function()remote:FireServer({seen=seen,wreck=wreck~=nil,animated=animated,colliders=colliders,cleaned=not wreck or wreck.Parent==nil})end)
	end)
end)
local deadline=os.clock()+75
while not p.PlayerGui:FindFirstChild("Hangar") and os.clock()<deadline do task.wait(.1)end
remote:FireServer({ready=true})
task.spawn(function()
	local fire=RS.Remotes:WaitForChild("FirePrimary")
	while true do
		if workspace:GetAttribute("DestructionTestFire")==true and p:GetAttribute("DestructionTestShooter")==true then
			local target:Player?=nil;for _,other in Players:GetPlayers()do if other:GetAttribute("DestructionTestVictim")==true then target=other end end
			local own=workspace.Ships:FindFirstChild("Ship_"..p.UserId);local victim=if target then workspace.Ships:FindFirstChild("Ship_"..target.UserId)else nil
			if own and victim and own:IsA("Model") and victim:IsA("Model") and own.PrimaryPart and victim.PrimaryPart then
				local delta=victim.PrimaryPart.Position-own.PrimaryPart.Position;if delta.Magnitude>.1 then fire:FireServer(delta.Unit)end
			else fire:FireServer(nil)end
		elseif p:GetAttribute("DestructionTestShooter")==true then fire:FireServer(nil)end
		task.wait(.08)
	end
end)
