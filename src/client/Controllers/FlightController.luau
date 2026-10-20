--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Workspace = game:GetService("Workspace")

local FlightConfig = require(ReplicatedStorage.Shared.Config.FlightConfig)
local NetworkConfig = require(ReplicatedStorage.Shared.Config.MultiplayerConfig)
local FlightMath = require(ReplicatedStorage.Shared.Math.FlightMath)
local InputController = require(script.Parent.InputController)

type HistoryEntry = {
	timestamp: number,
	dt: number,
	translation: Vector3,
	rotation: Vector3,
}

local FlightController = {}
local current: Model? = nil
local visualShip: Model? = nil
local visualParts: {[BasePart]: CFrame} = {}
local originalRemovingConnection: RBXScriptConnection? = nil
local shipDestroyingConnection: RBXScriptConnection? = nil
local remote: UnreliableRemoteEvent? = nil
local stateRemote: UnreliableRemoteEvent? = nil
local sendSequence = 0
local sendElapsed = 0
local sampledElapsed = 0
local sampledRotation = Vector3.zero
local latestTranslation = Vector3.zero
local predictedCFrame: CFrame? = nil
local predictedVelocity = Vector3.zero
local predictedFilteredMouse = Vector3.zero
local predictedAngular = Vector3.zero
local renderCorrection = CFrame.identity
local renderedCFrame: CFrame? = nil
local lastSnapshotTime = -math.huge
local lastSnapshotReceiveClock = 0
local lastSnapshotSequence = -1
local predictionStale = false
local predictionHistory: {HistoryEntry} = {}
local predictionRaycastParams = RaycastParams.new()
predictionRaycastParams.FilterType = Enum.RaycastFilterType.Exclude
predictionRaycastParams.RespectCanCollide = true
local started = false

local ZERO = Vector3.zero

function FlightController.GetShip(): Model?
	return current
end

function FlightController.GetAuthoritativeShip(): Model?
	return current
end

function FlightController.GetVisualShip(): Model?
	return if visualShip and visualShip.Parent then visualShip else current
end

function FlightController.GetPredictedVelocity(): Vector3
	return predictedVelocity
end

local function clearVisualShip()
	if originalRemovingConnection then
		originalRemovingConnection:Disconnect()
		originalRemovingConnection = nil
	end
	if shipDestroyingConnection then
		shipDestroyingConnection:Disconnect()
		shipDestroyingConnection = nil
	end
	local ship = current
	if ship then
		for _, descendant in ship:GetDescendants() do
			if descendant:IsA("BasePart") then
				descendant.LocalTransparencyModifier = 0
			end
		end
	end
	if visualShip then
		visualShip:Destroy()
		visualShip = nil
	end
	table.clear(visualParts)
end

local function createVisualShip(ship: Model, root: BasePart)
	local ok, result = pcall(function()
		return ship:Clone()
	end)
	if not ok or not result or not result:IsA("Model") then return end
	local clone = result
	local cloneRoot = clone.PrimaryPart
	if not cloneRoot then
		clone:Destroy()
		return
	end
	clone.Name = ship.Name .. "_LocalPrediction"
	for _, descendant in clone:GetDescendants() do
		if descendant:IsA("Constraint") or descendant:IsA("LuaSourceContainer") then
			descendant:Destroy()
		elseif descendant:IsA("BasePart") then
			descendant.Anchored = true
			descendant.CanCollide = false
			descendant.CanTouch = false
			descendant.CanQuery = false
			descendant.Massless = true
			visualParts[descendant] = root.CFrame:ToObjectSpace(descendant.CFrame)
		end
	end
	clone.Parent = Workspace
	visualShip = clone
	for _, descendant in ship:GetDescendants() do
		if descendant:IsA("BasePart") then
			descendant.LocalTransparencyModifier = 1
		end
	end
	originalRemovingConnection = ship.DescendantRemoving:Connect(function(descendant)
		if descendant.Name == "SpawnShield" and visualShip then
			local proxyShield = visualShip:FindFirstChild("SpawnShield")
			if proxyShield then proxyShield:Destroy() end
		end
	end)
	predictionRaycastParams.FilterDescendantsInstances = {ship, clone}
end

