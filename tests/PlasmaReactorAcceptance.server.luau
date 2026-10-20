--!strict
local rs=game:GetService("ReplicatedStorage")
local remote=Instance.new("RemoteEvent");remote.Name="PlasmaReactorTest";remote.Parent=rs
remote.OnServerEvent:Connect(function(player,kind)
 local ship=workspace.Ships:FindFirstChild("Ship_"..player.UserId);if not ship or not ship.PrimaryPart then return end
 local frame=if kind=="Collision"then CFrame.lookAt(Vector3.new(496,96,520.5),Vector3.new(530,96,520.5))
  elseif kind=="Exit"then CFrame.lookAt(Vector3.new(512,96,504),Vector3.new(512,96,480))else nil
 if not frame then return end
 ship:PivotTo(frame);ship.PrimaryPart.AssemblyLinearVelocity=Vector3.zero;ship.PrimaryPart.AssemblyAngularVelocity=Vector3.zero
 remote:SetAttribute("Ready",kind)
end)
