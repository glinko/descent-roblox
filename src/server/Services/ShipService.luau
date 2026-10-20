--!strict
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Config = require(ReplicatedStorage.Shared.Config.FlightConfig)
local CombatConfig = require(ReplicatedStorage.Shared.Config.CombatConfig)
local PickupConfig = require(ReplicatedStorage.Shared.Config.PickupConfig)
local FlightMath = require(ReplicatedStorage.Shared.Math.FlightMath)
local SpawnService = require(script.Parent.SpawnService)
local ShipCatalog = require(ReplicatedStorage.Shared.Config.ShipCatalog)
local Destruction = require(script.Parent.ShipDestructionService)
local DestructionConfig = require(ReplicatedStorage.Shared.Config.DestructionConfig)

local ShipService = {}
local ships: {[Player]: Model} = {}
local lastReset: {[Player]: number} = {}
local protectedUntil: {[Player]: number} = {}
local respawnGeneration: {[Player]: number} = {}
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
	assert(player:GetAttribute("InHangar") == false, "Launch from hangar before spawning")
	-- Resolve the spawn before mutating ship/life state: legacy volume builds can yield.
	local spawnFrame = SpawnService.GetSpawnForPlayer(player)
	local previousLife = player:GetAttribute("ShipLife")
	player:SetAttribute("ShipLife", (if typeof(previousLife) == "number" then previousLife else 0) + 1)
	local previous = ships[player]
	if previous then previous:Destroy() end -- only this player's generated runtime ship
	local ship = Instance.new("Model")
	ship.Name = "Ship_" .. player.UserId
	ship.ModelStreamingMode = Enum.ModelStreamingMode.Atomic
	ship:SetAttribute("OwnerUserId", player.UserId)
	local requested = player:GetAttribute("SelectedShipId")
	local shipId = if typeof(requested) == "string" and ShipCatalog.Definitions[requested] then requested else ShipCatalog.Default
	ship:SetAttribute("ShipId",shipId)
	ship:SetAttribute("ShipLife",player:GetAttribute("ShipLife"))
	ship:SetAttribute("Milestone", "M5")
	ship:SetAttribute("FlightAuthority", "Server")
	local root = Instance.new("Part")
	root.Name = "Root"
	root.Size = Vector3.new(2, 2, 2)
	root.Transparency = 1
	root.CanCollide = false
	root.RootPriority = 127
	root.CFrame = spawnFrame
	root.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0, 100, 100)
	root.Parent = ship
	ship.PrimaryPart = root
	local hull = piece(ship, root, "CollisionHull", Vector3.one * Config.HullRadius * 2, CFrame.identity, Color3.fromRGB(65, 85, 105))
	hull.Shape = Enum.PartType.Ball
	hull.Transparency = 1
	hull.CanCollide = true
	hull.CollisionGroup = DestructionConfig.ShipCollisionGroup
	root.CollisionGroup = DestructionConfig.ShipCollisionGroup
	hull.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0, 100, 100)
	local visual = Instance.new("Model")
	visual.Name = "Visual"
	visual.Parent = ship
	local fleet = game:GetService("ServerStorage"):FindFirstChild("FleetTemplates")
	local pilot = if fleet then fleet:FindFirstChild(shipId) else game:GetService("ServerStorage"):FindFirstChild("DefaultShipTemplate")
	if pilot and pilot:IsA("MeshPart") then
		local art = pilot:Clone()
		art.Name = "DefaultSpaceship"
		-- Keep the entire cosmetic bounding box inside the existing spherical hull.
		local visualScale = (Config.HullRadius * 0.95) / (art.Size.Magnitude / 2)
		ship:SetAttribute("VisualScale",visualScale)
		art.Size *= visualScale
		art.Anchored = false; art.Massless = true
		art.CFrame = root.CFrame * (art:GetAttribute("MeshRotation") or CFrame.identity)
		art.Parent = visual
		local weld = Instance.new("WeldConstraint")
		weld.Part0 = root; weld.Part1 = art; weld.Parent = art
	else
	piece(visual, root, "Body", Vector3.new(2.6, 1.3, 4.1), CFrame.new(0, 0, 0), Color3.fromRGB(193, 207, 216))
	piece(visual, root, "Wing", Vector3.new(5.3, 0.4, 1.8), CFrame.new(0, -0.4, 0.5), Color3.fromRGB(85, 112, 132))
	piece(visual, root, "Nose", Vector3.new(1.5, 0.7, 0.7), CFrame.new(0, 0, -2.05), Color3.fromRGB(230, 238, 240))
	for _, side in {-1, 1} do
		piece(visual, root, "GunRail", Vector3.new(0.3, 0.3, 2.6), CFrame.new(side * 2.1, -0.3, -0.1), Color3.fromRGB(219, 167, 85))
	end
	local canopy = piece(visual, root, "Canopy", Vector3.new(1.5, 0.6, 1.6), CFrame.new(0, 0.8, -0.5), Color3.fromRGB(75, 220, 255))
	canopy.Material = Enum.Material.Neon
	local exhaust = piece(visual, root, "Engine", Vector3.new(1.5, 0.7, 0.2), CFrame.new(0, 0, 2.1), Color3.fromRGB(255, 165, 60))
	exhaust.Material = Enum.Material.Neon
	end
	local shield = piece(ship, root, "SpawnShield", Vector3.one * (Config.HullRadius * 2 + 1), CFrame.identity, Color3.fromRGB(80, 210, 255))
	shield.Shape = Enum.PartType.Ball
	shield.Material = Enum.Material.ForceField
	shield.Transparency = 0.55
	shield.CanQuery = false
	game:GetService("Debris"):AddItem(shield, CombatConfig.SpawnProtection)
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
	local canSetOwner, ownershipReason = root:CanSetNetworkOwnership()
	assert(canSetOwner, ownershipReason)
	root:SetNetworkOwner(nil)
	ships[player] = ship
	player:SetAttribute("MaxHealth", CombatConfig.MaxHealth)
	player:SetAttribute("Health", CombatConfig.MaxHealth)
	player:SetAttribute("MaxShield", PickupConfig.MaxShield)
	player:SetAttribute("Shield", 0)
	player:SetAttribute("MaxEnergy", PickupConfig.MaxEnergy)
	player:SetAttribute("Energy", 0)
	player:SetAttribute("MaxMissileAmmo", PickupConfig.MaxMissileAmmo)
	player:SetAttribute("MissileAmmo", 0)
	player:SetAttribute("LaserUpgradeExpiresAt", 0)
	player:SetAttribute("RapidFireExpiresAt", 0)
	player:SetAttribute("Alive", true)
	player:SetAttribute("SpawnProtected", true)
	player:SetAttribute("FlightAuthority", "Server")
	if RunService:IsStudio() then
		player:SetAttribute("M3AcceptedInputs", 0)
		player:SetAttribute("M3RejectedInputs", 0)
		player:SetAttribute("M3LastInputRejection", nil)
	end
	ship:SetAttribute("Health", CombatConfig.MaxHealth)
	ship:SetAttribute("MaxHealth", CombatConfig.MaxHealth)
	ship:SetAttribute("MaxShield", PickupConfig.MaxShield)
	ship:SetAttribute("Shield", 0)
	ship:SetAttribute("MaxEnergy", PickupConfig.MaxEnergy)
	ship:SetAttribute("Energy", 0)
	ship:SetAttribute("MaxMissileAmmo", PickupConfig.MaxMissileAmmo)
	ship:SetAttribute("MissileAmmo", 0)
	ship:SetAttribute("LaserUpgradeExpiresAt", 0)
	ship:SetAttribute("RapidFireExpiresAt", 0)
	protectedUntil[player] = os.clock() + CombatConfig.SpawnProtection
	local generation = (respawnGeneration[player] or 0) + 1
	respawnGeneration[player] = generation
	task.delay(CombatConfig.SpawnProtection, function()
		if player.Parent == Players and respawnGeneration[player] == generation and player:GetAttribute("Alive") == true then
			player:SetAttribute("SpawnProtected", false)
		end
	end)
	return ship
