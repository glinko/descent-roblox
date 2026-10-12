--!strict
-- Installed only into the running local Client DataModel by Studio MCP.
-- Never synchronized into StarterPlayer or saved into the place.
local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local HttpService = game:GetService("HttpService")
local player = Players.LocalPlayer
local Controllers = player.PlayerScripts:WaitForChild("Controllers")
local Flight = require(Controllers.FlightController)
local Input = require(Controllers.InputController)
local Config = require(game.ReplicatedStorage.Shared.Config.FlightConfig)
local Math = require(game.ReplicatedStorage.Shared.Math.FlightMath)
assert(RunService:IsStudio(), "Acceptance fixture is Studio-only")

local results = Instance.new("Folder")
results.Name = "M1AcceptanceResults"
results.Parent = script
results:SetAttribute("Status", "running")
local records = Instance.new("StringValue")
records.Name = "Records"
records.Value = "[]"
records.Parent = results
local log: {{[string]: any}} = {}
local function record(name: string, data: {[string]: any})
	data.name = name
	table.insert(log, data)
	records.Value = HttpService:JSONEncode(log)
	results:SetAttribute("LastCheck", name)
end
local function waitSeconds(seconds: number)
	local elapsed = 0
	while elapsed < seconds do elapsed += RunService.Heartbeat:Wait() end
end
local function getShip(): Model
	local ship = Flight.GetShip()
	assert(ship and ship.PrimaryPart and ship.Parent, "Ship not attached in actual client runtime")
	return ship
end
local function override(translation: Vector3, rotation: Vector3)
	Input.SetStudioOverride({translation = translation, rotation = rotation})
end
local start = CFrame.lookAt(Vector3.new(0,160,0), Vector3.new(1,160,0))
local function fixture(orientation: CFrame): (Model, BasePart)
	override(Vector3.zero, Vector3.zero)
	local ship = getShip()
	ship:PivotTo(CFrame.new(start.Position) * orientation.Rotation)
	local root = ship.PrimaryPart :: BasePart
	root.AssemblyLinearVelocity = Vector3.zero
	root.AssemblyAngularVelocity = Vector3.zero
	Flight.Attach(ship)
	waitSeconds(0.12)
	return ship, root
end

local function axes()
	local orientations = {start, start * CFrame.Angles(0.45, 0.7, 1.15), start * CFrame.Angles(0,0,math.pi)}
	local vectors = {Vector3.new(0,0,-1), Vector3.new(0,0,1), Vector3.xAxis, -Vector3.xAxis, Vector3.yAxis, -Vector3.yAxis}
	for orientationIndex, orientation in orientations do
		for axisIndex, axis in vectors do
			local _, root = fixture(orientation)
			local initial = root.Position
			local expected = root.CFrame:VectorToWorldSpace(axis)
			override(axis, Vector3.zero)
			waitSeconds(0.4)
			local delta = root.Position - initial
			local speed = root.AssemblyLinearVelocity.Magnitude
			override(Vector3.zero, Vector3.zero)
			waitSeconds(0.6)
			local drift = (delta - expected * delta:Dot(expected)).Magnitude
			assert(delta:Dot(expected)>5, "Translation axis did not move")
			assert(drift<1, "Translation has unexpected cross-axis drift")
			assert(speed<=Config.MaxSpeed+1, "Linear speed cap exceeded")
			assert(root.AssemblyLinearVelocity.Magnitude<0.5, "Idle braking failed")
			record("translation", {orientation=orientationIndex,axis=axisIndex,distance=delta:Dot(expected),crossDrift=drift,speed=speed,stoppedSpeed=root.AssemblyLinearVelocity.Magnitude})
		end
	end
	for orientationIndex, orientation in orientations do
		for axisIndex, axis in {Vector3.xAxis, Vector3.yAxis, Vector3.zAxis} do
			local _, root = fixture(orientation)
			local initial = root.CFrame.Rotation
			override(Vector3.zero, axis * 1.6)
			waitSeconds(0.8)
			local relative = initial:ToObjectSpace(root.CFrame.Rotation)
			local actualAxis, angle = relative:ToAxisAngle()
			assert(angle>0.65 and actualAxis:Dot(axis)>0.96, "Rotation axis/sign incorrect")
			local camera = workspace.CurrentCamera :: Camera
			assert(camera.CameraType==Enum.CameraType.Scriptable, "Camera is not scriptable")
			assert(camera.CFrame.UpVector:Dot(root.CFrame.UpVector)>0.8, "Camera ignores ship roll")
			override(Vector3.zero, Vector3.zero)
			waitSeconds(0.5)
			assert(root.AssemblyAngularVelocity.Magnitude<0.1, "Angular braking failed")
			record("rotation", {orientation=orientationIndex,axis=axisIndex,angle=angle,axisDot=actualAxis:Dot(axis),stoppedAngularSpeed=root.AssemblyAngularVelocity.Magnitude})
		end
	end
	local _, root = fixture(start)
	override(Vector3.new(1,1,-1), Vector3.zero)
	waitSeconds(0.4)
	assert(root.AssemblyLinearVelocity.Magnitude<Config.MaxSpeed+1, "Diagonal input speed exploit")
	record("diagonalSpeed", {speed=root.AssemblyLinearVelocity.Magnitude})
	override(Vector3.zero,Vector3.zero)
