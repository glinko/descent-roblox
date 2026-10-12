--!strict
local CollectionService = game:GetService("CollectionService")
local CombatConfig = require(game:GetService("ReplicatedStorage").Shared.Config.CombatConfig)
local SpawnService = {}
local slots: {[Player]: number} = {}
local slotOwners: {[number]: Player} = {}

function SpawnService.GetSpawn(): CFrame
	for _, marker in CollectionService:GetTagged("FlightSpawn") do
		if marker:IsA("BasePart") and marker:IsDescendantOf(workspace.Arena) then
			return marker.CFrame
		end
	end
	error("Flight Sandbox has no FlightSpawn marker")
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
