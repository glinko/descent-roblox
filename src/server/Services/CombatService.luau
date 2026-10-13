--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Workspace = game:GetService("Workspace")

local Config = require(ReplicatedStorage.Shared.Config.CombatConfig)
local FlightMath = require(ReplicatedStorage.Shared.Math.FlightMath)
local ShipService = require(script.Parent.ShipService)
local ScoreService = require(script.Parent.ScoreService)
local PickupService = require(script.Parent.PickupService)
local MatchService = require(script.Parent.MatchService)

local CombatService = {}
type WeaponMode = "Ready" | "Firing" | "Cooling" | "Overheated"
type PrimaryWeaponState = {
	held: boolean,
	mode: WeaponMode,
	modeStartedAt: number,
	modeDuration: number,
	heatAtStart: number,
	nextShotAt: number,
	lastAimUpdateAt: number,
	lastAimDirection: Vector3?,
}
local weaponStates: {[Player]: PrimaryWeaponState} = {}
local started = false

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

local function recordStudioResult(player: Player, reason: string?, shotAt: number?)
	if not RunService:IsStudio() then return end
	if reason then
		player:SetAttribute("M2RejectedShots", (player:GetAttribute("M2RejectedShots") or 0) + 1)
		player:SetAttribute("M2LastShotRejection", reason)
	else
		player:SetAttribute("M2AcceptedShots", (player:GetAttribute("M2AcceptedShots") or 0) + 1)
		player:SetAttribute("M2LastShotRejection", nil)
		if shotAt then
			local previousAt = player:GetAttribute("M2LastAcceptedShotAt")
			if typeof(previousAt) == "number" then
				player:SetAttribute("M2LastAcceptedShotInterval", shotAt - previousAt)
			else
				player:SetAttribute("M2FirstAcceptedShotAt", shotAt)
			end
			player:SetAttribute("M2LastAcceptedShotAt", shotAt)
		end
	end
end

local function reject(player: Player, reason: string)
	recordStudioResult(player, reason)
end

local function publishWeaponState(player: Player, state: PrimaryWeaponState)
	player:SetAttribute("PrimaryWeaponState", state.mode)
	player:SetAttribute("PrimaryHeat", state.heatAtStart)
	player:SetAttribute("PrimaryStateStartedAt", state.modeStartedAt)
	player:SetAttribute("PrimaryStateDuration", state.modeDuration)
end

local function getWeaponState(player: Player): PrimaryWeaponState
	local existing = weaponStates[player]
	if existing then return existing end
	local now = Workspace:GetServerTimeNow()
	local state: PrimaryWeaponState = {
		held = false,
		mode = "Ready",
		modeStartedAt = now,
		modeDuration = 0,
		heatAtStart = 0,
		nextShotAt = now,
		lastAimUpdateAt = -math.huge,
		lastAimDirection = nil,
	}
	weaponStates[player] = state
	publishWeaponState(player, state)
	return state
end

local function getHeat(state: PrimaryWeaponState, now: number): number
	if state.mode == "Firing" then
		return math.clamp(state.heatAtStart + (now - state.modeStartedAt) / Config.PrimaryOverheatSeconds, 0, 1)
	elseif state.mode == "Cooling" then
		if state.modeDuration <= 0 then return 0 end
		local remaining = math.clamp(1 - (now - state.modeStartedAt) / state.modeDuration, 0, 1)
		return state.heatAtStart * remaining
	elseif state.mode == "Overheated" then
		return if now < state.modeStartedAt + state.modeDuration then 1 else 0
	end
	return 0
end

local function setReady(player: Player, state: PrimaryWeaponState, at: number)
	state.mode = "Ready"
	state.modeStartedAt = at
	state.modeDuration = 0
	state.heatAtStart = 0
	state.nextShotAt = at
	publishWeaponState(player, state)
end

local function beginFiring(player: Player, state: PrimaryWeaponState, at: number)
	state.mode = "Firing"
	state.modeStartedAt = at
	state.modeDuration = Config.PrimaryOverheatSeconds
	state.heatAtStart = 0
	state.nextShotAt = at
	publishWeaponState(player, state)
end

local function beginOverheat(player: Player, state: PrimaryWeaponState, at: number)
	state.mode = "Overheated"
	state.modeStartedAt = at
	state.modeDuration = Config.PrimaryOverheatLockSeconds
	state.heatAtStart = 1
	publishWeaponState(player, state)
end

