--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local CollectionService = game:GetService("CollectionService")
local RunService = game:GetService("RunService")
local Workspace = game:GetService("Workspace")

local PickupConfig = require(ReplicatedStorage.Shared.Config.PickupConfig)
local CombatConfig = require(ReplicatedStorage.Shared.Config.CombatConfig)
local ArenaGeometry = require(ReplicatedStorage.Shared.Math.ArenaGeometry)
local ShipService = require(script.Parent.ShipService)
local MatchService = require(script.Parent.MatchService)

type PickupType = PickupConfig.PickupType
type PickupDefinition = PickupConfig.PickupDefinition
type SpawnPoint = {
	marker: BasePart,
	index: number,
	pickupType: PickupType,
	respawnSeconds: number,
}
type ActivePickup = {
	spawnPoint: SpawnPoint,
	part: Part,
}

local PickupService = {}
local started = false
local collectPickup: RemoteEvent
local pickupFeedback: RemoteEvent
local pickupFolder: Folder
local spawnPoints: {[number]: SpawnPoint} = {}
local activeByIndex: {[number]: ActivePickup} = {}
local lastRequestAt: {[Player]: number} = {}

local function getOrCreateRemote(name: string): RemoteEvent
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local existing = remotes:FindFirstChild(name)
	if existing then
		assert(existing:IsA("RemoteEvent"), name .. " must be a RemoteEvent")
		return existing
	end
	local remote = Instance.new("RemoteEvent")
	remote.Name = name
	remote.Parent = remotes
	return remote
end

local function isPickupType(value: any): boolean
	return value == "Shield" or value == "Energy" or value == "LaserUpgrade"
		or value == "MissilePack" or value == "RapidFire"
end

local function getNumberAttribute(instance: Instance, name: string, defaultValue: number): number
	local value = instance:GetAttribute(name)
	return if typeof(value) == "number" then value else defaultValue
end

local function setPlayerAndShipAttribute(player: Player, name: string, value: number)
	player:SetAttribute(name, value)
	local ship = ShipService.GetShip(player)
	if ship then ship:SetAttribute(name, value) end
end

local function recordRejected(player: Player, reason: string)
	if not RunService:IsStudio() then return end
	player:SetAttribute("M5RejectedPickups", (player:GetAttribute("M5RejectedPickups") or 0) + 1)
	player:SetAttribute("M5LastPickupRejection", reason)
end

local function recordAccepted(player: Player)
	if not RunService:IsStudio() then return end
	player:SetAttribute("M5AcceptedPickups", (player:GetAttribute("M5AcceptedPickups") or 0) + 1)
	player:SetAttribute("M5LastPickupRejection", nil)
end

local function extendTimedEffect(player: Player, attributeName: string, duration: number, maximumDuration: number): boolean
	local now = Workspace:GetServerTimeNow()
	local currentExpiry = getNumberAttribute(player, attributeName, 0)
	local newExpiry = math.min(math.max(currentExpiry, now) + duration, now + maximumDuration)
	if newExpiry <= currentExpiry then return false end
	setPlayerAndShipAttribute(player, attributeName, newExpiry)
	return true
end

local function applyPickup(player: Player, pickupType: PickupType): boolean
	if pickupType == "Shield" then
		local shield = getNumberAttribute(player, "Shield", 0)
		local nextShield = math.min(PickupConfig.MaxShield, shield + PickupConfig.ShieldGrant)
		if nextShield <= shield then return false end
		setPlayerAndShipAttribute(player, "Shield", nextShield)
		return true
	elseif pickupType == "Energy" then
		local energy = getNumberAttribute(player, "Energy", 0)
		local nextEnergy = math.min(PickupConfig.MaxEnergy, energy + PickupConfig.EnergyGrant)
		if nextEnergy <= energy then return false end
		setPlayerAndShipAttribute(player, "Energy", nextEnergy)
		return true
	elseif pickupType == "LaserUpgrade" then
		return extendTimedEffect(player, "LaserUpgradeExpiresAt", PickupConfig.LaserDuration, PickupConfig.LaserMaxDuration)
	elseif pickupType == "MissilePack" then
		local ammo = getNumberAttribute(player, "MissileAmmo", 0)
		local nextAmmo = math.min(PickupConfig.MaxMissileAmmo, ammo + PickupConfig.MissileGrant)
		if nextAmmo <= ammo then return false end
		setPlayerAndShipAttribute(player, "MissileAmmo", nextAmmo)
		return true
	else
		return extendTimedEffect(player, "RapidFireExpiresAt", PickupConfig.RapidFireDuration, PickupConfig.RapidFireMaxDuration)
	end
