--!strict
-- Install only into the running local client's PlayerScripts, never StarterPlayer.
local player=game.Players.LocalPlayer
local controllers=player.PlayerScripts.Controllers
local UI=require(controllers.UIState)
local Input=require(controllers.InputController)
local Http=game:GetService("HttpService")
local function record()
	local gui=player.PlayerGui:FindFirstChild("Hangar")
	player:SetAttribute("HangarAcceptanceState",Http:JSONEncode({
		state=UI.Get(),captured=Input.IsCaptured(),inside=player:GetAttribute("InHangar"),
		hangar=gui and (gui :: ScreenGui).Enabled,
		flightHUD=(player.PlayerGui.FlightHUD :: ScreenGui).Enabled,
		matchHUD=(player.PlayerGui.MatchHUD :: ScreenGui).Enabled,
	}))
end
UI.Changed:Connect(function() task.defer(record) end)
player:GetAttributeChangedSignal("InHangar"):Connect(function() task.defer(record) end)
game:GetService("RunService").Heartbeat:Connect(record)
record()