end

function ShipService.GetShip(player: Player): Model?
	local ship = ships[player]
	return if ship and ship.Parent == workspace.Ships then ship else nil
end

function ShipService.IsSpawnProtected(player: Player): boolean
	return os.clock() < (protectedUntil[player] or 0)
end

function ShipService.SetHealth(player: Player, health: number)
	local bounded = math.clamp(health, 0, CombatConfig.MaxHealth)
	player:SetAttribute("Health", bounded)
	local ship = ShipService.GetShip(player)
	if ship then ship:SetAttribute("Health", bounded) end
end

function ShipService.Eliminate(player: Player, scheduleRespawn: boolean?, context: Destruction.Context?): boolean
	if player:GetAttribute("Alive") ~= true then return false end
	local ship = ships[player]
	if ship then
		local root = ship.PrimaryPart
		if root then player:SetAttribute("LastDeathPosition", root.Position) end
		Destruction.DestroyShip(ship,context)
		ship:Destroy()
	end
	ships[player] = nil
	player.ReplicationFocus = nil
	player:SetAttribute("Alive", false)
	player:SetAttribute("Health", 0)
	player:SetAttribute("SpawnProtected", false)
	local generation = (respawnGeneration[player] or 0) + 1
	respawnGeneration[player] = generation
	if scheduleRespawn ~= false then
		task.delay(CombatConfig.RespawnDelay, function()
			if player.Parent ~= Players or respawnGeneration[player] ~= generation then return end
			if player:GetAttribute("InHangar") == false and player:GetAttribute("Alive") == false then ShipService.Spawn(player) end
		end)
	end
	return true
