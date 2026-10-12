--!strict
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Config = require(ReplicatedStorage.Shared.Config.FlightConfig)
local FlightMath = require(ReplicatedStorage.Shared.Math.FlightMath)
local SpawnService = require(script.Parent.SpawnService)

local ShipService = {}
local ships: {[Player]: Model} = {}
local lastReset: {[Player]: number} = {}
local started = false

local function piece(model: Model, root: BasePart, name: string, size: Vector3, offset: CFrame, color: Color3): Part
	local part = Instance.new("Part")
	part.Name = name
	part.Size = size
	part.CFrame = root.CFrame * offset
	part.Color = color
	part.Material = Enum.Material.Metal
	part.CanCollide = false
	part.Massless = true
	part.Parent = model
	local weld = Instance.new("WeldConstraint")
	weld.Part0 = root
	weld.Part1 = part
	weld.Parent = part
	return part
end

function ShipService.Spawn(player: Player): Model
	local previous = ships[player]
	if previous then previous:Destroy() end -- only this player's generated runtime ship
	local ship = Instance.new("Model")
	ship.Name = "Ship_" .. player.UserId
	ship.ModelStreamingMode = Enum.ModelStreamingMode.Atomic
	ship:SetAttribute("OwnerUserId", player.UserId)
	ship:SetAttribute("Milestone", "M1")
	local root = Instance.new("Part")
	root.Name = "Root"
	root.Size = Vector3.new(2, 2, 2)
	root.Transparency = 1
	root.CanCollide = false
	root.RootPriority = 127
	root.CFrame = SpawnService.GetSpawn()
	root.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0, 100, 100)
	root.Parent = ship
	ship.PrimaryPart = root
	local hull = piece(ship, root, "CollisionHull", Vector3.one * Config.HullRadius * 2, CFrame.identity, Color3.fromRGB(65, 85, 105))
	hull.Shape = Enum.PartType.Ball
	hull.Transparency = 1
	hull.CanCollide = true
	hull.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0, 100, 100)
	local visual = Instance.new("Model")
	visual.Name = "Visual"
	visual.Parent = ship
	piece(visual, root, "Body", Vector3.new(2.6, 1.3, 4.1), CFrame.new(0, 0, 0), Color3.fromRGB(58, 78, 103))
	piece(visual, root, "Wing", Vector3.new(5.3, 0.4, 1.8), CFrame.new(0, -0.4, 0.5), Color3.fromRGB(90, 130, 155))
	local canopy = piece(visual, root, "Canopy", Vector3.new(1.5, 0.6, 1.6), CFrame.new(0, 0.8, -0.5), Color3.fromRGB(75, 220, 255))
	canopy.Material = Enum.Material.Neon
	local exhaust = piece(visual, root, "Engine", Vector3.new(1.5, 0.7, 0.2), CFrame.new(0, 0, 2.1), Color3.fromRGB(255, 165, 60))
	exhaust.Material = Enum.Material.Neon
	for _, spec in {{"PrimaryMuzzle", Vector3.new(0, 0, -2.4)}, {"SecondaryMuzzle", Vector3.new(0.8, -0.4, -1.8)}} do
		local muzzle = Instance.new("Attachment")
		muzzle.Name = spec[1] :: string
		muzzle.Position = spec[2] :: Vector3
		muzzle.Parent = root
	end
	local attachment = Instance.new("Attachment")
	attachment.Name = "FlightAttachment"
	attachment.Parent = root
	local thrust = Instance.new("VectorForce")
	thrust.Name = "FlightForce"
	thrust.Attachment0 = attachment
	thrust.RelativeTo = Enum.ActuatorRelativeTo.World
	thrust.ApplyAtCenterOfMass = true
	thrust.Force = Vector3.zero
	thrust.Parent = root
	local rotation = Instance.new("AngularVelocity")
	rotation.Name = "FlightRotation"
	rotation.Attachment0 = attachment
	rotation.RelativeTo = Enum.ActuatorRelativeTo.World
	rotation.AngularVelocity = Vector3.zero
	rotation.MaxTorque = 30000
	rotation.Parent = root
	ship.Parent = workspace.Ships
	player.ReplicationFocus = root
	root:SetNetworkOwner(player)
	ships[player] = ship
	return ship
end

function ShipService.RequestRespawn(player: Player): boolean
	local now = os.clock()
	if now - (lastReset[player] or -math.huge) < Config.RespawnCooldown then return false end
	lastReset[player] = now
	ShipService.Spawn(player)
	return true
end

function ShipService.Start()
	assert(not started, "ShipService already started")
	started = true
	Players.CharacterAutoLoads = false
	workspace.Gravity = 0
	local reset = Instance.new("RemoteEvent")
	reset.Name = "SandboxRespawn"
	reset.Parent = ReplicatedStorage.Remotes
	reset.OnServerEvent:Connect(function(player: Player)
		-- Client supplies no position, target player or ship instance.
		ShipService.RequestRespawn(player)
	end)
	Players.PlayerAdded:Connect(function(player) ShipService.Spawn(player) end)
	Players.PlayerRemoving:Connect(function(player)
		local ship = ships[player]
		if ship then ship:Destroy() end
		ships[player] = nil
		lastReset[player] = nil
	end)
	for _, player in Players:GetPlayers() do ShipService.Spawn(player) end
	local elapsed = 0
	RunService.Heartbeat:Connect(function(dt)
		elapsed += dt
		if elapsed < 0.5 then return end
		elapsed = 0
		local spawn = SpawnService.GetSpawn().Position
		for player, ship in ships do
			local root = ship.PrimaryPart
			if not root or not root:IsDescendantOf(workspace) or not FlightMath.IsFinite(root.Position)
				or (root.Position - spawn).Magnitude > Config.SafetyRadius then
				ShipService.RequestRespawn(player)
			end
		end
	end)
end

return ShipService
