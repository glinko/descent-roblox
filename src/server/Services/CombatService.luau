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
local lastShotAt: {[Player]: number} = {}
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

local function recordStudioResult(player: Player, reason: string?)
	if not RunService:IsStudio() then return end
	if reason then
		player:SetAttribute("M2RejectedShots", (player:GetAttribute("M2RejectedShots") or 0) + 1)
		player:SetAttribute("M2LastShotRejection", reason)
	else
		player:SetAttribute("M2AcceptedShots", (player:GetAttribute("M2AcceptedShots") or 0) + 1)
		player:SetAttribute("M2LastShotRejection", nil)
	end
end

local function reject(player: Player, reason: string)
	recordStudioResult(player, reason)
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

local function onFirePrimary(player: Player, aimDirection: any)
	if not MatchService.IsActive() then
		reject(player, "match-not-active")
		return
	end
	if player:GetAttribute("Alive") ~= true then
		reject(player, "not-alive")
		return
	end

	local now = os.clock()
	if now - (lastShotAt[player] or -math.huge) < PickupService.GetPrimaryCooldown(player) then
		reject(player, "cooldown")
		return
	end
	lastShotAt[player] = now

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
	if not ship or not root or player:GetAttribute("Alive") ~= true then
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
	recordStudioResult(player, nil)
end

function CombatService.Start()
	assert(not started, "CombatService already started")
	started = true
	local firePrimary = getOrCreateRemote("FirePrimary")
	getOrCreateRemote("CombatFX")
	firePrimary.OnServerEvent:Connect(onFirePrimary)
	Players.PlayerRemoving:Connect(function(player)
		lastShotAt[player] = nil
	end)
end

return CombatService
