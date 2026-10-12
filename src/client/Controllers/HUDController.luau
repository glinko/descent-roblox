--!strict
local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local Flight = require(script.Parent.FlightController)
local Input = require(script.Parent.InputController)
local HUDController = {}

local function label(parent: Instance, name: string, position: UDim2, size: UDim2, text: string): TextLabel
	local result = Instance.new("TextLabel")
	result.Name = name
	result.Position = position
	result.Size = size
	result.BackgroundTransparency = 1
	result.TextColor3 = Color3.fromRGB(218, 239, 250)
	result.TextStrokeTransparency = 0.4
	result.Font = Enum.Font.GothamMedium
	result.TextSize = 15
	result.Text = text
	result.Parent = parent
	return result
end

function HUDController.Start(respawn: () -> ())
	game:GetService("StarterGui"):SetCoreGuiEnabled(Enum.CoreGuiType.PlayerList, false)
	local gui = Instance.new("ScreenGui")
	gui.Name = "FlightHUD"
	gui.ResetOnSpawn = false
	gui.IgnoreGuiInset = true
	gui.DisplayOrder = 10
	gui.Parent = Players.LocalPlayer:WaitForChild("PlayerGui")
	local crosshair = label(gui, "Crosshair", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(30, 30), "+")
	crosshair.AnchorPoint = Vector2.new(0.5, 0.5)
	crosshair.TextSize = 26
	local title = label(gui, "Title", UDim2.fromOffset(22, 44), UDim2.fromOffset(400, 30), "PROJECT DESCENT  /  FLIGHT SANDBOX")
	title.TextXAlignment = Enum.TextXAlignment.Left
	local status = label(gui, "Status", UDim2.new(0, 22, 1, -88), UDim2.new(1, -44, 0, 25), "Waiting for ship...")
	status.TextXAlignment = Enum.TextXAlignment.Left
	local controls = label(gui, "Controls", UDim2.new(0, 22, 1, -55), UDim2.new(1, -44, 0, 40), "WASD move  |  Space / Ctrl vertical  |  Mouse aim  |  Q / E roll  |  R reset  |  F cursor")
	controls.TextSize = 13
	controls.TextXAlignment = Enum.TextXAlignment.Left
	controls.TextWrapped = true
	local button = Instance.new("TextButton")
	button.Name = "Respawn"
	button.Position = UDim2.new(1, -130, 0, 45)
	button.Size = UDim2.fromOffset(108, 30)
	button.BackgroundColor3 = Color3.fromRGB(28, 43, 57)
	button.TextColor3 = Color3.fromRGB(220, 240, 250)
	button.Font = Enum.Font.GothamMedium
	button.TextSize = 13
	button.Text = "RESET / R"
	button.Parent = gui
	button.Activated:Connect(respawn)
	RunService.RenderStepped:Connect(function()
		local ship = Flight.GetShip()
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		if root then
			status.Text = ("SPEED  %02d studs/s   |   %s"):format(math.floor(root.AssemblyLinearVelocity.Magnitude + 0.5), if Input.IsCaptured() then "FLIGHT ACTIVE" else "CURSOR FREE — F TO FLY")
		end
	end)
end

return HUDController
