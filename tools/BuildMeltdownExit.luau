--!strict

local landmarks = workspace:WaitForChild("Arena"):WaitForChild("PvPArena"):WaitForChild("Landmarks")
assert(landmarks:IsA("Folder"), "PvPArena.Landmarks must be a Folder")
assert(not landmarks:FindFirstChild("MeltdownExit"), "MeltdownExit already exists; inspect it before rebuilding")

local model = Instance.new("Model")
model.Name = "MeltdownExit"
model:SetAttribute("GeneratedByProjectDescent", true)
model:SetAttribute("ExitState", "Locked")

local origin = Vector3.new(512, 96, 488)
local lockedColor = Color3.fromRGB(255, 86, 72)

local function createPart(name: string, size: Vector3, position: Vector3, color: Color3, transparency: number): Part
	local part = Instance.new("Part")
	part.Name = name
	part.Size = size
	part.Position = position
	part.Color = color
	part.Material = Enum.Material.Neon
	part.Transparency = transparency
	part.Anchored = true
	part.CanCollide = false
	part.CanTouch = false
	part.CanQuery = false
	part.CastShadow = false
	part.Parent = model
	return part
end

createPart("FrameLeft", Vector3.new(1.4, 14, 1.4), origin + Vector3.new(-7, 0, 0), lockedColor, 0.08)
createPart("FrameRight", Vector3.new(1.4, 14, 1.4), origin + Vector3.new(7, 0, 0), lockedColor, 0.08)
createPart("FrameTop", Vector3.new(15.4, 1.4, 1.4), origin + Vector3.new(0, 7, 0), lockedColor, 0.08)
createPart("FrameBottom", Vector3.new(15.4, 1.4, 1.4), origin + Vector3.new(0, -7, 0), lockedColor, 0.08)

local gate = createPart("GatePanel", Vector3.new(12, 12, 0.45), origin, lockedColor, 0.34)
local light = Instance.new("PointLight")
light.Name = "ExitLamp"
light.Color = lockedColor
light.Range = 28
light.Brightness = 1.5
light.Enabled = false
light.Parent = gate

local trigger = createPart("EscapeTrigger", Vector3.new(16, 18, 3), origin, Color3.new(1, 1, 1), 1)
trigger.CanTouch = false

local beacon = Instance.new("BillboardGui")
beacon.Name = "ExitBeacon"
beacon.Size = UDim2.fromOffset(280, 54)
beacon.StudsOffsetWorldSpace = Vector3.new(0, 11, 0)
beacon.AlwaysOnTop = true
beacon.Enabled = false
beacon.Adornee = gate
beacon.Parent = model

local label = Instance.new("TextLabel")
label.Name = "Label"
label.Size = UDim2.fromScale(1, 1)
label.BackgroundColor3 = Color3.fromRGB(10, 20, 28)
label.BackgroundTransparency = 0.14
label.BorderSizePixel = 0
label.Text = "REACTOR EXIT  •  LOCKED"
label.TextColor3 = lockedColor
label.TextStrokeTransparency = 0.55
label.Font = Enum.Font.GothamBold
label.TextSize = 17
label.Parent = beacon

local corner = Instance.new("UICorner")
corner.CornerRadius = UDim.new(0, 5)
corner.Parent = label

model.PrimaryPart = gate
model.Parent = landmarks
return ("Built %s at %s"):format(model:GetFullName(), tostring(origin))
