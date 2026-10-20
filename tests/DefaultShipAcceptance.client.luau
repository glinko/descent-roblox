--!strict
local P=game.Players.LocalPlayer
local Flight=require(P.PlayerScripts.Controllers.FlightController)
local Input=require(P.PlayerScripts.Controllers.InputController)
local UI=require(P.PlayerScripts.Controllers.UIState)
UI.Open(nil)
local out={}
local ok,err=xpcall(function()
 task.wait(1)
 local ship=Flight.GetVisualShip();assert(ship and ship.PrimaryPart)
 local art=ship.Visual:FindFirstChild("DefaultSpaceship")
 assert(art and art:IsA("MeshPart"),"Default ship missing")
 assert(not ship.Visual:FindFirstChild("PilotSpeeder"),"Old default visible")
 assert(art.MeshContent.SourceType==Enum.ContentSourceType.Opaque and art.TextureContent.SourceType==Enum.ContentSourceType.Opaque,"Mesh/atlas did not replicate")
 assert(art:GetAttribute("TriangleCount")==1733 and art:GetAttribute("License")=="CC-BY-4.0")
 assert(art.Size.Magnitude/2<=2.851 and not art.CanCollide and not art.CanQuery)
 assert(ship.CollisionHull.Size==Vector3.new(6,6,6),"Collision hull changed")
 assert((ship.PrimaryPart.PrimaryMuzzle.Position-Vector3.new(0,0,-2.4)).Magnitude<.001,"Muzzle moved")
 local credits=P.PlayerGui.AssetCredits:FindFirstChild("Authors",true)
 assert(credits and credits.Text:find("Darren McNerney") and credits.Text:find("70e786969e70447c"),"Ship credit missing")
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
 local start=ship.PrimaryPart.Position
 Input.SetStudioOverride({translation=Vector3.new(.6,0,0),rotation=Vector3.zero})
 task.wait(.4)
 Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
 task.wait(.4)
 out.flightDistance=(Flight.GetVisualShip().PrimaryPart.Position-start).Magnitude
 assert(out.flightDistance>4,"Flight stalled")
 local frames=0;local seconds=0;local maxDt=0
 local connection=game:GetService("RunService").RenderStepped:Connect(function(dt)frames+=1;seconds+=dt;maxDt=math.max(maxDt,dt)end)
 task.wait(3);connection:Disconnect()
 out.soloFrameRate=frames/seconds;out.maxFrameSeconds=maxDt
 out.visualRadius=art.Size.Magnitude/2;out.triangles=1733;out.atlasReplicated=true;out.credits=true
 out.damage=require(game.ReplicatedStorage.Shared.Config.CombatConfig).PrimaryDamage
 assert(out.damage==35)
 Input.SetStudioOverride(nil)
 local life=P:GetAttribute("ShipLife")
 game.ReplicatedStorage.Remotes.SandboxRespawn:FireServer()
 local deadline=os.clock()+8
 repeat task.wait(.1) until P:GetAttribute("ShipLife")~=life and Flight.GetVisualShip() and Flight.GetVisualShip().Visual:FindFirstChild("DefaultSpaceship") or os.clock()>deadline
 assert(P:GetAttribute("ShipLife")~=life,"Respawn failed")
 local replacement=Flight.GetVisualShip().Visual.DefaultSpaceship
 assert(replacement.MeshContent==art.MeshContent and replacement.TextureContent==art.TextureContent,"Respawn content changed")
 out.respawnVisual=true
end,debug.traceback)
Input.SetStudioOverride(nil)
script:SetAttribute("Result",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=out}))
print("[Default ship acceptance]",ok,err or "passed")
