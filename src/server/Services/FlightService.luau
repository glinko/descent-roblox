--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Workspace = game:GetService("Workspace")

local FlightConfig = require(ReplicatedStorage.Shared.Config.FlightConfig)
local NetworkConfig = require(ReplicatedStorage.Shared.Config.MultiplayerConfig)
local FlightMath = require(ReplicatedStorage.Shared.Math.FlightMath)
local ShipService = require(script.Parent.ShipService)

type InputState = {
	sequence: number,
	tokens: number,
	refillAt: number,
	translation: Vector3,
	rotation: Vector3,
	lastReceivedAt: number,
	ship: Model?,
	filteredMouse: Vector3,
	angular: Vector3,
	collisionParams: RaycastParams,
	accepted: number,
	rejected: number,
}

local FlightService = {}
local inputs: {[Player]: InputState} = {}
local started = false
local diagnosticsElapsed = 0

local ZERO = Vector3.zero

local function getRemote(): UnreliableRemoteEvent
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local existing = remotes:FindFirstChild("ShipInput")
	if existing then
		assert(existing:IsA("UnreliableRemoteEvent"), "ShipInput must be an UnreliableRemoteEvent")
		return existing
	end
	local remote = Instance.new("UnreliableRemoteEvent")
	remote.Name = "ShipInput"
	remote.Parent = remotes
	return remote
end

local function getStateRemote(): UnreliableRemoteEvent
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local existing = remotes:FindFirstChild("ShipState")
	if existing then
		assert(existing:IsA("UnreliableRemoteEvent"), "ShipState must be an UnreliableRemoteEvent")
		return existing
	end
	local remote = Instance.new("UnreliableRemoteEvent")
	remote.Name = "ShipState"
	remote.Parent = remotes
	return remote
end

local function getState(player: Player): InputState
	local state = inputs[player]
	if state then return state end
	local now = os.clock()
	state = {
		sequence = 0,
		tokens = NetworkConfig.InputBurst,
		refillAt = now,
		translation = ZERO,
		rotation = ZERO,
		lastReceivedAt = 0,
		ship = nil,
		filteredMouse = ZERO,
		angular = ZERO,
		collisionParams = RaycastParams.new(),
		accepted = 0,
		rejected = 0,
	}
	inputs[player] = state
	return state
end

local function recordRejected(player: Player, state: InputState, reason: string)
	state.rejected += 1
	if RunService:IsStudio() then
		player:SetAttribute("M3LastInputRejection", reason)
	end
end

local function takeRateToken(state: InputState, now: number): boolean
	local elapsed = math.max(0, now - state.refillAt)
	state.tokens = math.min(NetworkConfig.InputBurst, state.tokens + elapsed * NetworkConfig.InputRateLimit)
	state.refillAt = now
	if state.tokens < 1 then return false end
	state.tokens -= 1
	return true
end

local function validSequence(sequence: any, previous: number): boolean
	return typeof(sequence) == "number"
		and sequence == sequence
		and sequence > previous
		and sequence <= NetworkConfig.MaxInputSequence
		and sequence % 1 == 0
end

local function validTranslation(value: any): boolean
	return typeof(value) == "Vector3"
		and FlightMath.IsFinite(value)
		and math.abs(value.X) <= 1.01
		and math.abs(value.Y) <= 1.01
		and math.abs(value.Z) <= 1.01
		and value.Magnitude <= 1.05
end

local function validRotation(value: any): boolean
	local maximum = FlightConfig.MaxAngularSpeed * NetworkConfig.MaxRotationInputMultiplier
	return typeof(value) == "Vector3"
		and FlightMath.IsFinite(value)
		and math.abs(value.X) <= maximum
		and math.abs(value.Y) <= maximum
		and math.abs(value.Z) <= FlightConfig.RollSpeed * 1.01
end

local function onShipInput(player: Player, sequence: any, translation: any, rotation: any)
	local state = getState(player)
	local now = os.clock()
	if not takeRateToken(state, now) then
		recordRejected(player, state, "rate-limit")
		return
	end
	if not validSequence(sequence, state.sequence) then
		recordRejected(player, state, "invalid-or-stale-sequence")
		return
	end
	if not validTranslation(translation) then
		recordRejected(player, state, "invalid-translation")
		return
	end
	if not validRotation(rotation) then
		recordRejected(player, state, "invalid-rotation")
		return
	end
	local ship = ShipService.GetShip(player)
	if player:GetAttribute("Alive") ~= true or not ship or not ship.PrimaryPart then
		recordRejected(player, state, "not-alive-or-missing-ship")
		return
	end

	state.sequence = sequence
	state.translation = translation
	state.rotation = rotation
	state.lastReceivedAt = now
	state.accepted += 1
	if RunService:IsStudio() then player:SetAttribute("M3LastInputRejection", nil) end
end

