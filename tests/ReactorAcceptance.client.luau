--!strict
local P=game.Players.LocalPlayer
local Input=require(P.PlayerScripts.Controllers.InputController)
local Flight=require(P.PlayerScripts.Controllers.FlightController)
local UI=require(P.PlayerScripts.Controllers.UIState)
UI.Open(nil)
Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
local report={}
local ok,err=xpcall(function()
 task.wait(1)
 local arena=workspace.Arena.PvPArena
 local landmark=arena.Landmarks.ReactorLandmark
 local core=landmark.SciFiReactorCore
 local meshes=0;local faces=0;local maxBatch=0
 for _,part in core:GetChildren()do if part:IsA("MeshPart")then
  assert(part.MeshContent.SourceType==Enum.ContentSourceType.Opaque,"mesh content missing")
  assert(not part.CanCollide and not part.CanQuery,"reactor changed collision")
  local count=part:GetAttribute("TriangleCount");faces+=count;maxBatch=math.max(maxBatch,count);meshes+=1
 end end
 assert(meshes==9 and faces==61296 and maxBatch<=12000,"source geometry incomplete")
 for _,part in landmark:GetChildren()do if part:IsA("BasePart")then assert(part.Transparency==1,"placeholder visible")end end
 local gate=arena.Landmarks.MeltdownExit.EscapeTrigger
 assert((gate.Position-Vector3.new(512,96,488)).Magnitude<.01,"exit moved")
 report.meshes=meshes;report.triangles=faces;report.maxBatch=maxBatch;report.exitPreserved=true
 local credits=P.PlayerGui:WaitForChild("AssetCredits")
 UI.Open("Credits");task.wait(.2)
 assert(credits.Enabled and not Input.IsCaptured(),"credits did not block flight input")
 local label=credits:FindFirstChild("Authors",true)
 assert(label and label.Text:find("iedalton")and label.Text:find("by/4.0")and label.Text:find("b3fe00d6"),"required credit missing")
 report.credits=true
 UI.Open(nil);task.wait(.2)
 local ship=Flight.GetVisualShip();assert(ship and ship.PrimaryPart)
 local at=ship.PrimaryPart.Position
 Input.SetStudioOverride({translation=Vector3.new(0,1,0),rotation=Vector3.zero})
 task.wait(.3)
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
 task.wait(.3)
 report.flightDistance=(Flight.GetVisualShip().PrimaryPart.Position-at).Magnitude
 assert(report.flightDistance>3,"flight stalled")
 local frames=0;local elapsed=0;local maxDt=0
 local connection=game:GetService("RunService").RenderStepped:Connect(function(dt)frames+=1;elapsed+=dt;maxDt=math.max(maxDt,dt)end)
 task.wait(3);connection:Disconnect()
 report.soloFrameRate=frames/math.max(.001,elapsed);report.maxFrameSeconds=maxDt
 report.damage=require(game.ReplicatedStorage.Shared.Config.CombatConfig).PrimaryDamage
 assert(report.damage==35,"laser damage changed")
end,debug.traceback)
Input.SetStudioOverride(nil)
script:SetAttribute("Result",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=report}))
print("[Reactor acceptance]",ok,err or "passed")
