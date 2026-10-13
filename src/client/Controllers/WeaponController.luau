--!strict

local UserInputService = game:GetService("UserInputService")
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local CombatConfig = require(ReplicatedStorage.Shared.Config.CombatConfig)
local Input = require(script.Parent.InputController)

local WeaponController = {}
local started = false

function WeaponController.Start(firePrimary: RemoteEvent)
	assert(not started, "WeaponController already started")
	started = true
	local player = Players.LocalPlayer
	local firing = false
	local aimAccumulator = 0

	local function sendAim()
		local camera = workspace.CurrentCamera
		if camera then firePrimary:FireServer(camera.CFrame.LookVector) end
	end

	local function stopFiring()
		if not firing then return end
		firing = false
		aimAccumulator = 0
		firePrimary:FireServer()
	end

	UserInputService.InputBegan:Connect(function(input, processed)
		if processed or input.UserInputType ~= Enum.UserInputType.MouseButton1 or not Input.IsCaptured() then return end
		if firing then return end
		firing = true
		aimAccumulator = 0
		sendAim()
	end)
	UserInputService.InputEnded:Connect(function(input)
		if input.UserInputType == Enum.UserInputType.MouseButton1 then stopFiring() end
	end)
	UserInputService.WindowFocusReleased:Connect(stopFiring)
	player:GetAttributeChangedSignal("Alive"):Connect(function()
		if player:GetAttribute("Alive") ~= true then stopFiring() end
	end)

	RunService.Heartbeat:Connect(function(deltaTime)
		if not firing then return end
		if not Input.IsCaptured() then
			stopFiring()
			return
		end

		aimAccumulator += deltaTime
		if aimAccumulator >= CombatConfig.PrimaryAimUpdateSeconds then
			aimAccumulator %= CombatConfig.PrimaryAimUpdateSeconds
			sendAim()
		end
	end)
end

return WeaponController
