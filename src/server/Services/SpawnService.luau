--!strict

local CollectionService = game:GetService("CollectionService")
local CombatConfig = require(game:GetService("ReplicatedStorage").Shared.Config.CombatConfig)

local SpawnService = {}
local slots: {[Player]: number} = {}
local slotOwners: {[number]: Player} = {}

local function getSpawnMarkers(): {BasePart}
	local arena = workspace:FindFirstChild("Arena")
	if not arena then return {} end

	local markers: {BasePart} = {}
	local bestPriority = -math.huge
	for _, marker in CollectionService:GetTagged("FlightSpawn") do
		if not marker:IsA("BasePart") or not marker:IsDescendantOf(arena) then continue end
		local rawPriority = marker:GetAttribute("SpawnPriority")
		local priority = if typeof(rawPriority) == "number" then rawPriority else 0
		if priority > bestPriority then
			table.clear(markers)
			bestPriority = priority
		end
		if priority == bestPriority then table.insert(markers, marker) end
	end

	table.sort(markers, function(a: BasePart, b: BasePart): boolean
		local aIndex = a:GetAttribute("SpawnIndex")
		local bIndex = b:GetAttribute("SpawnIndex")
		local aOrder = if typeof(aIndex) == "number" then aIndex else math.huge
		local bOrder = if typeof(bIndex) == "number" then bIndex else math.huge
		if aOrder ~= bOrder then return aOrder < bOrder end
		return a:GetFullName() < b:GetFullName()
	end)
	return markers
end

function SpawnService.GetSpawn(): CFrame
	local markers = getSpawnMarkers()
	if markers[1] then return markers[1].CFrame end
	error("Arena has no tagged FlightSpawn marker")
end

function SpawnService.GetSpawnForPlayer(player: Player): CFrame
	local marker = SpawnService.GetSpawn()
	local index = slots[player]
	if not index then
		for candidate = 1, 8 do
			if not slotOwners[candidate] then
				index = candidate
				slots[player] = candidate
				slotOwners[candidate] = player
				break
			end
		end
	end

	local markers = getSpawnMarkers()
	if #markers > 1 and index then
		return markers[((index - 1) % #markers) + 1].CFrame
	end
	if not index or index == 1 then return marker end

	local angle = ((index - 2) / 7) * math.pi * 2
	local direction = marker.LookVector * math.cos(angle) + marker.RightVector * math.sin(angle)
	local position = marker.Position + direction * CombatConfig.SpawnSpacing
	return CFrame.lookAt(position, marker.Position, marker.UpVector)
end

function SpawnService.ReleasePlayer(player: Player)
	local slot = slots[player]
	if slot then slotOwners[slot] = nil end
	slots[player] = nil
end

return SpawnService
