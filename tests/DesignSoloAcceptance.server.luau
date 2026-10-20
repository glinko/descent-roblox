--!strict
local Players=game:GetService("Players")
local rs=game:GetService("ReplicatedStorage")
local svc=game.ServerScriptService.Services
local Ship=require(svc.ShipService)
local Match=require(svc.MatchService)
local Score=require(svc.ScoreService)
local reportRemote=Instance.new("RemoteEvent");reportRemote.Name="DesignTestReport";reportRemote.Parent=rs
local report
reportRemote.OnServerEvent:Connect(function(_,r) report=r end)
local function waitFor(f,seconds,why)
 local untilAt=os.clock()+seconds
 while not f() and os.clock()<untilAt do task.wait(0.05) end
 assert(f(),why)
end
local out={}
local ok,err=xpcall(function()
 waitFor(function() return #Players:GetPlayers()==1 and report~=nil and workspace:GetAttribute("MatchPhase")=="Active" end,15,"pilot not ready")
 local p=Players:GetPlayers()[1]
 p:SetAttribute("DesignTestRole","Pilot")
 workspace:SetAttribute("DesignTestPilot",p.UserId)
 assert(#workspace.Ships:GetChildren()==1,"duplicate own ship")
 local arena=workspace.Arena.PvPArena
 for _,spec in {{name="PickupSpawn_RapidFire",offset=Vector3.new(0,30,0),attribute="RapidFireExpiresAt"},
 {name="PickupSpawn_LaserUpgrade",offset=Vector3.new(0,-5,26),attribute="LaserUpgradeExpiresAt"},
 {name="PickupSpawn_Shield",offset=Vector3.new(0,-5,-26),attribute="Shield"}} do
  local target=arena.Markers.PickupSpawns[spec.name].Position+Vector3.new(0,5,0)
  local ship=Ship.GetShip(p); assert(ship==workspace.Ships:FindFirstChild("Ship_"..p.UserId),"ship identity mismatch")
  ship:PivotTo(CFrame.new(target+spec.offset));ship.PrimaryPart.AssemblyLinearVelocity=Vector3.zero
  workspace:SetAttribute("DesignTestGoal",target);workspace:SetAttribute("DesignTestStage","Fly")
  waitFor(function()return (p:GetAttribute(spec.attribute)or 0)>0 end,5,"flight collection failed: "..spec.name)
  workspace:SetAttribute("DesignTestStage","Idle")
 end
 out.flightPickups=true
 waitFor(function()return workspace:GetAttribute("MatchPhase")=="Escape" end,30,"escape did not open")
 local gate=arena.Landmarks.MeltdownExit.EscapeTrigger
 local ship=Ship.GetShip(p);ship:PivotTo(gate.CFrame);ship.PrimaryPart.AssemblyLinearVelocity=Vector3.zero
 task.wait(0.1);if p:GetAttribute("Escaped")~=true then assert(Match.TryEscape(p),"escape rejected") end
 local life=p:GetAttribute("ShipLife")
 Ship.Eliminate(p);Score.RecordEnvironmentalDeath(p)
 waitFor(function()return p:GetAttribute("Alive")==true and p:GetAttribute("ShipLife")~=life end,5,"respawn failed")
 assert(p:GetAttribute("EscapeSurvivalEligible")==false,"survival eligibility restored on respawn")
 p:SetAttribute("Kills",20)
 assert(workspace:GetAttribute("MatchPhase")=="Escape","escape ended at kill target")
 waitFor(function()return workspace:GetAttribute("MatchPhase")=="Results" end,15,"results missing")
 assert(p:GetAttribute("Score")==500,"survival bonus awarded after death")
 out.checkpointDeathRespawn=true;out.score=p:GetAttribute("Score");out.life=p:GetAttribute("ShipLife")
end,debug.traceback)
workspace:SetAttribute("DesignSoloResult",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=out,client=report}))
print("[Design solo]",ok,err or "passed")