local function beginCooling(player: Player, state: PrimaryWeaponState, now: number)
	local heat = getHeat(state, now)
	if heat <= 0 then
		setReady(player, state, now)
		return
	end
	state.mode = "Cooling"
	state.modeStartedAt = now
	state.modeDuration = heat * Config.PrimaryCoolingSeconds
	state.heatAtStart = heat
	publishWeaponState(player, state)
end

local function advanceWeaponState(player: Player, state: PrimaryWeaponState, now: number)
	if state.mode == "Firing" then
		local overheatAt = state.modeStartedAt + Config.PrimaryOverheatSeconds
		if now >= overheatAt then beginOverheat(player, state, overheatAt) end
	elseif state.mode == "Cooling" or state.mode == "Overheated" then
		local readyAt = state.modeStartedAt + state.modeDuration
		if now >= readyAt then
			if state.held then beginFiring(player, state, readyAt) else setReady(player, state, readyAt) end
		end
	end
end

local function stopFiring(player: Player)
	local state = weaponStates[player]
	if not state or not state.held then return end
	local now = Workspace:GetServerTimeNow()
	advanceWeaponState(player, state, now)
	state.held = false
	state.lastAimDirection = nil
	if state.mode == "Firing" then
		beginCooling(player, state, now)
	end
end

local function findOwnedShip(instance: Instance): Model?
	local node: Instance? = instance
	while node and node ~= workspace.Ships do
		if node:IsA("Model") and typeof(node:GetAttribute("OwnerUserId")) == "number" then
			return node
		end
		node = node.Parent
	end
	return nil
end

local function makeTracer(origin: Vector3, endpoint: Vector3)
	local delta = endpoint - origin
	local length = delta.Magnitude
	if length < 0.05 then return end
	local tracer = Instance.new("Part")
	tracer.Name = "ServerLaserTracer"
	tracer.Size = Vector3.new(0.12, 0.12, length)
	tracer.CFrame = CFrame.lookAt(origin, endpoint) * CFrame.new(0, 0, -length / 2)
	tracer.Anchored = true
	tracer.CanCollide = false
	tracer.CanTouch = false
	tracer.CanQuery = false
	tracer.CastShadow = false
	tracer.Material = Enum.Material.Neon
	tracer.Color = Color3.fromRGB(80, 225, 255)
	tracer.Parent = workspace.Projectiles
	game:GetService("Debris"):AddItem(tracer, 0.09)
end

local function firePrimaryShot(player: Player, direction: Vector3, shotAt: number)
	if not MatchService.IsActive() then
		reject(player, "match-not-active")
		return
	end
	if player:GetAttribute("Alive") ~= true then
		reject(player, "not-alive")
		return
	end
	local ship = ShipService.GetShip(player)
	local root = if ship then ship.PrimaryPart else nil
	if not ship or not root then
		reject(player, "missing-ship")
		return
	end
	if direction:Dot(root.CFrame.LookVector) < math.cos(math.rad(Config.MaxAimAngleDegrees)) then
		reject(player, "implausible-aim")
		return
	end
	local muzzle = root:FindFirstChild("PrimaryMuzzle")
	if not muzzle or not muzzle:IsA("Attachment") then
		reject(player, "missing-muzzle")
		return
	end
	local origin = muzzle.WorldPosition
	if not FlightMath.IsFinite(origin) then
		reject(player, "invalid-origin")
		return
	end

	local params = RaycastParams.new()
	params.FilterType = Enum.RaycastFilterType.Exclude
	params.FilterDescendantsInstances = {ship}
	params.RespectCanCollide = true
	local result = Workspace:Raycast(origin, direction * Config.PrimaryRange, params)
	local endpoint = if result then result.Position else origin + direction * Config.PrimaryRange
	makeTracer(origin, endpoint)
	local fx = ReplicatedStorage.Remotes:FindFirstChild("CombatFX") :: RemoteEvent?
	if fx then fx:FireClient(player, "LaserShot") end
	if result and fx then fx:FireAllClients("Impact", endpoint) end

	if result then
		local targetShip = findOwnedShip(result.Instance)
		if targetShip then
			local userId = targetShip:GetAttribute("OwnerUserId")
			local targetPlayer = if typeof(userId) == "number" then Players:GetPlayerByUserId(userId) else nil
			if targetPlayer and targetPlayer ~= player and ShipService.GetShip(targetPlayer) == targetShip
				and targetPlayer:GetAttribute("Alive") == true then
				if not ShipService.IsSpawnProtected(targetPlayer) then
					local oldHealth = targetPlayer:GetAttribute("Health")
					if typeof(oldHealth) == "number" and oldHealth > 0 then
						local hullDamage = PickupService.AbsorbShieldDamage(targetPlayer, PickupService.GetPrimaryDamage(player))
						local newHealth = math.max(0, oldHealth - hullDamage)
						ShipService.SetHealth(targetPlayer, newHealth)
						if fx then
							fx:FireClient(targetPlayer, if hullDamage > 0 then "HullHit" else "ShieldHit")
							fx:FireClient(player, "HitConfirm")
						end
						if newHealth <= 0 then
							local killed = ShipService.Eliminate(targetPlayer)
							if killed then
								ScoreService.RecordElimination(player, targetPlayer)
								if fx then fx:FireAllClients("Explosion", endpoint) end
							end
						end
					end
				end
			end
		end
	end
	recordStudioResult(player, nil, shotAt)
