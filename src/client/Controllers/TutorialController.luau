--!strict
local UserInputService = game:GetService("UserInputService")
local Theme = require(script.Parent.UITheme)
local UIState = require(script.Parent.UIState)
local Tutorial = {}
function Tutorial.Start()
	local gui, canvas = Theme.Screen("FlightBriefing", 61)
	gui.Enabled = false
	local backdrop = Instance.new("Frame"); backdrop.Name = "Backdrop"; backdrop.Size = UDim2.fromScale(1, 1)
	backdrop.BackgroundColor3 = Color3.fromRGB(3, 8, 14); backdrop.BackgroundTransparency = 0.32; backdrop.BorderSizePixel = 0; backdrop.Parent = canvas
	local panel = Theme.Panel(canvas, "BriefingPanel", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(580, 410))
	panel.AnchorPoint = Vector2.new(0.5, 0.5)
	local title = Theme.Label(panel, "Title", UDim2.fromOffset(24, 18), UDim2.fromOffset(532, 28), "PILOT BRIEFING", 24); title.TextColor3 = Theme.Cyan
	local controls = Theme.Label(panel, "Controls", UDim2.fromOffset(24, 62), UDim2.fromOffset(532, 128),
		"01  FLY / STRAFE     W A S D  +  SPACE / CTRL\n02  AIM / ROLL       MOUSE  +  Q / E\n03  FIRE / COOL      HOLD LMB, RELEASE EARLY", 19)
	controls.TextXAlignment = Enum.TextXAlignment.Left; controls.TextYAlignment = Enum.TextYAlignment.Top
	local rules = Theme.Label(panel, "Rules", UDim2.fromOffset(24, 190), UDim2.fromOffset(532, 146),
		"10 shots/s. 3s from cold overheats the laser.\nRelease to cool; press again anytime before overheat.\nOnly full overheat locks firing for 6s.\nCollect SHIELD, LASER UPGRADE and RAPID FIRE.\nFirst to 20 kills wins during combat. At 7:00 the reactor warns.\nThen reach the green reactor gate within 45s.\nAfter the gate, keep fighting — stay alive for the survival bonus.", 16)
	rules.TextWrapped = true; rules.TextXAlignment = Enum.TextXAlignment.Left; rules.TextYAlignment = Enum.TextYAlignment.Top
	local footer = Theme.Label(panel, "Footer", UDim2.fromOffset(24, 343), UDim2.fromOffset(532, 22), "F CURSOR  /  P SETTINGS  /  TAB SCORES  /  H HELP", 14); footer.TextColor3 = Theme.Muted
	local close = Theme.Button(panel, "Close", UDim2.fromOffset(398, 372), UDim2.fromOffset(158, 28), "START / H")
	close.Activated:Connect(function() UIState.Open(nil) end)
	UIState.Changed:Connect(function(name) gui.Enabled = name == "Help" end)
	UserInputService.InputBegan:Connect(function(input, processed) if not processed and input.KeyCode == Enum.KeyCode.H then UIState.Toggle("Help") end end)
end
return Tutorial
