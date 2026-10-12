--!strict
local RunService = game:GetService("RunService")
local Shared = game.ReplicatedStorage.Shared
local Config = require(Shared.Config.FlightConfig)
local Math = require(Shared.Math.FlightMath)
local Input = require(script.Parent.InputController)

local FlightController = {}
local current: Model? = nil
local angular = Vector3.zero
local filteredMouse = Vector3.zero
local started = false

function FlightController.GetShip(): Model?
	return current
end

function FlightController.Attach(ship: Model)
	current = ship
	angular = Vector3.zero
	filteredMouse = Vector3.zero
end

function FlightController.Start()
	assert(not started, "FlightController already started")
	started = true
	RunService.PreSimulation:Connect(function(dt)
		local ship = current
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		if not root then return end
		local force = root:FindFirstChild("FlightForce") :: VectorForce?
		local rotation = root:FindFirstChild("FlightRotation") :: AngularVelocity?
		if not force or not rotation then return end
		local frame = Input.Read(dt)
		local translation = Math.ClampMagnitude(frame.translation, 1)
		local desired = root.CFrame:VectorToWorldSpace(translation * Config.MaxSpeed)
		local velocity = root.AssemblyLinearVelocity
		local idle = translation.Magnitude < 0.01
		local response = if idle then Config.IdleDamping else Config.VelocityResponse
		local acceleration = (desired - velocity) * response
		local braking = idle or desired:Dot(velocity) < 0 or velocity.Magnitude > Config.MaxSpeed
		acceleration = Math.ClampMagnitude(acceleration, if braking then Config.BrakeAcceleration else Config.Acceleration)
		force.Force = acceleration * root.AssemblyMass
		local targetMouse = Vector3.new(frame.rotation.X, frame.rotation.Y, 0)
		filteredMouse = filteredMouse:Lerp(targetMouse, 1 - math.exp(-Config.MouseResponse * math.min(dt, 0.1)))
		local targetAngular = Math.ClampMagnitude(Vector3.new(filteredMouse.X, filteredMouse.Y, frame.rotation.Z), Config.MaxAngularSpeed)
		angular = Math.Approach(angular, targetAngular, Config.AngularAcceleration * math.min(dt, 0.1))
		rotation.AngularVelocity = root.CFrame:VectorToWorldSpace(angular)
		-- Physical sphere hull handles contact. A short sweep removes inward
		-- velocity before fast contacts; retain tangent motion for wall sliding.
		local travel = velocity * math.min(dt, 0.1)
		if travel.Magnitude > 0.001 then
			local params = RaycastParams.new()
			params.FilterType = Enum.RaycastFilterType.Exclude
			params.FilterDescendantsInstances = {ship :: Model}
			params.RespectCanCollide = true
			local hit = workspace:Spherecast(root.Position, Config.HullRadius - Config.CollisionSkin, travel, params)
			if hit and hit.Distance <= travel.Magnitude then
				local inward = velocity:Dot(hit.Normal)
				if inward < 0 then root.AssemblyLinearVelocity = velocity - hit.Normal * inward end
			end
		end
	end)
end

return FlightController
