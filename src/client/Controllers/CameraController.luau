--!strict
local RunService = game:GetService("RunService")
local Config = require(game.ReplicatedStorage.Shared.Config.FlightConfig)
local Flight = require(script.Parent.FlightController)
local CameraController = {}
local previousShip: Model? = nil
local smoothed: CFrame? = nil

function CameraController.Start()
	RunService:BindToRenderStep("DescentCamera", Enum.RenderPriority.Camera.Value + 1, function(dt)
		local ship = Flight.GetShip()
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		local camera = workspace.CurrentCamera
		if not root or not camera then return end
		camera.CameraType = Enum.CameraType.Scriptable
		camera.FieldOfView = Config.CameraFOV
		local desired = root.CFrame:PointToWorldSpace(Vector3.new(0, Config.CameraHeight, Config.CameraDistance))
		local params = RaycastParams.new()
		params.FilterType = Enum.RaycastFilterType.Exclude
		params.FilterDescendantsInstances = {ship :: Model}
		params.RespectCanCollide = true
		local hit = workspace:Spherecast(root.Position, 0.5, desired - root.Position, params)
		if hit then desired = root.Position + (desired - root.Position).Unit * math.max(0.2, hit.Distance - 0.2) end
		local target = CFrame.lookAt(desired, root.Position + root.CFrame.LookVector * 24, root.CFrame.UpVector)
		if previousShip ~= ship or not smoothed then smoothed = target; previousShip = ship end
		local nextFrame = (smoothed :: CFrame):Lerp(target, 1 - math.exp(-Config.CameraResponse * dt))
		-- Check the smoothed camera too so its lag cannot cross a wall.
		local smoothHit = workspace:Spherecast(root.Position, 0.5, nextFrame.Position - root.Position, params)
		if smoothHit then
			local position = root.Position + (nextFrame.Position - root.Position).Unit * math.max(0.2, smoothHit.Distance - 0.2)
			nextFrame = CFrame.new(position) * nextFrame.Rotation
		end
		smoothed = nextFrame
		camera.CFrame = nextFrame
		camera.Focus = root.CFrame
		local close = (nextFrame.Position - root.Position).Magnitude < Config.HullRadius + 0.5
		for _, descendant in (ship :: Model):GetDescendants() do
			if descendant:IsA("BasePart") then descendant.LocalTransparencyModifier = if close then 1 else 0 end
		end
	end)
end

return CameraController
