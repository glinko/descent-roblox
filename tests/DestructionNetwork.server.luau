--!strict
-- Temporary Edit fixture for ExecuteMultiplayerTestAsync(2,{kind="DestructionNetwork"}).
local T=game:GetService("StudioTestService")
local args=T:GetTestArgs();if typeof(args)~="table" or args.kind~="DestructionNetwork"then return end
local RS=game:GetService("ReplicatedStorage")
local Players=game:GetService("Players")
local Run=game:GetService("RunService")
local remote=Instance.new("RemoteEvent");remote.Name="DestructionTestReport";remote.Parent=RS
local reports:{[number]:any}={}
remote.OnServerEvent:Connect(function(p,report)reports[p.UserId]=report end)
local finished=false
task.delay(150,function()if not finished then finished=true;T:EndTest({passed=false,error="network test timeout"})end end)
local function waitFor(fn:()->boolean,seconds:number,message:string)
	local deadline=os.clock()+seconds;while not fn() and os.clock()<deadline do task.wait(.05)end;assert(fn(),message)
end
local observation:{[string]:any}={}
local lock:RBXScriptConnection?=nil
local ok,err=xpcall(function()
	waitFor(function()return #Players:GetPlayers()==2 end,75,"Two clients did not join")
	waitFor(function()local h=RS:FindFirstChild("HangarAssets");return h and h:GetAttribute("LaunchReady")==true end,60,"Scene startup failed")
	local roster=Players:GetPlayers();table.sort(roster,function(a,b)return a.Name<b.Name end);local a,b=roster[1],roster[2]
	waitFor(function()return reports[a.UserId]~=nil and reports[b.UserId]~=nil end,30,"Clients not ready")
	local H=require(game.ServerScriptService.Services.HangarService);local S=require(game.ServerScriptService.Services.ShipService)
	assert(H.SelectShip(a,"Striker"));assert(H.SelectShip(b,"TideborneHunter"));assert(H.Request(a,"Launch"));assert(H.Request(b,"Launch"))
	waitFor(function()return workspace:GetAttribute("MatchPhase")=="Active"end,15,"Match did not start")
	local sa,sb=S.GetShip(a),S.GetShip(b);assert(sa and sb)
	local fa=CFrame.lookAt(Vector3.new(502,160,512),Vector3.new(522,160,512))
	local fb=CFrame.lookAt(Vector3.new(522,160,512),Vector3.new(502,160,512))
	lock=Run.PreSimulation:Connect(function()
		if sa.Parent then sa:PivotTo(fa);sa.PrimaryPart.AssemblyLinearVelocity=Vector3.zero;sa.PrimaryPart.AssemblyAngularVelocity=Vector3.zero end
		if sb.Parent then sb:PivotTo(fb);sb.PrimaryPart.AssemblyLinearVelocity=Vector3.zero;sb.PrimaryPart.AssemblyAngularVelocity=Vector3.zero end
	end)
	waitFor(function()return b:GetAttribute("SpawnProtected")==false end,4,"Protection did not expire")
	a:SetAttribute("DestructionTestShooter",true);b:SetAttribute("DestructionTestVictim",true)
	workspace:SetAttribute("DestructionTestFire",true)
	waitFor(function()return b:GetAttribute("Alive")==false end,8,"Laser did not destroy victim")
	workspace:SetAttribute("DestructionTestFire",false)
	observation.kills=a:GetAttribute("Kills");observation.health=b:GetAttribute("Health")
	assert(observation.kills==1 and observation.health==0,"Score/death mismatch")
	waitFor(function()return b:GetAttribute("Alive")==true end,5,"Victim did not respawn")
	assert(S.GetShip(b):GetAttribute("ShipId")=="TideborneHunter")
	waitFor(function()return reports[a.UserId] and reports[a.UserId].cleaned==true and reports[b.UserId] and reports[b.UserId].cleaned==true end,8,"Clients did not render/clean explosion")
	for _,p in roster do local r=reports[p.UserId];assert(r.seen==1 and r.wreck==true and r.animated==true and r.colliders<=2,"Client presentation failed")end
	observation.clients=reports;observation.damage=require(RS.Shared.Config.CombatConfig).PrimaryDamage
	assert(observation.damage==35)
end,debug.traceback)
if lock then lock:Disconnect()end
if not finished then finished=true;observation.passed=ok;observation.error=if not ok then tostring(err)else nil;print("[Destruction network] "..game.HttpService:JSONEncode(observation));T:EndTest(observation)end
