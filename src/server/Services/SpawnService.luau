--!strict
local CollectionService = game:GetService("CollectionService")
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Config = require(ReplicatedStorage.Shared.Config.SpawnConfig)
local Geometry = require(ReplicatedStorage.Shared.Math.ArenaGeometry)

local SpawnService = {}
local interior: Geometry.Interior? = nil
local indexedArena: Model? = nil
local previousMarkers: {[Player]: BasePart} = {}
local reservations: {[Player]: {position: Vector3, expires: number}} = {}

local function getSpawnMarkers(): {BasePart}
	local arena = workspace:FindFirstChild("Arena")
	assert(arena, "Arena is missing")
	local markers: {BasePart} = {}
	local priority = -math.huge
	for _, marker in CollectionService:GetTagged("FlightSpawn") do
		if not marker:IsA("BasePart") or not marker:IsDescendantOf(arena) then continue end
		local value = marker:GetAttribute("SpawnPriority")
		local candidate = if typeof(value) == "number" then value else 0
		if candidate > priority then table.clear(markers); priority = candidate end
		if candidate == priority then table.insert(markers, marker) end
	end
	table.sort(markers, function(a: BasePart, b: BasePart): boolean
		local ai = a:GetAttribute("SpawnIndex")
		local bi = b:GetAttribute("SpawnIndex")
		return (if typeof(ai) == "number" then ai else 999) < (if typeof(bi) == "number" then bi else 999)
	end)
	assert(markers[1], "Arena has no tagged FlightSpawn marker")
	local pvp = arena:FindFirstChild("PvPArena")
	if pvp and pvp:IsA("Model") then
		if indexedArena ~= pvp then interior = Geometry.BuildInterior(pvp); indexedArena = pvp end
		local volume = interior :: Geometry.Interior
		for _, marker in markers do
			if marker:IsDescendantOf(pvp) then
				assert(Geometry.Contains(volume, marker.Position, 3), "Blocked/outside spawn: " .. marker.Name)
			end
		end
	end
	return markers
end

function SpawnService.GetSpawn(): CFrame
	return getSpawnMarkers()[1].CFrame
end

function SpawnService.GetSpawnForPlayer(player: Player): CFrame
	local markers = getSpawnMarkers()
	local positions: {Vector3} = {}
	local present: {[Player]: boolean} = {}
	local ships = workspace:FindFirstChild("Ships")
	if ships then
		for _, ship in ships:GetChildren() do
			if not ship:IsA("Model") or not ship.PrimaryPart then continue end
			local userId = ship:GetAttribute("OwnerUserId")
			if userId == player.UserId then continue end
			local owner = if typeof(userId) == "number" then Players:GetPlayerByUserId(userId) else nil
			if owner and owner:GetAttribute("Alive") == true then table.insert(positions, ship.PrimaryPart.Position); present[owner] = true end
		end
	end
	local now = os.clock()
	for owner, reservation in reservations do
		if reservation.expires < now or owner.Parent ~= Players then
			reservations[owner] = nil
		elseif owner ~= player and not present[owner] then table.insert(positions, reservation.position) end
	end
	local params = RaycastParams.new()
	params.FilterType = Enum.RaycastFilterType.Include
	local arena = workspace:FindFirstChild("Arena")
	params.FilterDescendantsInstances = if arena then {arena} else {}
	params.RespectCanCollide = true
	local best = markers[1]
	local bestScore = -math.huge
	local bestDistance = 0
	local bestVisible = 0
	for _, marker in markers do
		local closest = 400
		local visible = 0
		for _, position in positions do
			local delta = position - marker.Position
			closest = math.min(closest, delta.Magnitude)
			if delta.Magnitude > 0.01 and not workspace:Raycast(marker.Position, delta, params) then visible += 1 end
		end
		local score = closest - visible * Config.VisibleEnemyPenalty
		if closest < Config.MinimumSpacing then score -= 10000 end
		if previousMarkers[player] == marker then score -= Config.RecentSpawnPenalty end
		if score > bestScore then best = marker; bestScore = score; bestDistance = closest; bestVisible = visible end
	end
	previousMarkers[player] = best
	reservations[player] = {position = best.Position, expires = now + Config.ReservationSeconds}
	player:SetAttribute("SelectedSpawnIndex", best:GetAttribute("SpawnIndex"))
	player:SetAttribute("SpawnNearestPilotDistance", bestDistance)
	player:SetAttribute("SpawnVisiblePilots", bestVisible)
	return best.CFrame
end

function SpawnService.ReleasePlayer(player: Player)
	previousMarkers[player] = nil
	reservations[player] = nil
end

return SpawnService
