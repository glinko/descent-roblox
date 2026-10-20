--!strict
local Players = game:GetService("Players")
local Settings = require(script.Parent.PilotSettings)
local Theme = {Text = Color3.fromRGB(224, 239, 246), Muted = Color3.fromRGB(166, 189, 201), Cyan = Color3.fromRGB(88, 220, 230), Background = Color3.fromRGB(10, 22, 32)}
function Theme.Label(parent: Instance, name: string, position: UDim2, size: UDim2, text: string, fontSize: number): TextLabel
	local label = Instance.new("TextLabel")
	label.Name = name; label.Position = position; label.Size = size; label.Text = text; label.TextSize = fontSize
	label.BackgroundTransparency = 1; label.TextColor3 = Theme.Text; label.Font = Enum.Font.GothamMedium
	label.TextStrokeTransparency = 0.5; label.Parent = parent
	return label
end
function Theme.Panel(parent: Instance, name: string, position: UDim2, size: UDim2): Frame
	local frame = Instance.new("Frame")
	frame.Name = name; frame.Position = position; frame.Size = size; frame.BackgroundColor3 = Theme.Background
	frame.BackgroundTransparency = 0.13; frame.BorderSizePixel = 0; frame.Parent = parent
	local corner = Instance.new("UICorner"); corner.CornerRadius = UDim.new(0, 7); corner.Parent = frame
	return frame
end
function Theme.Button(parent: Instance, name: string, position: UDim2, size: UDim2, text: string): TextButton
	local b = Instance.new("TextButton")
	b.Name = name; b.Position = position; b.Size = size; b.Text = text; b.TextSize = 16; b.Font = Enum.Font.GothamBold
	b.BackgroundColor3 = Color3.fromRGB(29, 62, 79); b.TextColor3 = Theme.Text; b.BorderSizePixel = 0; b.Parent = parent
	local corner = Instance.new("UICorner"); corner.CornerRadius = UDim.new(0, 5); corner.Parent = b
	return b
end
function Theme.Screen(name: string, order: number): (ScreenGui, Frame)
	local gui = Instance.new("ScreenGui")
	gui.Name = name; gui.IgnoreGuiInset = true; gui.ResetOnSpawn = false; gui.DisplayOrder = order
	gui.Parent = Players.LocalPlayer:WaitForChild("PlayerGui")
	local canvas = Instance.new("Frame")
	canvas.Name = "Canvas"; canvas.BackgroundTransparency = 1; canvas.Parent = gui
	local scaler = Instance.new("UIScale"); scaler.Parent = canvas
	local function resize()
		local camera = workspace.CurrentCamera
		if not camera then return end
		local size = camera.ViewportSize
		local scale = math.min(math.clamp(math.min(size.X / 960, size.Y / 720), 0.72, 1.2) * Settings.Get("UIScale"), size.X / 660, size.Y / 500)
		scaler.Scale = scale; canvas.Size = UDim2.fromOffset(size.X / scale, size.Y / scale)
	end
	local camera = workspace.CurrentCamera
	if camera then camera:GetPropertyChangedSignal("ViewportSize"):Connect(resize) end
	Settings.Changed:Connect(resize); resize()
	return gui, canvas
end
return Theme
