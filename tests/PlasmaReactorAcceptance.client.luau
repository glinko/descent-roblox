--!strict
local P=game.Players.LocalPlayer
local Flight=require(P.PlayerScripts.Controllers.FlightController)
local Input=require(P.PlayerScripts.Controllers.InputController)
require(P.PlayerScripts.Controllers.UIState).Open(nil)
local remote=game.ReplicatedStorage:WaitForChild("PlasmaReactorTest")
local out={}
local function waitReady(kind)
 remote:FireServer(kind)
 local stop=os.clock()+5
 repeat task.wait(.05)until remote:GetAttribute("Ready")==kind or os.clock()>stop
 assert(remote:GetAttribute("Ready")==kind,"Server fixture did not reposition")
 task.wait(.5)
end
local function fx()
 local model=Flight.GetVisualShip();assert(model and model.PrimaryPart)
 local folder=model:WaitForChild("EngineFX",5);assert(folder)
 local beams=0;local trails=0
 for _,glow in folder:GetChildren()do
  assert(glow:IsA("BasePart")and glow.Material==Enum.Material.Neon and not glow.CanCollide and not glow.CanQuery)
  if glow.PlasmaJet.Enabled then beams+=1 end;if glow.PlasmaTrail.Enabled then trails+=1 end
 end
 assert(#folder:GetChildren()==3,"Need three nozzles")
 return beams,trails
end
local ok,err=xpcall(function()
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero});task.wait(1)
 local idleBeams,idleTrails=fx();assert(idleBeams==0 and idleTrails==0,"Idle jets remained active")
 Input.SetStudioOverride({translation=Vector3.new(0,0,-.35),rotation=Vector3.zero});task.wait(.5)
 local beams,trails=fx();assert(beams==3 and trails==3,"Three moving jets/trails missing")
 script:SetAttribute("Stage","Plasma")
 local frames=0;local seconds=0;local maxDt=0
 local connection=game:GetService("RunService").RenderStepped:Connect(function(dt)frames+=1;seconds+=dt;maxDt=math.max(maxDt,dt)end)
 task.wait(3);connection:Disconnect()
 out.soloFrameRate=frames/seconds;out.maxFrameSeconds=maxDt;out.movingJets=beams;out.movingTrails=trails
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero});task.wait(1)
 beams,trails=fx();assert(beams==0 and trails==0,"Plasma did not settle");out.idleGlow=true;out.settled=true
 waitReady("Collision")
 script:SetAttribute("Stage","Collision")
 Input.SetStudioOverride({translation=Vector3.new(0,0,-1),rotation=Vector3.zero})
 local maxClient=0;local maxServer=0;local start=os.clock()
 repeat
  task.wait(.03);maxClient=math.max(maxClient,Flight.GetVisualShip().PrimaryPart.Position.X)
  maxServer=math.max(maxServer,Flight.GetAuthoritativeShip().PrimaryPart.Position.X)
 until os.clock()-start>2
 assert(maxClient<=510.9 and maxServer<=510.9,"Passed through reactor: "..maxClient.." / "..maxServer)
 out.maxClientX=maxClient;out.maxServerX=maxServer;out.reactorBlocked=true
 Input.SetStudioOverride({translation=Vector3.new(0,0,1),rotation=Vector3.zero});task.wait(.5)
 assert(Flight.GetVisualShip().PrimaryPart.Position.X<505,"Cannot back away")
 out.reverseRecovery=true
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero});task.wait(.4)
 waitReady("Exit")
 Input.SetStudioOverride({translation=Vector3.new(0,0,-.6),rotation=Vector3.zero});task.wait(1)
 assert(Flight.GetVisualShip().PrimaryPart.Position.Z<488 and P:GetAttribute("Alive")==true,"Exit approach blocked")
 out.exitClear=true
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero});task.wait(.4)
 local life=P:GetAttribute("ShipLife");game.ReplicatedStorage.Remotes.SandboxRespawn:FireServer()
 start=os.clock();repeat task.wait(.1)until P:GetAttribute("ShipLife")~=life or os.clock()-start>6
 assert(P:GetAttribute("ShipLife")~=life,"Respawn failed");task.wait(.7);fx();out.respawnFX=true
 local reactor=workspace.Arena.PvPArena.Landmarks.ReactorLandmark.SciFiReactorCore
 assert(reactor:GetScale()==26 and (reactor:GetPivot().Position-Vector3.new(524,96,512)).Magnitude<.01)
 local bulb=reactor.Reactor_Bulb_1
 assert(bulb.Material==Enum.Material.Neon and bulb.CoreGlow.Enabled)
 out.glowingCore=true;out.reactorScale=26
 out.damage=require(game.ReplicatedStorage.Shared.Config.CombatConfig).PrimaryDamage;assert(out.damage==35)
end,debug.traceback)
Input.SetStudioOverride(nil)
script:SetAttribute("Result",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=out}))
script:SetAttribute("Stage","Done")
print("[Plasma/reactor acceptance]",ok,err or "passed")