end

local function createVisual(spawnPoint: SpawnPoint): Part
	local definition = (PickupConfig.Types :: {[string]: PickupDefinition})[spawnPoint.pickupType]
	local marker = spawnPoint.marker
	local part = Instance.new("Part")
	part.Name = "Pickup_" .. spawnPoint.pickupType .. "_" .. spawnPoint.index
	part.Shape = Enum.PartType.Ball
	part.Size = Vector3.one * PickupConfig.VisualDiameter
	if spawnPoint.pickupType == "LaserUpgrade" then part.Shape = Enum.PartType.Block end
	if spawnPoint.pickupType == "RapidFire" then part.Shape = Enum.PartType.Cylinder; part.Size = Vector3.new(1.8, 4, 4) end
	part.CFrame = CFrame.new(marker.Position + Vector3.yAxis * PickupConfig.VisualHeight)
	part.Anchored = true
	part.CanCollide = false
	part.CanTouch = false
	part.CanQuery = false
	part.CastShadow = false
	part.Material = Enum.Material.Neon
	part.Color = definition.Color
	part:SetAttribute("PickupIndex", spawnPoint.index)
	part:SetAttribute("PickupType", spawnPoint.pickupType)

	local light = Instance.new("PointLight")
	light.Color = definition.Color
	light.Brightness = 1.1
	light.Range = 15
	light.Parent = part

	local billboard = Instance.new("BillboardGui")
	billboard.Name = "PickupLabel"
	billboard.Adornee = part
	billboard.Size = UDim2.fromOffset(150, 28)
	billboard.StudsOffsetWorldSpace = Vector3.new(0, 3.2, 0)
	billboard.MaxDistance = 100
	billboard.Parent = part
	local label = Instance.new("TextLabel")
	label.Name = "Name"
	label.Size = UDim2.fromScale(1, 1)
	label.BackgroundTransparency = 1
	label.Text = definition.DisplayName
	label.TextColor3 = definition.Color
	label.TextStrokeTransparency = 0.15
	label.Font = Enum.Font.GothamBold
	label.TextSize = 14
	label.Parent = billboard

	CollectionService:AddTag(part, PickupConfig.ActiveTag)
	part.Parent = pickupFolder
	return part
end

local function spawnPickup(spawnPoint: SpawnPoint)
	if (PickupConfig.EnabledTypes :: {[string]: boolean})[spawnPoint.pickupType] ~= true then return end
	if activeByIndex[spawnPoint.index] or not spawnPoint.marker:IsDescendantOf(Workspace)
		or not CollectionService:HasTag(spawnPoint.marker, PickupConfig.SpawnTag) then return end
	local part = createVisual(spawnPoint)
	activeByIndex[spawnPoint.index] = {spawnPoint = spawnPoint, part = part}
end