end

local function route()
	fixture(start)
	local origin=Vector3.new(0,160,0)
	local forward={Vector3.new(160,160,0),Vector3.new(160,240,0),Vector3.new(0,240,0),origin}
	local reverse={Vector3.new(0,240,0),Vector3.new(160,240,0),Vector3.new(160,160,0),origin}
	for routeIndex, points in {forward,reverse} do
		for waypointIndex, target in points do
			local root=getShip().PrimaryPart :: BasePart
			local time=0
			local maxSpeed=0
			local reached=false
			while time<12 do
				local delta=target-root.Position
				if delta.Magnitude<1.4 and root.AssemblyLinearVelocity.Magnitude<5 then reached=true; break end
				local desired=Math.ClampMagnitude(delta*2.5,Config.MaxSpeed*0.85)
				local direction=if delta.Magnitude>3 then delta.Unit else root.CFrame.LookVector
				local up=if math.abs(direction:Dot(Vector3.yAxis))>0.9 then Vector3.zAxis else Vector3.yAxis
				local targetRotation=CFrame.lookAt(root.Position,root.Position+direction,up).Rotation
				local axis,angle=root.CFrame.Rotation:ToObjectSpace(targetRotation):ToAxisAngle()
				override(root.CFrame:VectorToObjectSpace(desired)/Config.MaxSpeed,Math.ClampMagnitude(axis*angle*3,1.6))
				local dt=RunService.Heartbeat:Wait()
				time+=dt
				maxSpeed=math.max(maxSpeed,root.AssemblyLinearVelocity.Magnitude)
			end
			assert(reached, "Route waypoint blocked "..routeIndex..":"..waypointIndex)
			record("route", {direction=routeIndex,waypoint=waypointIndex,error=(target-root.Position).Magnitude,seconds=time,maxSpeed=maxSpeed})
			override(Vector3.zero,Vector3.zero)
			waitSeconds(0.4)
		end
	end
end

