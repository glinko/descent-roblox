--!strict
-- Idempotent original geometry pass; decorative pieces do not affect collision.
local CollectionService = game:GetService("CollectionService")
local arena = workspace.Arena.PvPArena
assert(arena:GetAttribute("BuildState") == "Ready", "Arena must be complete")
arena:SetAttribute("LayoutOrigin", Vector3.new(512, 160, 512))
local order = {"Spawn_West", "Spawn_North", "Spawn_East", "Spawn_South", "Spawn_Upper", "Spawn_Reactor", "Spawn_Central", "Spawn_CentralEast"}
for index, name in order do arena.Markers[name]:SetAttribute("SpawnIndex", index) end
for _, marker in arena.Markers:GetChildren() do
	local label = marker:FindFirstChild("RoomLabel")
	if label then label:Destroy() end
end
for index, wall in arena.HullWalls:GetChildren() do
	if wall:IsA("BasePart") then
		if wall:GetAttribute("OriginalColor") == nil then wall:SetAttribute("OriginalColor", wall.Color) end
		local horizontal = wall.Size.Y <= 2.1
		local color = if wall.Position.Y > 200 then Color3.fromRGB(85, 104, 119)
			elseif wall.Position.Y < 125 then Color3.fromRGB(85, 77, 68) else Color3.fromRGB(66, 82, 96)
		wall.Color = if horizontal then color:Lerp(Color3.new(0, 0, 0), 0.18) else color
		wall.Material = Enum.Material.SmoothPlastic
		wall.Reflectance = 0
	end
	if index % 150 == 0 then task.wait() end
end
local old = arena:FindFirstChild("Design")
if old then assert(old:GetAttribute("BuilderId") == "DesignPass.v1", "Preserve unknown Design folder"); old:Destroy() end
local design = Instance.new("Folder")
design.Name = "Design"
design:SetAttribute("BuilderId", "DesignPass.v1")
design.Parent = arena
local cyan = Color3.fromRGB(70, 204, 223)
local amber = Color3.fromRGB(243, 174, 74)
local function part(name: string, size: Vector3, cf: CFrame, color: Color3, neon: boolean): Part
	local p = Instance.new("Part")
	p.Name = name; p.Size = size; p.CFrame = cf; p.Color = color
	p.Anchored = true; p.CanCollide = false; p.CanTouch = false; p.CanQuery = false; p.CastShadow = false
	p.Material = if neon then Enum.Material.Neon else Enum.Material.Metal
	p.Parent = design
	return p
end
local function beacon(name: string, position: Vector3, color: Color3)
	local anchor = part("RoomBeacon", Vector3.one, CFrame.new(position), color, false)
	anchor.Transparency = 1
	local board = Instance.new("BillboardGui")
	board.Name = "RoomLabel"; board.Size = UDim2.fromOffset(220, 30); board.MaxDistance = 95
	board.Adornee = anchor; board.Parent = anchor
	local text = Instance.new("TextLabel")
	text.Size = UDim2.fromScale(1, 1); text.BackgroundTransparency = 1; text.Font = Enum.Font.GothamBold
	text.TextSize = 17; text.TextColor3 = color; text.TextStrokeTransparency = 0.2; text.Text = name; text.Parent = board
end
beacon("TRANSIT CORE", Vector3.new(512, 177, 512), cyan)
beacon("COOLANT VAULT", Vector3.new(512, 177, 384), Color3.fromRGB(160, 218, 247))
beacon("SERVICE BAY", Vector3.new(384, 177, 512), Color3.fromRGB(207, 183, 247))
beacon("POWER BAY", Vector3.new(640, 177, 512), amber)
beacon("TRANSFER BAY", Vector3.new(512, 177, 640), Color3.fromRGB(229, 224, 194))
beacon("UPPER RELAY", Vector3.new(512, 239, 512), Color3.fromRGB(160, 218, 247))
beacon("REACTOR CORE", Vector3.new(512, 111, 512), amber)
for _, direction in {Vector3.xAxis, -Vector3.xAxis, Vector3.zAxis, -Vector3.zAxis} do
	local center = Vector3.new(512, 160, 512) + direction * 39
	local frame = CFrame.lookAt(center, center + direction)
	for _, side in {-1, 1} do
		part("PortalEdge", Vector3.new(0.6, 14.5, 0.4), frame * CFrame.new(side * 7.5, 0, 0), cyan, true)
		part("PortalCap", Vector3.new(15, 0.6, 0.4), frame * CFrame.new(0, side * 7.5, 0), Color3.fromRGB(183, 204, 214), false)
	end
end
-- Repeated shaft bands can be recognized while rolled, without a fixed gameplay up.
for _, y in {128, 144, 192, 208} do
	for _, edge in {-1, 1} do
		part("ShaftBand", Vector3.new(0.5, 0.8, 26), CFrame.new(504 + edge * 14.5, y, 504), cyan, true)
		part("ShaftBand", Vector3.new(26, 0.8, 0.5), CFrame.new(504, y, 504 + edge * 14.5), cyan, true)
	end
end
for _, x in {-1, 1} do
	part("ContainmentRib", Vector3.new(1.2, 25, 1.2), CFrame.new(512 + x * 16, 96, 528), amber, false)
end
for _, markerName in {"Spawn_Central", "Spawn_West", "Spawn_North", "Spawn_East", "Spawn_South", "Spawn_Upper"} do
	local marker = arena.Markers[markerName]
	local p = part("ReactorRoute", Vector3.new(3, 0.7, 0.4), marker.CFrame * CFrame.new(0, -5, -8), amber, true)
	CollectionService:AddTag(p, "EscapeRoute")
end
local lighting = game:GetService("Lighting")
lighting.Ambient = Color3.fromRGB(180, 188, 200)
local dof = lighting:FindFirstChildOfClass("DepthOfFieldEffect")
if dof then dof.Enabled = false end
local rays = lighting:FindFirstChildOfClass("SunRaysEffect")
if rays then rays.Enabled = false end
arena:SetAttribute("DesignVersion", 1)
local source = game.ReplicatedStorage.Shared.Math.ArenaGeometry:Clone()
local geometry = require(source)
assert(geometry.Bake(arena) == 925, "Design pass changed the connected flight hull")
source:Destroy()
return {decorativeParts = #design:GetChildren(), wallCount = #arena.HullWalls:GetChildren(), designVersion = 1}
