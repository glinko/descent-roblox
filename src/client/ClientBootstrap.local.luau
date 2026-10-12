--!strict

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local shared = ReplicatedStorage:WaitForChild("Shared")
local configFolder = shared:WaitForChild("Config")
local ProjectConfig = require(configFolder:WaitForChild("ProjectConfig"))

print(("[Project Descent] M0 client ready (%s)"):format(ProjectConfig.Milestone))
