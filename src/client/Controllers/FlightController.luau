--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")

local FlightConfig = require(ReplicatedStorage.Shared.Config.FlightConfig)
local NetworkConfig = require(ReplicatedStorage.Shared.Config.MultiplayerConfig)
local FlightMath = require(ReplicatedStorage.Shared.Math.FlightMath)
local InputController = require(script.Parent.InputController)

local FlightController = {}
local current: Model? = nil
local remote: UnreliableRemoteEvent? = nil
local sendSequence = 0
local sendElapsed = 0
local sampledElapsed = 0
local sampledRotation = Vector3.zero
local latestTranslation = Vector3.zero
local started = false

function FlightController.GetShip(): Model?
	return current
end

function FlightController.Attach(ship: Model)
	current = ship
	sendElapsed = 0
	sampledElapsed = 0
	sampledRotation = Vector3.zero
	latestTranslation = Vector3.zero
end

function FlightController.Start()
	assert(not started, "FlightController already started")
	started = true
	remote = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("ShipInput") :: UnreliableRemoteEvent
	RunService.PreSimulation:Connect(function(dt)
		local safeDt = math.min(dt, 0.1)
		local frame = InputController.Read(dt)
		local ship = current
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		if not root or Players.LocalPlayer:GetAttribute("Alive") ~= true then
			sendElapsed = 0
			sampledElapsed = 0
			sampledRotation = Vector3.zero
			latestTranslation = Vector3.zero
			return
		end

		latestTranslation = FlightMath.ClampMagnitude(frame.translation, 1)
		local rotationLimit = FlightConfig.MaxAngularSpeed * NetworkConfig.MaxRotationInputMultiplier
		sampledRotation += FlightMath.ClampMagnitude(frame.rotation, rotationLimit) * safeDt
		sampledElapsed += safeDt
		sendElapsed += safeDt
		if sendElapsed < 1 / NetworkConfig.InputSendRate then return end

		local flightInput = remote
		if flightInput then
			sendSequence += 1
			local rotation = if sampledElapsed > 0 then sampledRotation / sampledElapsed else Vector3.zero
			flightInput:FireServer(sendSequence, latestTranslation, rotation)
		end
		sendElapsed = 0
		sampledElapsed = 0
		sampledRotation = Vector3.zero
	end)
end

return FlightController