local function collisions()
	for _, thrust in {0.3,1} do
		local _,root=fixture(start)
		-- Local right (+Z in the initial spawn orientation) hits the room wall at Z=40.
		override(Vector3.xAxis*thrust,Vector3.zero)
		waitSeconds(if thrust<1 then 3.5 else 1.8)
		assert(root.Position.Z<37.3 and root.Position.Z>34, "Hull tunneled through or did not reach wall")
		local contact=root.Position
		override(-Vector3.xAxis,Vector3.zero)
		waitSeconds(0.55)
		assert(root.Position.Z<contact.Z-7, "Ship cannot recover from wall")
		record("wallRecovery", {thrust=thrust,contactZ=contact.Z,recoveredZ=root.Position.Z,angularSpeed=root.AssemblyAngularVelocity.Magnitude})
	end
	local ceilingShip,root=fixture(start)
	ceilingShip:PivotTo(CFrame.new(20,160,20)*start.Rotation) -- away from the shaft opening
	override(Vector3.yAxis,Vector3.zero)
	waitSeconds(1.3)
	assert(root.Position.Y<181.3,"Hull passed through roof")
	override(-Vector3.yAxis,Vector3.zero)
	waitSeconds(0.5)
	assert(root.Position.Y<174,"Roof contact traps ship")
	record("roofRecovery",{y=root.Position.Y})
	override(Vector3.zero,Vector3.zero)
end

local function respawn()
	override(Vector3.zero,Vector3.zero)
	local previous=getShip()
	game.ReplicatedStorage.Remotes.SandboxRespawn:FireServer()
	local time=0
	while Flight.GetShip()==previous and time<5 do time+=RunService.Heartbeat:Wait() end
	local nextShip=getShip()
	assert(nextShip~=previous,"Respawn did not replace ship")
	assert(((nextShip.PrimaryPart :: BasePart).Position-start.Position).Magnitude<1,"Unsafe respawn position")
	assert(workspace.CurrentCamera.CameraType==Enum.CameraType.Scriptable,"Camera lost after respawn")
	assert(#workspace.Ships:GetChildren()==1,"Respawn leaked ships")
	local _,root=fixture(start)
	override(Vector3.new(0,0,-1),Vector3.zero)
	waitSeconds(0.4)
	assert(root.Position.X>5,"New ship cannot fly")
	override(Vector3.zero,Vector3.zero)
	record("respawn",{seconds=time,ships=#workspace.Ships:GetChildren(),newShipMoves=root.Position.X})
end

local function fullTurns()
	for axisIndex, axis in {Vector3.xAxis,Vector3.yAxis,Vector3.zAxis} do
		local _,root=fixture(start)
		waitSeconds(0.3)
		local previous=root.CFrame.Rotation
		local total=0
		local time=0
		local minimumCameraDot=1
		override(Vector3.zero,axis*1.6)
		while time<4.7 do
			local dt=RunService.Heartbeat:Wait()
			local _,step=previous:ToObjectSpace(root.CFrame.Rotation):ToAxisAngle()
			total+=step
			previous=root.CFrame.Rotation
			time+=dt
			minimumCameraDot=math.min(minimumCameraDot,(workspace.CurrentCamera :: Camera).CFrame.UpVector:Dot(root.CFrame.UpVector))
		end
		assert(total>math.pi*2,"Full rotation did not complete")
		assert(minimumCameraDot>0.85,"Camera flipped during full rotation")
		override(Vector3.zero,Vector3.zero)
		waitSeconds(0.6)
		record("fullTurn",{axis=axisIndex,radians=total,minCameraUpDot=minimumCameraDot,stoppedAngularSpeed=root.AssemblyAngularVelocity.Magnitude})
	end
end

task.spawn(function()
	local ok,err=pcall(function()
		local mode=script:GetAttribute("Suite")
		if mode=="axes" then axes()
		elseif mode=="route" then route()
		elseif mode=="collisions" then collisions()
		elseif mode=="respawn" then respawn()
		elseif mode=="fullTurns" then fullTurns()
		else error("Unknown Suite") end
	end)
	Input.SetStudioOverride(nil)
	results:SetAttribute("Status",if ok then "passed" else "failed")
	results:SetAttribute("Error",if ok then "" else tostring(err))
	print("[M1 acceptance] "..tostring(script:GetAttribute("Suite"))..": "..(if ok then "passed" else tostring(err)))
end)
