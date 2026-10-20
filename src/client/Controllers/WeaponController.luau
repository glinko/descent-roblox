--!strict

local UserInputService = game:GetService("UserInputService")
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Workspace = game:GetService("Workspace")
local CombatConfig = require(ReplicatedStorage.Shared.Config.CombatConfig)
local PickupConfig = require(ReplicatedStorage.Shared.Config.PickupConfig)
local Input = require(script.Parent.InputController)
local Flight = require(script.Parent.FlightController)

type DrawLaser = (origin: Vector3, endpoint: Vector3) -> ()

local WeaponController = {}
local started = false

function WeaponController.Start(firePrimary: RemoteEvent, drawLaser: DrawLaser)
	assert(not started, "WeaponController already started")
	started = true
	local player = Players.LocalPlayer
	local firing = false
	local aimAccumulator = 0
	local nextPredictedShotAt = 0
	local cachedShip: Model? = nil
	local raycastParams = RaycastParams.new()
	raycastParams.FilterType = Enum.RaycastFilterType.Exclude
	raycastParams.RespectCanCollide = true

	local function sendAim()
		local camera = Workspace.CurrentCamera
		if camera then firePrimary:FireServer(camera.CFrame.LookVector) end
	end

	local function fireCooldown(): number
		local rapidExpiresAt = player:GetAttribute("RapidFireExpiresAt")
		if typeof(rapidExpiresAt) == "number" and rapidExpiresAt > Workspace:GetServerTimeNow() then
			return PickupConfig.RapidFireCooldown
		end
		return CombatConfig.PrimaryCooldown
	end

	local function predictionAllowed(): boolean
		if player:GetAttribute("Alive") ~= true then return false end
		local phase = Workspace:GetAttribute("MatchPhase")
		if phase ~= "Active" and phase ~= "Warning" and phase ~= "Escape" then return false end
		local mode = player:GetAttribute("PrimaryWeaponState")
		if mode == "Overheated" then return false end
		if mode == "Firing" then
			local startedAt = player:GetAttribute("PrimaryStateStartedAt")
			local duration = player:GetAttribute("PrimaryStateDuration")
			if typeof(startedAt) == "number"
				and typeof(duration) == "number"
				and Workspace:GetServerTimeNow() - startedAt >= duration then
				return false
			end
		end
		return mode == nil or mode == "Ready" or mode == "Firing" or mode == "Cooling"
	end

	local function drawPredictedShot()
		local ship = Flight.GetVisualShip()
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		local camera = Workspace.CurrentCamera
		local muzzle = if root then root:FindFirstChild("PrimaryMuzzle") else nil
		if not ship or not root or not camera or not muzzle or not muzzle:IsA("Attachment") then return end
		if cachedShip ~= ship then
			cachedShip = ship
			local authoritativeShip = Flight.GetAuthoritativeShip()
			raycastParams.FilterDescendantsInstances = if authoritativeShip and authoritativeShip ~= ship
				then {ship, authoritativeShip} else {ship}
		end
		local origin = muzzle.WorldPosition
		local direction = camera.CFrame.LookVector
		local result = Workspace:Raycast(origin, direction * CombatConfig.PrimaryRange, raycastParams)
		drawLaser(origin, if result then result.Position else origin + direction * CombatConfig.PrimaryRange)
	end

	local function tryPredictedShot(now: number)
		if not firing or now < nextPredictedShotAt then return end
		if predictionAllowed() then
			drawPredictedShot()
			nextPredictedShotAt = now + fireCooldown()
		else
			-- Only a full overheat locks firing; ordinary cooling can be interrupted.
			nextPredictedShotAt = now + 0.05
		end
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
		tryPredictedShot(os.clock())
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
		tryPredictedShot(os.clock())
	end)
end

return WeaponController
