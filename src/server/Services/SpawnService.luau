--!strict
local CollectionService = game:GetService("CollectionService")
local SpawnService = {}

function SpawnService.GetSpawn(): CFrame
	for _, marker in CollectionService:GetTagged("FlightSpawn") do
		if marker:IsA("BasePart") and marker:IsDescendantOf(workspace.Arena) then
			return marker.CFrame
		end
	end
	error("Flight Sandbox has no FlightSpawn marker")
end

return SpawnService