local function loadSpawnPoints()
	local arena = Workspace:FindFirstChild("Arena")
	local pvpArena = arena and arena:FindFirstChild("PvPArena")
	local markers = pvpArena and pvpArena:FindFirstChild("Markers")
	assert(markers, "Workspace.Arena.PvPArena.Markers is missing")
	assert(pvpArena and pvpArena:IsA("Model"), "PvPArena must be a Model")
	local interior = ArenaGeometry.BuildInterior(pvpArena)

	local taggedMarkers: {Instance} = {}
	for _, instance in CollectionService:GetTagged(PickupConfig.SpawnTag) do
		if instance:IsDescendantOf(markers) then table.insert(taggedMarkers, instance) end
	end
	if #taggedMarkers == 0 then
		-- Keep a previously saved M4 place playable when its Edit DataModel predates M5.
		-- The resulting markers still use the same CollectionService contract as authored points.
		local spawnCenter = markers:FindFirstChild("Spawn_Central")
		assert(spawnCenter and spawnCenter:IsA("BasePart"), "Arena's central FlightSpawn marker is missing")
		local cellSize = pvpArena:GetAttribute("CellSize")
		assert(typeof(cellSize) == "number" and cellSize > 0, "Arena CellSize is missing")
		local runtimeMarkers = markers:FindFirstChild("PickupSpawnsRuntime")
		if not runtimeMarkers then
			runtimeMarkers = Instance.new("Folder")
			runtimeMarkers.Name = "PickupSpawnsRuntime"
			runtimeMarkers.Parent = markers
		end
		assert(runtimeMarkers:IsA("Folder"), "PickupSpawnsRuntime must be a Folder")
		for _, definition in PickupConfig.SpawnPoints do
			local marker = Instance.new("Part")
			marker.Name = definition.Name
			marker.Anchored = true
			marker.Size = Vector3.one
			marker.Transparency = 1
			marker.CanCollide = false
			marker.CanTouch = false
			marker.CanQuery = false
			marker.Position = spawnCenter.Position + definition.CellOffset * cellSize
			marker:SetAttribute("PickupType", definition.PickupType)
			marker:SetAttribute("PickupIndex", definition.PickupIndex)
			marker:SetAttribute("ArenaRole", "PickupSpawn")
			CollectionService:AddTag(marker, PickupConfig.SpawnTag)
			marker.Parent = runtimeMarkers
		end
	end

	local kindsFound: {[string]: boolean} = {}
	for _, instance in CollectionService:GetTagged(PickupConfig.SpawnTag) do
		if not instance:IsDescendantOf(markers) then continue end
		assert(instance:IsA("BasePart"), "PickupSpawn tags must be on BaseParts")
		local indexValue = instance:GetAttribute("PickupIndex")
		local typeValue = instance:GetAttribute("PickupType")
		assert(typeof(indexValue) == "number" and indexValue >= 1 and indexValue % 1 == 0,
			"Pickup spawn markers need a positive integer PickupIndex")
		assert(not spawnPoints[indexValue], "PickupIndex values must be unique")
		assert(isPickupType(typeValue), "Pickup spawn marker has an unsupported PickupType")
		assert(ArenaGeometry.Contains(interior, instance.Position, 3)
			and ArenaGeometry.Contains(interior, instance.Position + Vector3.yAxis * PickupConfig.VisualHeight, 3),
			"Pickup is outside the connected flight volume or blocked: " .. instance.Name)
		local respawnSeconds = getNumberAttribute(instance, "RespawnSeconds", PickupConfig.RespawnSeconds)
		assert(respawnSeconds >= PickupConfig.MinRespawnSeconds and respawnSeconds <= PickupConfig.MaxRespawnSeconds,
			"Pickup marker RespawnSeconds is outside the configured range")
		local spawnPoint: SpawnPoint = {
			marker = instance,
			index = indexValue,
			pickupType = typeValue,
			respawnSeconds = respawnSeconds,
		}
		spawnPoints[indexValue] = spawnPoint
		kindsFound[typeValue] = true
	end

	for pickupType in PickupConfig.Types do
		assert(kindsFound[pickupType], "Arena is missing a PickupSpawn marker for " .. pickupType)
	end
	assert(next(spawnPoints) ~= nil, "Arena has no tagged PickupSpawn markers")
end

local function getPickupFolder(): Folder
	local runtime = Workspace:FindFirstChild("Runtime")
	if runtime then
		assert(runtime:IsA("Folder"), "Workspace.Runtime must be a Folder")
	else
		runtime = Instance.new("Folder")
		runtime.Name = "Runtime"
		runtime.Parent = Workspace
	end
	local existing = runtime:FindFirstChild("Pickups")
	if existing then
		assert(existing:IsA("Folder"), "Workspace.Runtime.Pickups must be a Folder")
		return existing
	end
	local folder = Instance.new("Folder")
	folder.Name = "Pickups"
	folder.Parent = runtime
	return folder
end

