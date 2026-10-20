--!strict
local UserInputService = game:GetService("UserInputService")
local GuiService = game:GetService("GuiService")
local Theme = require(script.Parent.UITheme)
local State = require(script.Parent.UIState)
local Settings = require(script.Parent.PilotSettings)
local Controller = {}
function Controller.Start()
	local gui, canvas = Theme.Screen("PilotSettings", 61); gui.Enabled = false
	local panel = Theme.Panel(canvas, "SettingsPanel", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(520, 340))
	panel.AnchorPoint = Vector2.new(0.5, 0.5)
	Theme.Label(panel, "Title", UDim2.fromOffset(24, 18), UDim2.fromOffset(472, 28), "PILOT SETTINGS", 24)
	local specs = {{name = "Sensitivity", label = "MOUSE SENSITIVITY", step = 0.1}, {name = "FOV", label = "FIELD OF VIEW", step = 5}, {name = "UIScale", label = "HUD SCALE", step = 0.05}}
	for index, spec in specs do
		local y = 70 + (index - 1) * 48
		local label = Theme.Label(panel, spec.name, UDim2.fromOffset(24, y), UDim2.fromOffset(300, 30), "", 17)
		label.TextXAlignment = Enum.TextXAlignment.Left
		local function refresh() label.Text = spec.label .. "  " .. (if spec.name == "FOV" then ("%d"):format(Settings.Get(spec.name)) else ("%.2f"):format(Settings.Get(spec.name))) end
		Settings.Changed:Connect(refresh); refresh()
		local minus = Theme.Button(panel, spec.name .. "Minus", UDim2.fromOffset(356, y), UDim2.fromOffset(56, 30), "-")
		local plus = Theme.Button(panel, spec.name .. "Plus", UDim2.fromOffset(422, y), UDim2.fromOffset(56, 30), "+")
		minus.Activated:Connect(function() Settings.Set(spec.name, Settings.Get(spec.name) - spec.step) end)
		plus.Activated:Connect(function() Settings.Set(spec.name, Settings.Get(spec.name) + spec.step) end)
	end
	local flashes = Theme.Button(panel, "ReducedFlashes", UDim2.fromOffset(24, 221), UDim2.fromOffset(454, 32), "")
	local function refreshFlash() flashes.Text = "REDUCED FLASHES: " .. (if Settings.Get("ReducedFlashes") == 1 then "ON" else "OFF") end
	Settings.Changed:Connect(refreshFlash); refreshFlash()
	flashes.Activated:Connect(function() Settings.Set("ReducedFlashes", 1 - Settings.Get("ReducedFlashes")) end)
	local close = Theme.Button(panel, "Close", UDim2.fromOffset(324, 280), UDim2.fromOffset(154, 32), "CLOSE / P")
	close.Activated:Connect(function() State.Open(nil) end)
	State.Changed:Connect(function(name) gui.Enabled = name == "Settings"; if gui.Enabled then GuiService.SelectedObject = close elseif GuiService.SelectedObject == close then GuiService.SelectedObject = nil end end)
	UserInputService.InputBegan:Connect(function(input, processed) if not processed and input.KeyCode == Enum.KeyCode.P then State.Toggle("Settings") end end)
end
return Controller