end

local function fireIfDue(player: Player, state: PrimaryWeaponState, now: number)
	if not state.held or state.mode ~= "Firing" or now < state.nextShotAt then return end
	local direction = state.lastAimDirection
	if not direction then
		stopFiring(player)
		return
	end
	local cooldown = PickupService.GetPrimaryCooldown(player)
	state.nextShotAt += cooldown
	if state.nextShotAt <= now then
		state.nextShotAt += (math.floor((now - state.nextShotAt) / cooldown) + 1) * cooldown
	end
	firePrimaryShot(player, direction, now)
end

local function onFirePrimary(player: Player, aimDirection: any)
	if aimDirection == nil then
		stopFiring(player)
		return
	end
	if not MatchService.IsActive() then
		stopFiring(player)
		reject(player, "match-not-active")
		return
	end
	if player:GetAttribute("Alive") ~= true then
		stopFiring(player)
		reject(player, "not-alive")
		return
	end
	if typeof(aimDirection) ~= "Vector3" or not FlightMath.IsFinite(aimDirection) then
		reject(player, "invalid-direction")
		return
	end
	local magnitude = aimDirection.Magnitude
	if magnitude < 0.9 or magnitude > 1.1 then
		reject(player, "invalid-magnitude")
		return
	end
	local direction = aimDirection.Unit
	local ship = ShipService.GetShip(player)
	local root = if ship then ship.PrimaryPart else nil
	if not ship or not root then
		reject(player, "missing-ship")
		return
	end
	if direction:Dot(root.CFrame.LookVector) < math.cos(math.rad(Config.MaxAimAngleDegrees)) then
		reject(player, "implausible-aim")
		return
	end
	local muzzle = root:FindFirstChild("PrimaryMuzzle")
	if not muzzle or not muzzle:IsA("Attachment") or not FlightMath.IsFinite(muzzle.WorldPosition) then
		reject(player, "invalid-muzzle")
		return
	end

	local now = Workspace:GetServerTimeNow()
	local state = getWeaponState(player)
	if now - state.lastAimUpdateAt < Config.PrimaryAimUpdateSeconds * 0.5 then return end
	state.lastAimUpdateAt = now
	state.lastAimDirection = direction
	advanceWeaponState(player, state, now)
	state.held = true
	if state.mode == "Ready" then beginFiring(player, state, now) end
	fireIfDue(player, state, now)
end
function CombatService.Start()
	assert(not started, "CombatService already started")
	started = true
	local firePrimary = getOrCreateRemote("FirePrimary")
	getOrCreateRemote("CombatFX")
	firePrimary.OnServerEvent:Connect(onFirePrimary)
	local function initializePlayer(player: Player)
		getWeaponState(player)
		player:GetAttributeChangedSignal("Alive"):Connect(function()
			if player:GetAttribute("Alive") ~= true then stopFiring(player) end
		end)
	end
	Players.PlayerAdded:Connect(initializePlayer)
	for _, player in Players:GetPlayers() do initializePlayer(player) end
	Players.PlayerRemoving:Connect(function(player)
		weaponStates[player] = nil
	end)
	RunService.Heartbeat:Connect(function()
		local now = Workspace:GetServerTimeNow()
		for player, state in weaponStates do
			advanceWeaponState(player, state, now)
			if state.held and (not MatchService.IsActive() or player:GetAttribute("Alive") ~= true
				or now - state.lastAimUpdateAt > 0.5) then
				stopFiring(player)
			else
				fireIfDue(player, state, now)
			end
		end
	end)
end

return CombatService