local function applyFlight(player: Player, ship: Model, state: InputState, dt: number, now: number)
	local root = ship.PrimaryPart
	if not root then return end
	if state.ship ~= ship then
		state.ship = ship
		state.collisionParams.FilterType = Enum.RaycastFilterType.Exclude
		state.collisionParams.FilterDescendantsInstances = {ship}
		state.collisionParams.RespectCanCollide = true
		state.translation = ZERO
		state.rotation = ZERO
		state.filteredMouse = ZERO
		state.angular = ZERO
		state.lastReceivedAt = 0
	end
	if now - state.lastReceivedAt > NetworkConfig.InputStaleAfter then
		state.translation = ZERO
		state.rotation = ZERO
	end

	local force = root:FindFirstChild("FlightForce") :: VectorForce?
	local rotation = root:FindFirstChild("FlightRotation") :: AngularVelocity?
	if not force or not rotation then return end

	local translation = FlightMath.ClampMagnitude(state.translation, 1)
	local desired = root.CFrame:VectorToWorldSpace(translation * FlightConfig.MaxSpeed)
	local velocity = root.AssemblyLinearVelocity
	local idle = translation.Magnitude < 0.01
	local response = if idle then FlightConfig.IdleDamping else FlightConfig.VelocityResponse
	local acceleration = (desired - velocity) * response
	local braking = idle or desired:Dot(velocity) < 0 or velocity.Magnitude > FlightConfig.MaxSpeed
	acceleration = FlightMath.ClampMagnitude(acceleration,
		if braking then FlightConfig.BrakeAcceleration else FlightConfig.Acceleration)
	force.Force = acceleration * root.AssemblyMass

	local targetMouse = Vector3.new(state.rotation.X, state.rotation.Y, 0)
	local safeDt = math.min(dt, 0.1)
	state.filteredMouse = state.filteredMouse:Lerp(targetMouse,
		1 - math.exp(-FlightConfig.MouseResponse * safeDt))
	local targetAngular = FlightMath.ClampMagnitude(
		Vector3.new(state.filteredMouse.X, state.filteredMouse.Y, state.rotation.Z),
		FlightConfig.MaxAngularSpeed)
	state.angular = FlightMath.Approach(state.angular, targetAngular,
		FlightConfig.AngularAcceleration * safeDt)
	rotation.AngularVelocity = root.CFrame:VectorToWorldSpace(state.angular)

	local travel = velocity * safeDt
	if travel.Magnitude > 0.001 then
		local hit = Workspace:Spherecast(root.Position,
			FlightConfig.HullRadius - FlightConfig.CollisionSkin, travel, state.collisionParams)
		if hit and hit.Distance <= travel.Magnitude then
			local inward = velocity:Dot(hit.Normal)
			if inward < 0 then root.AssemblyLinearVelocity = velocity - hit.Normal * inward end
		end
	end
end

function FlightService.Start()
	assert(not started, "FlightService already started")
	started = true
	local remote = getRemote()
	local stateRemote = getStateRemote()
	remote.OnServerEvent:Connect(onShipInput)
	Players.PlayerRemoving:Connect(function(player)
		inputs[player] = nil
	end)

	RunService.PreSimulation:Connect(function(dt)
		local now = os.clock()
		for _, player in Players:GetPlayers() do
			local state = inputs[player]
			local ship = ShipService.GetShip(player)
			if player:GetAttribute("Alive") == true and ship then
				if not state then state = getState(player) end
				applyFlight(player, ship, state, dt, now)
			elseif state then
				state.ship = nil
				state.translation = ZERO
				state.rotation = ZERO
				state.filteredMouse = ZERO
				state.angular = ZERO
				state.lastReceivedAt = 0
			end
		end
	end)

	local snapshotElapsed = 0
	RunService.Heartbeat:Connect(function(dt)
		snapshotElapsed += dt
		if snapshotElapsed >= 1 / NetworkConfig.StateSendRate then
			snapshotElapsed %= 1 / NetworkConfig.StateSendRate
			local serverTime = Workspace:GetServerTimeNow()
			for player, state in inputs do
				local ship = ShipService.GetShip(player)
				local root = if ship then ship.PrimaryPart else nil
				if player.Parent == Players and player:GetAttribute("Alive") == true and ship and root
					and state.ship == ship then
					stateRemote:FireClient(player, state.sequence, serverTime, root.CFrame,
						root.AssemblyLinearVelocity, state.filteredMouse, state.angular)
				end
			end
		end
		if not RunService:IsStudio() then return end
		diagnosticsElapsed += dt
		if diagnosticsElapsed < 0.5 then return end
		diagnosticsElapsed = 0
		for player, state in inputs do
			if player.Parent == Players then
				player:SetAttribute("M3AcceptedInputs", state.accepted)
				player:SetAttribute("M3RejectedInputs", state.rejected)
			end
		end
	end)
end

return FlightService
