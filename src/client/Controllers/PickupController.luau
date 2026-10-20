--!strict

local CollectionService = game:GetService("CollectionService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")

local PickupConfig = require(ReplicatedStorage.Shared.Config.PickupConfig)
local Flight = require(script.Parent.FlightController)

local PickupController = {}
local started = false
local nextRequestAt: {[number]: number} = {}

function PickupController.Start()
	assert(not started, "PickupController already started")
	started = true
	local collectPickup = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("CollectPickup") :: RemoteEvent
	local elapsed = 0
	RunService.Heartbeat:Connect(function(dt: number)
		elapsed += dt
		if elapsed < 0.2 then return end
		elapsed = 0

		local ship = Flight.GetVisualShip()
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		if not root then return end
		local now = os.clock()
		for _, instance in CollectionService:GetTagged(PickupConfig.ActiveTag) do
			if not instance:IsA("BasePart") or not instance:IsDescendantOf(workspace) then continue end
			local index = instance:GetAttribute("PickupIndex")
			if typeof(index) ~= "number" or index % 1 ~= 0 then continue end
			if (root.Position - instance.Position).Magnitude > PickupConfig.CollectRadius + 2 then continue end
			if now < (nextRequestAt[index] or 0) then continue end

			nextRequestAt[index] = now + 0.8
			collectPickup:FireServer(index)
		end
	end)
end

return PickupController