local function onCollect(player: Player, indexValue: any)
	if not MatchService.IsActive() then
		recordRejected(player, "match-not-active")
		return
	end
	local now = os.clock()
	if now - (lastRequestAt[player] or -math.huge) < PickupConfig.RequestCooldown then
		recordRejected(player, "rate-limited")
		return
	end
	lastRequestAt[player] = now

	if typeof(indexValue) ~= "number" or indexValue % 1 ~= 0 then
		recordRejected(player, "invalid-index")
		return
	end
	if player:GetAttribute("Alive") ~= true then
		recordRejected(player, "not-alive")
		return
	end
	local ship = ShipService.GetShip(player)
	local root = if ship then ship.PrimaryPart else nil
	if not ship or not root or not root:IsDescendantOf(Workspace) then
		recordRejected(player, "missing-ship")
		return
	end
	local active = activeByIndex[indexValue]
	if not active or not active.part:IsDescendantOf(pickupFolder)
		or not CollectionService:HasTag(active.part, PickupConfig.ActiveTag) then
		recordRejected(player, "unavailable")
		return
	end
	if (root.Position - active.part.Position).Magnitude > PickupConfig.CollectRadius then
		recordRejected(player, "too-far")
		return
	end
	if not applyPickup(player, active.spawnPoint.pickupType) then
		recordRejected(player, "no-effect")
		return
	end

	-- Remove server availability before yielding or acknowledging the request.
	activeByIndex[indexValue] = nil
	CollectionService:RemoveTag(active.part, PickupConfig.ActiveTag)
	active.part:Destroy()
	local definition = (PickupConfig.Types :: {[string]: PickupDefinition})[active.spawnPoint.pickupType]
	pickupFeedback:FireClient(player, definition.Toast)
	recordAccepted(player)

	local respawnSeconds = math.clamp(
		getNumberAttribute(active.spawnPoint.marker, "RespawnSeconds", active.spawnPoint.respawnSeconds),
		PickupConfig.MinRespawnSeconds,
		PickupConfig.MaxRespawnSeconds
	)
	task.delay(respawnSeconds, function()
		if started and spawnPoints[indexValue] == active.spawnPoint and not activeByIndex[indexValue] then
			spawnPickup(active.spawnPoint)
		end
	end)
end

function PickupService.AbsorbShieldDamage(player: Player, damage: number): number
	local remainingDamage = math.max(0, damage)
	local shield = getNumberAttribute(player, "Shield", 0)
	local absorbed = math.min(shield, remainingDamage)
	if absorbed > 0 then setPlayerAndShipAttribute(player, "Shield", shield - absorbed) end
	return remainingDamage - absorbed
end

function PickupService.GetPrimaryDamage(player: Player): number
	local expiresAt = getNumberAttribute(player, "LaserUpgradeExpiresAt", 0)
	return if Workspace:GetServerTimeNow() < expiresAt
		then CombatConfig.PrimaryDamage + PickupConfig.LaserDamageBonus
		else CombatConfig.PrimaryDamage
end

function PickupService.GetPrimaryCooldown(player: Player): number
	local expiresAt = getNumberAttribute(player, "RapidFireExpiresAt", 0)
	return if Workspace:GetServerTimeNow() < expiresAt
		then PickupConfig.RapidFireCooldown
		else CombatConfig.PrimaryCooldown
end

function PickupService.Start()
	assert(not started, "PickupService already started")
	started = true
	collectPickup = getOrCreateRemote("CollectPickup")
	pickupFeedback = getOrCreateRemote("PickupFeedback")
	pickupFolder = getPickupFolder()
	loadSpawnPoints()

	local ordered: {SpawnPoint} = {}
	for _, spawnPoint in spawnPoints do table.insert(ordered, spawnPoint) end
	table.sort(ordered, function(a: SpawnPoint, b: SpawnPoint): boolean
		return a.index < b.index
	end)
	for _, spawnPoint in ordered do spawnPickup(spawnPoint) end

	collectPickup.OnServerEvent:Connect(onCollect)
	Players.PlayerRemoving:Connect(function(player)
		lastRequestAt[player] = nil
	end)
	Players.PlayerAdded:Connect(function(player)
		if RunService:IsStudio() then
			player:SetAttribute("M5AcceptedPickups", 0)
			player:SetAttribute("M5RejectedPickups", 0)
			player:SetAttribute("M5LastPickupRejection", nil)
		end
	end)
	for _, player in Players:GetPlayers() do
		player:SetAttribute("M5AcceptedPickups", 0)
		player:SetAttribute("M5RejectedPickups", 0)
		player:SetAttribute("M5LastPickupRejection", nil)
	end
	print(("[Project Descent] M5 pickup service ready (%d spawn points)"):format(#ordered))
end

return PickupService
