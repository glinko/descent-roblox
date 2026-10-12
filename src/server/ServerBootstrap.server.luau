--!strict

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local shared = ReplicatedStorage:WaitForChild("Shared")
local configFolder = shared:WaitForChild("Config")
local ProjectConfig = require(configFolder:WaitForChild("ProjectConfig"))

if ProjectConfig.GameplayEnabled then
	require(script.Parent.Services.ScoreService).Start()
	require(script.Parent.Services.FlightService).Start()
	require(script.Parent.Services.ShipService).Start()
	require(script.Parent.Services.MatchService).Start()
	require(script.Parent.Services.PickupService).Start()
	require(script.Parent.Services.CombatService).Start()
end
print(("[Project Descent] %s server ready"):format(ProjectConfig.Milestone))
