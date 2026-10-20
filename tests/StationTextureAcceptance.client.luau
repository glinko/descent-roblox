--!strict
local player = game.Players.LocalPlayer
local Input = require(player.PlayerScripts.Controllers.InputController)
local UI = require(player.PlayerScripts.Controllers.UIState)
local Flight = require(player.PlayerScripts.Controllers.FlightController)
local report = {}
local ok, err = xpcall(function()
 UI.Open(nil)
 Input.SetStudioOverride({translation=Vector3.zero, rotation=Vector3.zero})
 task.wait(1)
 local walls=workspace.Arena.PvPArena.HullWalls
 local count=0;local variants={light=0,dark=0};local contents={}
 assert(#walls:GetChildren()==845)
 for _,wall in walls:GetChildren() do
  assert(wall:IsA("BasePart") and wall.CanCollide, "Hull changed")
  local own=0
  for _,child in wall:GetChildren() do
   if child:IsA("Texture") and child:GetAttribute("BuilderId")=="StationWallTextures.v1" then
    own+=1;count+=1
    assert(child.ColorMapContent.SourceType==Enum.ContentSourceType.Opaque,"Image did not replicate")
    assert(child.StudsPerTileU==32 and child.StudsPerTileV==32 and child.Transparency==0)
    local key=child:GetAttribute("Variant")
    variants[key]+=1
    if contents[key]then assert(contents[key]==child.ColorMapContent,"Content not shared")else contents[key]=child.ColorMapContent end
   end
  end
  assert(own==1,"Expected one textured interior face per panel")
 end
 assert(count==845 and variants.light>0 and variants.dark>0)
 assert((workspace.Arena.PvPArena.Landmarks.MeltdownExit.EscapeTrigger.Position-Vector3.new(512,96,488)).Magnitude<.01)
 assert(require(game.ReplicatedStorage.Shared.Config.CombatConfig).PrimaryDamage==35)
 local ship=Flight.GetVisualShip();assert(ship and ship.PrimaryPart)
 local at=ship.PrimaryPart.Position
 Input.SetStudioOverride({translation=Vector3.new(1,0,0),rotation=Vector3.zero})
 task.wait(.25)
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
 task.wait(.3)
 report.flightDistance=(Flight.GetVisualShip().PrimaryPart.Position-at).Magnitude
 assert(report.flightDistance>2,"Flight stalled")
 local frames=0;local seconds=0;local maxDt=0
 local connection=game:GetService("RunService").RenderStepped:Connect(function(dt)frames+=1;seconds+=dt;maxDt=math.max(maxDt,dt)end)
 task.wait(3);connection:Disconnect()
 report.soloFrameRate=frames/seconds;report.maxFrameSeconds=maxDt
 report.faces=count;report.variants=variants;report.sharedImages=2;report.tileStuds=32;report.damage=35;report.exitPreserved=true
end,debug.traceback)
Input.SetStudioOverride(nil)
script:SetAttribute("Result",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=report}))
print("[Station texture acceptance]",ok,err or "passed")
