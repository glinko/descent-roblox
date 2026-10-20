--!strict
local RunService = game:GetService("RunService")
local Config = require(game.ReplicatedStorage.Shared.Config.FlightConfig)
local Flight = require(script.Parent.FlightController)
local PilotSettings = require(script.Parent.PilotSettings)
local CameraController = {}
local previousShip: Model? = nil
local smoothed: CFrame? = nil
local cameraParams = RaycastParams.new()
cameraParams.FilterType = Enum.RaycastFilterType.Exclude
cameraParams.RespectCanCollide = true
local visibleParts: {BasePart} = {}
local previousClose: boolean? = nil

local function setShip(ship: Model)
	previousShip = ship
	smoothed = nil
	previousClose = nil
	table.clear(visibleParts)
	for _, descendant in ship:GetDescendants() do
		if descendant:IsA("BasePart") then table.insert(visibleParts, descendant) end
	end
	local authoritative = Flight.GetAuthoritativeShip()
	cameraParams.FilterDescendantsInstances = if authoritative and authoritative ~= ship
		then {ship, authoritative} else {ship}
end

function CameraController.Start()
	RunService:BindToRenderStep("DescentCamera", Enum.RenderPriority.Camera.Value + 1, function(dt)
		local ship = Flight.GetVisualShip()
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		local camera = workspace.CurrentCamera
		if not root or not camera then return end
		camera.CameraType = Enum.CameraType.Scriptable
		camera.FieldOfView = PilotSettings.Get("FOV")
		local desired = root.CFrame:PointToWorldSpace(Vector3.new(0, Config.CameraHeight, Config.CameraDistance))
		if previousShip ~= ship then setShip(ship :: Model) end
		local hit = workspace:Spherecast(root.Position, 0.5, desired - root.Position, cameraParams)
		if hit then desired = root.Position + (desired - root.Position).Unit * math.max(0.2, hit.Distance - 0.2) end
		local target = CFrame.lookAt(desired, root.Position + root.CFrame.LookVector * 24, root.CFrame.UpVector)
		if previousShip ~= ship or not smoothed then smoothed = target; previousShip = ship end
		local nextFrame = (smoothed :: CFrame):Lerp(target, 1 - math.exp(-Config.CameraResponse * dt))
		-- Check the smoothed camera too so its lag cannot cross a wall.
		local smoothHit = workspace:Spherecast(root.Position, 0.5, nextFrame.Position - root.Position, cameraParams)
		if smoothHit then
			local position = root.Position + (nextFrame.Position - root.Position).Unit * math.max(0.2, smoothHit.Distance - 0.2)
			nextFrame = CFrame.new(position) * nextFrame.Rotation
		end
		smoothed = nextFrame
		camera.CFrame = nextFrame
		camera.Focus = root.CFrame
		local close = (nextFrame.Position - root.Position).Magnitude < Config.HullRadius + 0.5
		if previousClose ~= close then
			previousClose = close
			for _, part in visibleParts do
				if part.Parent then part.LocalTransparencyModifier = if close then 1 else 0 end
			end
		end
	end)
end

return CameraController
