--!strict
local RS=game:GetService("ReplicatedStorage")
local Players=game:GetService("Players")
local Run=game:GetService("RunService")
local player=Players.LocalPlayer
local Flight=require(player.PlayerScripts.Controllers.FlightController)
local UI=require(player.PlayerScripts.Controllers.UIState)
local Input=require(player.PlayerScripts.Controllers.InputController)
UI.Open(nil)
Input.SetStudioOverride({translation=Vector3.zero,rotation=Vector3.zero})
local fire=RS.Remotes:WaitForChild("FirePrimary") :: RemoteEvent
local report=RS:WaitForChild("HeatFixReport") :: RemoteEvent
local lastHeld=false
local elapsed=0
Run.Heartbeat:Connect(function(dt)
 local held=workspace:GetAttribute("HeatFixHeld")==true
 local ship=Flight.GetVisualShip()
 local root=if ship then ship.PrimaryPart else nil
 elapsed+=dt
 if held and root and (not lastHeld or elapsed>=0.05) then
  fire:FireServer(root.CFrame.LookVector); elapsed=0
 elseif lastHeld and not held then fire:FireServer() end
 lastHeld=held
end)
local deadline=os.clock()+90
repeat task.wait(0.1) until (Flight.GetVisualShip() and Flight.GetVisualShip().PrimaryPart and player.PlayerGui:FindFirstChild("FlightHUD") and workspace.CurrentCamera.ViewportSize.X>100 and (workspace.CurrentCamera.CFrame.Position-Flight.GetVisualShip().PrimaryPart.Position).Magnitude<20) or os.clock()>deadline
task.wait(1)
local ship=Flight.GetVisualShip()
assert(ship and ship.PrimaryPart,"ship not ready")
local camera=workspace.CurrentCamera :: Camera
local gui=player.PlayerGui.FlightHUD
local heat=gui:FindFirstChild("Weapon",true) :: Frame
local reticle=gui:FindFirstChild("Crosshair",true) :: TextLabel
local rayParams=RaycastParams.new()
rayParams.FilterType=Enum.RaycastFilterType.Include
rayParams.FilterDescendantsInstances={ship}
local hit=workspace:Raycast(camera.CFrame.Position,camera.CFrame.LookVector*25,rayParams)
local root=ship.PrimaryPart
local localCamera=root.CFrame:PointToObjectSpace(camera.CFrame.Position)
local center=reticle.AbsolutePosition+reticle.AbsoluteSize/2
local rootPoint=camera:WorldToViewportPoint(root.Position)
report:FireServer({centerClear=hit==nil,weaponAtSide=heat.AbsolutePosition.X+heat.AbsoluteSize.X<center.X-50,
 cameraLocal={localCamera.X,localCamera.Y,localCamera.Z},viewport={camera.ViewportSize.X,camera.ViewportSize.Y},
 rootScreen={rootPoint.X,rootPoint.Y},reticle={center.X,center.Y},
 weaponRect={heat.AbsolutePosition.X,heat.AbsolutePosition.Y,heat.AbsoluteSize.X,heat.AbsoluteSize.Y}})
