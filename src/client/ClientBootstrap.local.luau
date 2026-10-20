--!strict

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local shared = ReplicatedStorage:WaitForChild("Shared")
local configFolder = shared:WaitForChild("Config")
local ProjectConfig = require(configFolder:WaitForChild("ProjectConfig"))

if ProjectConfig.GameplayEnabled then
	local Players = game:GetService("Players")
	local StarterGui = game:GetService("StarterGui")
	local player = Players.LocalPlayer
	local controllers = script.Parent:WaitForChild("Controllers")
	local Input = require(controllers:WaitForChild("InputController"))
	local Flight = require(controllers:WaitForChild("FlightController"))
	local Camera = require(controllers:WaitForChild("CameraController"))
	local HUD = require(controllers:WaitForChild("HUDController"))
	local MatchHUD = require(controllers:WaitForChild("MatchHUDController"))
	local Tutorial = require(controllers:WaitForChild("TutorialController"))
	local Weapon = require(controllers:WaitForChild("WeaponController"))
	local CombatFX = require(controllers:WaitForChild("CombatFXController"))
	local Audio = require(controllers:WaitForChild("AudioController"))
	local EngineFX = require(controllers:WaitForChild("EngineFXController"))
	local Destruction = require(controllers:WaitForChild("ShipDestructionController"))
	local Pickups = require(controllers:WaitForChild("PickupController"))
	local Settings = require(controllers:WaitForChild("SettingsController"))
	local Credits = require(controllers:WaitForChild("CreditsController"))
	local Navigation = require(controllers:WaitForChild("NavigationController"))
	local UIState = require(controllers:WaitForChild("UIState"))
	local Hangar = require(controllers:WaitForChild("HangarController"))
	local reset = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("SandboxRespawn") :: RemoteEvent
	local firePrimary = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("FirePrimary") :: RemoteEvent
	local combatFX = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("CombatFX") :: RemoteEvent
	local laserFX = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("LaserFX") :: UnreliableRemoteEvent
	local function respawn() reset:FireServer() end
	Input.Start(respawn)
	UIState.Changed:Connect(function() Input.SetBlocked(UIState.Get() ~= nil) end)
	Flight.Start()
	Camera.Start()
	HUD.Start(respawn)
	MatchHUD.Start()
	Settings.Start()
	Credits.Start()
	Tutorial.Start()
	Navigation.Start()
	CombatFX.Start(combatFX, laserFX)
	Destruction.Start()
	Audio.Start(combatFX)
	EngineFX.Start()
	Weapon.Start(firePrimary, function(origin, endpoint) CombatFX.DrawPredictedLaser(origin, endpoint); Audio.PlayLocalShot() end)
	Pickups.Start()
	Hangar.Start()
	local ships = workspace:WaitForChild("Ships")
	local function added(ship: Instance)
		if not ship:IsA("Model") then return end
		-- Model arrival can precede its replicated attributes. Never block the
		-- ChildAdded handler, and do not miss ownership arriving a frame later.
		task.spawn(function()
			for _ = 1, 100 do
				if not ship.Parent then return end
				if ship:GetAttribute("OwnerUserId") ~= nil then break end
				task.wait(0.05)
			end
			if ship:GetAttribute("OwnerUserId") ~= player.UserId then return end
			if not ship:WaitForChild("Root", 10) then return end
			Flight.Attach(ship)
		end)
	end
	ships.ChildAdded:Connect(added)
	for _, ship in ships:GetChildren() do added(ship) end
	local resetCallback = Instance.new("BindableEvent")
	resetCallback.Name = "ResetShipCallback"
	resetCallback.Parent = script
	resetCallback.Event:Connect(respawn)
	task.spawn(function()
		for _ = 1, 30 do
			if pcall(function() StarterGui:SetCore("ResetButtonCallback", resetCallback) end) then return end
			task.wait(0.2)
		end
		warn("[Project Descent] Roblox reset menu unavailable; use R or RESET button")
	end)
end
print(("[Project Descent] %s client ready"):format(ProjectConfig.Milestone))