function FlightController.Attach(ship: Model)
	clearVisualShip()
	current = ship
	sendElapsed = 0
	sampledElapsed = 0
	sampledRotation = ZERO
	latestTranslation = ZERO
	local root = ship.PrimaryPart
	if not root then
		predictedCFrame = nil
		return
	end
	predictedCFrame = root.CFrame
	predictedVelocity = root.AssemblyLinearVelocity
	predictedFilteredMouse = ZERO
	predictedAngular = ZERO
	renderCorrection = CFrame.identity
	renderedCFrame = root.CFrame
	lastSnapshotTime = -math.huge
	lastSnapshotReceiveClock = os.clock()
	lastSnapshotSequence = -1
	predictionStale = false
	table.clear(predictionHistory)
	createVisualShip(ship, root)
	local clone = visualShip
	predictionRaycastParams.FilterDescendantsInstances = if clone then {ship, clone} else {ship}
	shipDestroyingConnection = ship.Destroying:Connect(function()
		if current == ship then
			clearVisualShip()
			current = nil
			predictedCFrame = nil
			renderedCFrame = nil
		end
	end)
end

local function simulatePrediction(dt: number, translation: Vector3, rotationInput: Vector3)
	local frame = predictedCFrame
	if not frame then return end
	local safeDt = math.min(dt, 0.1)
	local desired = frame:VectorToWorldSpace(translation * FlightConfig.MaxSpeed)
	local idle = translation.Magnitude < 0.01
	local response = if idle then FlightConfig.IdleDamping else FlightConfig.VelocityResponse
	local acceleration = (desired - predictedVelocity) * response
	local braking = idle or desired:Dot(predictedVelocity) < 0 or predictedVelocity.Magnitude > FlightConfig.MaxSpeed
	acceleration = FlightMath.ClampMagnitude(acceleration,
		if braking then FlightConfig.BrakeAcceleration else FlightConfig.Acceleration)

	predictedVelocity += acceleration * safeDt
	local travel = predictedVelocity * safeDt
	local position = frame.Position + travel
	if travel.Magnitude > 0.001 then
		local hit = Workspace:Spherecast(frame.Position,
			FlightConfig.HullRadius - FlightConfig.CollisionSkin, travel, predictionRaycastParams)
		if hit and hit.Distance <= travel.Magnitude then
			local advance = math.max(0, hit.Distance - FlightConfig.CollisionSkin)
			position = frame.Position + travel.Unit * advance
			local inward = predictedVelocity:Dot(hit.Normal)
			if inward < 0 then predictedVelocity -= hit.Normal * inward end
			local slide = predictedVelocity * safeDt * (1 - advance / travel.Magnitude)
			if slide.Magnitude > 0.001 then
				local slideHit = Workspace:Spherecast(position, FlightConfig.HullRadius - FlightConfig.CollisionSkin, slide, predictionRaycastParams)
				position += if slideHit then slide.Unit * math.max(0, slideHit.Distance - FlightConfig.CollisionSkin) else slide
			end
		end
	end

	local mouseTarget = Vector3.new(rotationInput.X, rotationInput.Y, 0)
	predictedFilteredMouse = predictedFilteredMouse:Lerp(mouseTarget,
		1 - math.exp(-FlightConfig.MouseResponse * safeDt))
	local targetAngular = FlightMath.ClampMagnitude(
		Vector3.new(predictedFilteredMouse.X, predictedFilteredMouse.Y, rotationInput.Z),
		FlightConfig.MaxAngularSpeed)
	predictedAngular = FlightMath.Approach(predictedAngular, targetAngular,
		FlightConfig.AngularAcceleration * safeDt)
	local worldAngular = frame:VectorToWorldSpace(predictedAngular)
	local orientation = frame.Rotation
	if worldAngular.Magnitude > 1e-6 then
		orientation = CFrame.fromAxisAngle(worldAngular.Unit, worldAngular.Magnitude * safeDt) * orientation
	end
	predictedCFrame = CFrame.new(position) * orientation
end

local function updateVisualShip(dt: number)
	local frame = predictedCFrame
	local clone = visualShip
	if not frame or not clone or not clone.Parent then return end
	renderCorrection = renderCorrection:Lerp(CFrame.identity,
		1 - math.exp(-FlightConfig.PredictionCorrectionResponse * math.min(dt, 0.1)))
	local displayFrame = renderCorrection * frame
	renderedCFrame = displayFrame
	for part, offset in visualParts do
		if part.Parent then part.CFrame = displayFrame * offset end
	end
