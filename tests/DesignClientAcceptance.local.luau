--!strict
-- Temporary StudioTestService fixture; install only for the design acceptance run.
local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
if not RunService:IsStudio() then return end
local player = Players.LocalPlayer
local controllers = player.PlayerScripts:WaitForChild("Controllers")
local Input = require(controllers:WaitForChild("InputController"))
local UIState = require(controllers:WaitForChild("UIState"))
local Settings = require(controllers:WaitForChild("PilotSettings"))
local Flight = require(controllers:WaitForChild("FlightController"))
local remote = game.ReplicatedStorage:WaitForChild("DesignTestReport", 75) :: RemoteEvent?
if not remote then return end
player.PlayerGui:WaitForChild("FlightBriefing", 60)
local startupDeadline = os.clock() + 60
while not Flight.GetAuthoritativeShip() and os.clock() < startupDeadline do task.wait(0.1) end
assert(Flight.GetAuthoritativeShip(), "Client ship did not attach")
UIState.Open(nil)
Settings.Set("FOV", 90); Settings.Set("Sensitivity", 1.2); Settings.Set("UIScale", 1.05)
Settings.Set("ReducedFlashes", 1)
task.wait(0.2)
remote:FireServer({ready = true})
local frames = 0; local elapsed = 0
local fired = false
local reported = false
local debugAt = 0
local collectedIndex = 0
local requestAt = 0
RunService.Heartbeat:Connect(function(dt)
	frames += 1; elapsed += dt
	local stage = workspace:GetAttribute("DesignTestStage")
	local owner = workspace:GetAttribute("DesignTestPilot")
	local ship = Flight.GetAuthoritativeShip()
	local root = if ship then ship.PrimaryPart else nil
	local target = workspace:GetAttribute("DesignTestGoal")
	local pickupIndex = workspace:GetAttribute("DesignTestPickupIndex")
	if stage ~= "Report" and os.clock() >= debugAt then
		debugAt = os.clock() + 0.5
		remote:FireServer({ready = true, stage = stage, owner = owner, id = player.UserId, index = pickupIndex,
			position = if root then tostring(root.Position) else "No root", goal = tostring(target)})
	end
	if stage == "Pickup" and player:GetAttribute("DesignTestRole") == "Pilot" and typeof(pickupIndex) == "number" and os.clock() >= requestAt then
		requestAt = os.clock() + 0.3
		collectedIndex = pickupIndex
		game.ReplicatedStorage.Remotes.CollectPickup:FireServer(pickupIndex)
	end
	if owner == player.UserId and stage == "Fly" and root and typeof(target) == "Vector3" then
		local delta = root.CFrame:VectorToObjectSpace(target - root.Position)
		Input.SetStudioOverride({translation = if delta.Magnitude > 0.1 then delta.Unit * math.min(delta.Magnitude / 8, 1) else Vector3.zero, rotation = Vector3.zero})
	else
		Input.SetStudioOverride({translation = Vector3.zero, rotation = Vector3.zero})
	end
	if stage == "Shot" and player:GetAttribute("DesignTestRole") == "Pilot" and not fired then
		fired = true
		local fire = game.ReplicatedStorage.Remotes.FirePrimary
		fire:FireServer(Vector3.xAxis); fire:FireServer()
	end
	if stage == "Report" and not reported then
		reported = true
		local clipped = {}
		for _, gui in player.PlayerGui:GetChildren() do
			if gui:IsA("ScreenGui") and gui.Enabled then
				for _, label in gui:GetDescendants() do
					if label:IsA("TextLabel") and label.Visible and not label.TextFits then table.insert(clipped, label.Name) end
				end
			end
		end
		remote:FireServer({fov = workspace.CurrentCamera.FieldOfView, sensitivity = Settings.Get("Sensitivity"),
			uiScale = Settings.Get("UIScale"), reducedFlashes = Settings.Get("ReducedFlashes"), clipped = clipped,
			averageHeartbeatRate = frames / math.max(0.001, elapsed)})
	end
end)
