--!strict
local Config = require(game:GetService("ReplicatedStorage").Shared.Config.FlightConfig)
local changed = Instance.new("BindableEvent")
local values: {[string]: number} = {Sensitivity = 1, FOV = Config.CameraFOV, UIScale = 1, ReducedFlashes = 0}
local limits = {Sensitivity = {0.3, 2.5}, FOV = {60, 105}, UIScale = {0.85, 1.25}, ReducedFlashes = {0, 1}}
local Settings = {Changed = changed.Event}
function Settings.Get(name: string): number
	return values[name] or 0
end
function Settings.Set(name: string, value: number)
	local range = (limits :: {[string]: {number}})[name]
	assert(range, "Unknown pilot setting")
	values[name] = math.clamp(value, range[1], range[2]); changed:Fire(name, values[name])
end
return Settings