end

local function onServerState(sequence: any, serverTime: any, serverCFrame: any, serverVelocity: any,
	filteredMouse: any, angular: any)
	if not current or not visualShip or not predictedCFrame then return end
	if typeof(sequence) ~= "number" or sequence < lastSnapshotSequence
		or typeof(serverTime) ~= "number" or serverTime <= lastSnapshotTime
		or typeof(serverCFrame) ~= "CFrame" or typeof(serverVelocity) ~= "Vector3"
		or typeof(filteredMouse) ~= "Vector3" or typeof(angular) ~= "Vector3"
		or not FlightMath.IsFinite(serverCFrame.Position) or not FlightMath.IsFinite(serverVelocity)
		or not FlightMath.IsFinite(filteredMouse) or not FlightMath.IsFinite(angular) then
		return
	end

	local oldRendered = renderedCFrame or predictedCFrame
	predictedCFrame = serverCFrame
	predictedVelocity = serverVelocity
	predictedFilteredMouse = filteredMouse
	predictedAngular = angular
	local retained: {HistoryEntry} = {}
	for _, entry in predictionHistory do
		local entryStart = entry.timestamp - entry.dt
		local replayStart = math.max(entryStart, serverTime)
		local replayDt = entry.timestamp - replayStart
		if replayDt > 1e-5 then
			simulatePrediction(replayDt, entry.translation, entry.rotation)
			table.insert(retained, entry)
		end
	end
	predictionHistory = retained
	renderCorrection = oldRendered * (predictedCFrame :: CFrame):Inverse()
	lastSnapshotTime = serverTime
	lastSnapshotReceiveClock = os.clock()
	lastSnapshotSequence = sequence
	predictionStale = false
end

function FlightController.Start()
	assert(not started, "FlightController already started")
	started = true
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	remote = remotes:WaitForChild("ShipInput") :: UnreliableRemoteEvent
	stateRemote = remotes:WaitForChild("ShipState") :: UnreliableRemoteEvent
	stateRemote.OnClientEvent:Connect(onServerState)
	RunService.PreSimulation:Connect(function(dt)
		local safeDt = math.min(dt, 0.1)
		local frame = InputController.Read(dt)
		local ship = current
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		if not root or Players.LocalPlayer:GetAttribute("Alive") ~= true then
			sendElapsed = 0
			sampledElapsed = 0
			sampledRotation = ZERO
			latestTranslation = ZERO
			return
		end

		latestTranslation = FlightMath.ClampMagnitude(frame.translation, 1)
		local rotationLimit = FlightConfig.MaxAngularSpeed * NetworkConfig.MaxRotationInputMultiplier
		local sampledFrameRotation = FlightMath.ClampMagnitude(frame.rotation, rotationLimit)
		sampledRotation += sampledFrameRotation * safeDt
		sampledElapsed += safeDt
		sendElapsed += safeDt

		local now = Workspace:GetServerTimeNow()
		if not predictionStale and os.clock() - lastSnapshotReceiveClock > NetworkConfig.StateStaleAfter then
			predictedCFrame = root.CFrame
			predictedVelocity = root.AssemblyLinearVelocity
			predictedFilteredMouse = ZERO
			predictedAngular = ZERO
			renderCorrection = CFrame.identity
			table.clear(predictionHistory)
			predictionStale = true
		end
		simulatePrediction(safeDt, latestTranslation, sampledFrameRotation)
		table.insert(predictionHistory, {
			timestamp = now + safeDt,
			dt = safeDt,
			translation = latestTranslation,
			rotation = sampledFrameRotation,
		})
		if #predictionHistory > 240 then table.remove(predictionHistory, 1) end

		if sendElapsed >= 1 / NetworkConfig.InputSendRate then
			local flightInput = remote
			if flightInput then
				sendSequence += 1
				local rotation = if sampledElapsed > 0 then sampledRotation / sampledElapsed else ZERO
				flightInput:FireServer(sendSequence, latestTranslation, rotation)
			end
			sendElapsed = 0
			sampledElapsed = 0
			sampledRotation = ZERO
		end
		updateVisualShip(safeDt)
	end)
end

return FlightController
