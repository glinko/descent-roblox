--!strict

local Players = game:GetService("Players")
local UserInputService = game:GetService("UserInputService")

local TutorialController = {}
local started = false

local function makeLabel(parent: Instance, name: string, position: UDim2, size: UDim2, text: string, textSize: number): TextLabel
	local result = Instance.new("TextLabel")
	result.Name = name
	result.Position = position
	result.Size = size
	result.BackgroundTransparency = 1
	result.TextColor3 = Color3.fromRGB(226, 241, 250)
	result.TextStrokeColor3 = Color3.fromRGB(5, 11, 18)
	result.TextStrokeTransparency = 0.72
	result.Font = Enum.Font.GothamMedium
	result.TextSize = textSize
	result.Text = text
	result.TextWrapped = true
	result.TextXAlignment = Enum.TextXAlignment.Left
	result.Parent = parent
	return result
end

function TutorialController.Start(setInputBlocked: (boolean) -> ())
	assert(not started, "TutorialController already started")
	started = true

	local gui = Instance.new("ScreenGui")
	gui.Name = "FlightBriefing"
	gui.ResetOnSpawn = false
	gui.IgnoreGuiInset = true
	gui.DisplayOrder = 12
	gui.Parent = Players.LocalPlayer:WaitForChild("PlayerGui")

	local backdrop = Instance.new("Frame")
	backdrop.Name = "Backdrop"
	backdrop.Size = UDim2.fromScale(1, 1)
	backdrop.BackgroundColor3 = Color3.fromRGB(3, 8, 14)
	backdrop.BackgroundTransparency = 0.38
	backdrop.BorderSizePixel = 0
	backdrop.Visible = true
	backdrop.Parent = gui

	local panel = Instance.new("Frame")
	panel.Name = "BriefingPanel"
	panel.AnchorPoint = Vector2.new(0.5, 0.5)
	panel.Position = UDim2.fromScale(0.5, 0.5)
	panel.Size = UDim2.new(0.88, 0, 0, 420)
	panel.BackgroundColor3 = Color3.fromRGB(13, 25, 37)
	panel.BorderSizePixel = 0
	panel.Parent = gui
	local sizeConstraint = Instance.new("UISizeConstraint")
	sizeConstraint.MinSize = Vector2.new(280, 420)
	sizeConstraint.MaxSize = Vector2.new(520, 420)
	sizeConstraint.Parent = panel
	local corner = Instance.new("UICorner")
	corner.CornerRadius = UDim.new(0, 8)
	corner.Parent = panel
	local border = Instance.new("UIStroke")
	border.Color = Color3.fromRGB(66, 157, 191)
	border.Thickness = 1
	border.Transparency = 0.2
	border.Parent = panel

	local title = makeLabel(panel, "Title", UDim2.fromOffset(18, 14), UDim2.new(1, -36, 0, 28), "FLIGHT BRIEFING", 20)
	title.Font = Enum.Font.GothamBold
	title.TextColor3 = Color3.fromRGB(112, 230, 255)
	local objective = makeLabel(panel, "Objective", UDim2.fromOffset(18, 44), UDim2.new(1, -36, 0, 24), "MELTDOWN  •  FIRST TO 20 KILLS", 14)
	objective.Font = Enum.Font.GothamBold
	local divider = Instance.new("Frame")
	divider.Name = "Divider"
	divider.Position = UDim2.fromOffset(18, 74)
	divider.Size = UDim2.new(1, -36, 0, 1)
	divider.BackgroundColor3 = Color3.fromRGB(66, 157, 191)
	divider.BackgroundTransparency = 0.35
	divider.BorderSizePixel = 0
	divider.Parent = panel

	local controls = makeLabel(panel, "Controls", UDim2.fromOffset(18, 86), UDim2.new(1, -36, 0, 110),
		"MOVE + STRAFE   W / A / S / D\nRISE / DIVE   SPACE / CTRL\nAIM   MOUSE\nLASER   HOLD LEFT CLICK  •  10 / SEC\nROLL   Q / E\nFREE / CAPTURE CURSOR   F", 15)
	controls.TextYAlignment = Enum.TextYAlignment.Top

	local rules = makeLabel(panel, "Rules", UDim2.fromOffset(18, 204), UDim2.new(1, -36, 0, 170),
		"HULL 100; shields absorb hits first.\nLaser overheats after 3s of continuous fire.\nRelease early: cooling scales with heat.\nFull overheat: 6-second recovery.\nFly through glowing orbs for pickups.\nSCORE/K = KILLS; D = DEATHS.\nFirst to 20 kills wins; kills earn +100.\nAt 7:00: 10s warning, then 45s escape.\nFly through the green reactor exit.\nEscape +300; first +200; survive +100.\nR resets between rounds; missiles are reserve only.", 12)
	rules.TextYAlignment = Enum.TextYAlignment.Top
	rules.TextColor3 = Color3.fromRGB(192, 211, 225)

	local close = Instance.new("TextButton")
	close.Name = "Close"
	close.AnchorPoint = Vector2.new(1, 1)
	close.Position = UDim2.new(1, -16, 1, -12)
	close.Size = UDim2.fromOffset(110, 28)
	close.BackgroundColor3 = Color3.fromRGB(29, 61, 78)
	close.TextColor3 = Color3.fromRGB(239, 249, 255)
	close.Font = Enum.Font.GothamBold
	close.TextSize = 13
	close.Text = "CLOSE  •  H"
	close.AutoButtonColor = true
	close.Parent = panel
	local closeCorner = Instance.new("UICorner")
	closeCorner.CornerRadius = UDim.new(0, 5)
	closeCorner.Parent = close

	local toggle = Instance.new("TextButton")
	toggle.Name = "ToggleBriefing"
	toggle.AnchorPoint = Vector2.new(0, 1)
	toggle.Position = UDim2.new(0, 22, 1, -130)
	toggle.Size = UDim2.fromOffset(108, 30)
	toggle.BackgroundColor3 = Color3.fromRGB(28, 43, 57)
	toggle.TextColor3 = Color3.fromRGB(220, 240, 250)
	toggle.Font = Enum.Font.GothamMedium
	toggle.TextSize = 13
	toggle.Text = "HELP  /  H"
	toggle.AutoButtonColor = true
	toggle.Parent = gui
	local toggleCorner = Instance.new("UICorner")
	toggleCorner.CornerRadius = UDim.new(0, 5)
	toggleCorner.Parent = toggle

	local function setOpen(isOpen: boolean)
		panel.Visible = isOpen
		backdrop.Visible = isOpen
		toggle.Text = if isOpen then "CLOSE  /  H" else "HELP  /  H"
		setInputBlocked(isOpen)
	end
	close.Activated:Connect(function() setOpen(false) end)
	toggle.Activated:Connect(function() setOpen(not panel.Visible) end)
	UserInputService.InputBegan:Connect(function(input, processed)
		if processed or input.KeyCode ~= Enum.KeyCode.H then return end
		setOpen(not panel.Visible)
	end)

	setOpen(true)
end

return TutorialController