end

function ShipService.RemoveToHangar(player: Player)
	respawnGeneration[player] = (respawnGeneration[player] or 0) + 1
	local ship = ships[player]; if ship then ship:Destroy() end
	ships[player] = nil; protectedUntil[player] = nil; player.ReplicationFocus = nil
	player:SetAttribute("Alive", false); player:SetAttribute("Health", 0); player:SetAttribute("SpawnProtected", false)
end

function ShipService.RequestRespawn(player: Player): boolean
	if player:GetAttribute("InHangar") ~= false then return false end
	if player:GetAttribute("Alive") == false then return false end
	-- A live reset would grant an extra protected ship during a competitive round.
	local phase = workspace:GetAttribute("MatchPhase")
	if phase == "Active" or phase == "Warning" or phase == "Escape" then return false end
	local now = os.clock()
	if now - (lastReset[player] or -math.huge) < Config.RespawnCooldown then return false end
	lastReset[player] = now
	ShipService.Spawn(player)
	return true
end

function ShipService.PrepareNetwork(): RemoteEvent
	local existing = ReplicatedStorage.Remotes:FindFirstChild("SandboxRespawn")
	if existing then
		assert(existing:IsA("RemoteEvent"), "SandboxRespawn must be a RemoteEvent")
		return existing
	end
	local reset = Instance.new("RemoteEvent")
	reset.Name = "SandboxRespawn"
	reset.Parent = ReplicatedStorage.Remotes
	return reset
end

function ShipService.Start()
	assert(not started, "ShipService already started")
	started = true
	Players.CharacterAutoLoads = false
	workspace.Gravity = 0
	local reset = ShipService.PrepareNetwork()
	reset.OnServerEvent:Connect(function(player: Player)
		-- Client supplies no position, target player or ship instance.
		ShipService.RequestRespawn(player)
	end)
	Players.PlayerAdded:Connect(function(player)
		if player:GetAttribute("InHangar") == false then ShipService.Spawn(player) end
	end)
	Players.PlayerRemoving:Connect(function(player)
		local ship = ships[player]
		if ship then ship:Destroy() end
		ships[player] = nil
		lastReset[player] = nil
		protectedUntil[player] = nil
		respawnGeneration[player] = nil
		SpawnService.ReleasePlayer(player)
	end)
	for _, player in Players:GetPlayers() do if player:GetAttribute("InHangar") == false then ShipService.Spawn(player) end end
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
