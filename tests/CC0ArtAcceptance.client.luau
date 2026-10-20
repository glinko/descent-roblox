--!strict
local P=game.Players.LocalPlayer
local Flight=require(P.PlayerScripts.Controllers.FlightController)
local Input=require(P.PlayerScripts.Controllers.InputController)
require(P.PlayerScripts.Controllers.UIState).Open(nil)
local out={}
local ok,err=xpcall(function()
 local start=os.clock()
 repeat task.wait(.1) until Flight.GetVisualShip() and workspace.CurrentCamera.ViewportSize.X>100 or os.clock()-start>15
 local ship=Flight.GetVisualShip();assert(ship and ship.PrimaryPart,"visual ship missing")
 local art=ship.Visual:FindFirstChild("DefaultSpaceship")
 assert(art and art:IsA("MeshPart") and art.Size.Magnitude/2<3,"new ship hull mismatch")
 assert(art.MeshContent.SourceType==Enum.ContentSourceType.Opaque,"mesh did not replicate")
 local camera=workspace.CurrentCamera;local params=RaycastParams.new()
 params.FilterType=Enum.RaycastFilterType.Include;params.FilterDescendantsInstances={ship}
 assert(not workspace:Raycast(camera.CFrame.Position,camera.CFrame.LookVector*25,params),"center obstructed")
 local original=ship.PrimaryPart.Position
 Input.SetStudioOverride({translation=Vector3.new(.4,0,0),rotation=Vector3.zero})
 task.wait(1)
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
 task.wait(.3)
 local moved=(Flight.GetVisualShip().PrimaryPart.Position-original).Magnitude
 assert(moved>8,"flight stopped after visual replacement")
 out.flightDistance=moved;out.shipRadius=art.Size.Magnitude/2;out.centerClear=true
 local artFolder=workspace.Arena.PvPArena.LicensedArt
 local count=0;for _,part in artFolder:GetChildren()do assert(not part.CanCollide and not part.CanQuery,"art affects gameplay");count+=1 end
 assert(count==74,"decor did not replicate")
 out.decorCount=count;out.damage=require(game.ReplicatedStorage.Shared.Config.CombatConfig).PrimaryDamage
 local frames=0;local seconds=0;local maxDt=0
 local connection=game:GetService("RunService").RenderStepped:Connect(function(dt)frames+=1;seconds+=dt;maxDt=math.max(maxDt,dt)end)
 task.wait(3);connection:Disconnect()
 out.soloFrameRate=frames/math.max(.001,seconds);out.maxFrameSeconds=maxDt
 local life=P:GetAttribute("ShipLife")
 game.ReplicatedStorage.Remotes.SandboxRespawn:FireServer()
 start=os.clock()
 repeat task.wait(.05)until P:GetAttribute("ShipLife")~=life or os.clock()-start>5
 assert(P:GetAttribute("ShipLife")~=life,"respawn failed")
 task.wait(.5)
 assert(Flight.GetVisualShip().Visual:FindFirstChild("DefaultSpaceship"),"respawn reverted to placeholder")
 out.respawnVisual=true
 Input.SetStudioOverride(nil)
end,debug.traceback)
Input.SetStudioOverride(nil)
script:SetAttribute("Result",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=out}))
print("[CC0 art acceptance]",ok,err or "passed")
