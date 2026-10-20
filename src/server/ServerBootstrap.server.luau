--!strict

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local shared = ReplicatedStorage:WaitForChild("Shared")
local configFolder = shared:WaitForChild("Config")
local ProjectConfig = require(configFolder:WaitForChild("ProjectConfig"))

if ProjectConfig.GameplayEnabled then
	require(script.Parent.Services.ShipDestructionService).Start()
	require(script.Parent.Services.HangarService).PrepareNetwork()
	require(script.Parent.Services.ScoreService).Start()
	require(script.Parent.Services.FlightService).Start()
	-- Publish fire/FX remotes before any scene validation can yield during initial spawn.
	require(script.Parent.Services.CombatService).Start()
	-- Expose presentation remotes before async mesh baking can delay scene readiness.
	require(script.Parent.Services.ShipService).PrepareNetwork()
	for _, spec in {{"MatchState", "RemoteEvent"}, {"GetMatchState", "RemoteFunction"}, {"PickupFeedback", "RemoteEvent"}, {"CollectPickup", "RemoteEvent"}} do
		if not ReplicatedStorage.Remotes:FindFirstChild(spec[1]) then
			local remote = Instance.new(spec[2])
			remote.Name = spec[1]; remote.Parent = ReplicatedStorage.Remotes
		end
	end
	require(script.Parent.Services.AssetVisualService).Start()
	require(script.Parent.Services.FleetVisualService).Start()
	require(script.Parent.Services.HangarService).BuildAssets()
	require(script.Parent.Services.DestructionAssetService).Start()
	require(script.Parent.Services.StationTextureService).Start()
	require(script.Parent.Services.ReactorVisualService).Start()
	require(script.Parent.Services.ShipService).Start()
	require(script.Parent.Services.MatchService).Start()
	require(script.Parent.Services.PickupService).Start()
	require(script.Parent.Services.HangarService).Start()
end
print(("[Project Descent] %s server ready"):format(ProjectConfig.Milestone))
