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
	local title = label(gui, "Title", UDim2.fromOffset(22, 44), UDim2.fromOffset(400, 30), "PROJECT DESCENT  /  COMBAT SANDBOX")
	title.TextXAlignment = Enum.TextXAlignment.Left
	local healthText = label(gui, "Health", UDim2.fromOffset(22, 78), UDim2.fromOffset(210, 24), "HULL  100 / 100")
	healthText.TextXAlignment = Enum.TextXAlignment.Left
	local healthBack = Instance.new("Frame")
	healthBack.Name = "HealthBarBack"
	healthBack.Position = UDim2.fromOffset(22, 104)
	healthBack.Size = UDim2.fromOffset(210, 8)
	healthBack.BackgroundColor3 = Color3.fromRGB(32, 43, 56)
	healthBack.BorderSizePixel = 0
	healthBack.Parent = gui
	local healthFill = Instance.new("Frame")
	healthFill.Name = "HealthBarFill"
	healthFill.Size = UDim2.fromScale(1, 1)
	healthFill.BackgroundColor3 = Color3.fromRGB(88, 220, 180)
	healthFill.BorderSizePixel = 0
	healthFill.Parent = healthBack
	local status = label(gui, "Status", UDim2.new(0, 22, 1, -88), UDim2.new(1, -44, 0, 25), "Waiting for ship...")
	status.TextXAlignment = Enum.TextXAlignment.Left
	local controls = label(gui, "Controls", UDim2.new(0, 22, 1, -55), UDim2.new(1, -44, 0, 40), "WASD move  |  Space / Ctrl vertical  |  Mouse aim  |  LMB laser  |  Q / E roll  |  R reset  |  F cursor")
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
		local player = Players.LocalPlayer
		local health = player:GetAttribute("Health")
		local maxHealth = player:GetAttribute("MaxHealth")
		if typeof(health) == "number" and typeof(maxHealth) == "number" and maxHealth > 0 then
			local ratio = math.clamp(health / maxHealth, 0, 1)
			local protected = player:GetAttribute("SpawnProtected") == true
			healthText.Text = if ratio <= 0 then "HULL  DESTROYED"
				else ("HULL  %d / %d%s"):format(math.ceil(health), maxHealth, if protected then "  /  SPAWN SHIELD" else "")
			healthText.TextColor3 = if protected then Color3.fromRGB(112, 230, 255) else Color3.fromRGB(218, 239, 250)
			healthFill.Size = UDim2.fromScale(ratio, 1)
			healthFill.BackgroundColor3 = if ratio > 0.45 then Color3.fromRGB(88, 220, 180) else Color3.fromRGB(255, 164, 78)
		end
		if root then
			status.Text = ("SPEED  %02d studs/s   |   %s"):format(math.floor(root.AssemblyLinearVelocity.Magnitude + 0.5), if Input.IsCaptured() then "FLIGHT ACTIVE" else "CURSOR FREE — F TO FLY")
		elseif player:GetAttribute("Alive") == false then
			status.Text = "DESTROYED  |  respawning in 3 seconds"
		end
	end)
end

return HUDController
