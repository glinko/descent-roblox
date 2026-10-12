--!strict
-- Run once in the local Edit DataModel through Studio MCP. Original scene stays intact.
local arena = workspace:FindFirstChild("Arena")
assert(arena, "M0 Arena folder is missing")
assert(not arena:FindFirstChild("FlightSandbox"), "FlightSandbox already exists; inspect before rebuilding")

local cellSize = 16
local origin = Vector3.new(0, 160, 0)
local cells: {[string]: Vector3} = {}
local function key(x: number, y: number, z: number): string
	return x .. "," .. y .. "," .. z
end
local function add(x: number, y: number, z: number)
	cells[key(x, y, z)] = Vector3.new(x, y, z)
end
local function room(cx: number, cy: number, cz: number, rx: number, ry: number, rz: number)
	for x = cx-rx, cx+rx do
		for y = cy-ry, cy+ry do
			for z = cz-rz, cz+rz do add(x, y, z) end
		end
	end
end
room(0, 0, 0, 2, 1, 2)
room(10, 0, 0, 1, 1, 1)
room(10, 5, 0, 1, 1, 1)
room(0, 5, 0, 1, 1, 1)
for x = 0, 10 do add(x, 0, 0); add(x, 5, 0) end
for y = 0, 5 do add(0, y, 0); add(10, y, 0) end

local sandbox = Instance.new("Model")
sandbox.Name = "FlightSandbox"
sandbox.ModelStreamingMode = Enum.ModelStreamingMode.Persistent
sandbox:SetAttribute("Milestone", "M1")
sandbox:SetAttribute("CellSize", cellSize)
sandbox:SetAttribute("InteriorOrigin", origin)
local wallCount = 0
local directions = {Vector3.xAxis, -Vector3.xAxis, Vector3.yAxis, -Vector3.yAxis, Vector3.zAxis, -Vector3.zAxis}
for _, cell in cells do
	for _, direction in directions do
		local adjacent = cell + direction
		if not cells[key(adjacent.X, adjacent.Y, adjacent.Z)] then
			wallCount += 1
			local wall = Instance.new("Part")
			wall.Name = "Wall_" .. wallCount
			wall.Anchored = true
			wall.Size = Vector3.new(if direction.X ~= 0 then 2 else cellSize,
				if direction.Y ~= 0 then 2 else cellSize, if direction.Z ~= 0 then 2 else cellSize)
			wall.Position = origin + cell * cellSize + direction * (cellSize / 2)
			wall.Material = Enum.Material.Concrete
			wall.Color = if direction.Y == -1 then Color3.fromRGB(57, 75, 92) else Color3.fromRGB(83, 104, 124)
			wall.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0, 100, 100)
			wall.Parent = sandbox
			if wallCount % 100 == 0 then task.wait() end
		end
	end
end

local markers = Instance.new("Folder")
markers.Name = "Markers"
markers.Parent = sandbox
local points = {
	{name = "Start", cell = Vector3.new(0, 0, 0), color = Color3.fromRGB(80, 230, 255), text = "01 / FLIGHT HALL  →"},
	{name = "LowerTurn", cell = Vector3.new(10, 0, 0), color = Color3.fromRGB(255, 171, 72), text = "02 / ASCENT SHAFT  ↑"},
	{name = "UpperTurn", cell = Vector3.new(10, 5, 0), color = Color3.fromRGB(165, 130, 255), text = "03 / UPPER ROUTE  ←"},
	{name = "UpperReturn", cell = Vector3.new(0, 5, 0), color = Color3.fromRGB(115, 240, 160), text = "04 / RETURN SHAFT  ↓"},
}
for _, point in points do
	local marker = Instance.new("Part")
	marker.Name = point.name
	marker.Anchored = true
	marker.Size = Vector3.one
	marker.Transparency = 1
	marker.CanCollide = false
	marker.CanTouch = false
	marker.CanQuery = false
	marker.CFrame = CFrame.lookAt(origin + point.cell * cellSize, origin + point.cell * cellSize + Vector3.xAxis)
	marker.Parent = markers
	marker:SetAttribute("RouteIndex", table.find(points, point))
	if point.name == "Start" then game:GetService("CollectionService"):AddTag(marker, "FlightSpawn") end
	local board = Instance.new("BillboardGui")
	board.Name = "RoomLabel"
	board.Size = UDim2.fromOffset(270, 40)
	board.StudsOffsetWorldSpace = Vector3.new(0, 10, 0)
	board.MaxDistance = 85
	board.Parent = marker
	local text = Instance.new("TextLabel")
	text.Size = UDim2.fromScale(1, 1)
	text.BackgroundTransparency = 1
	text.TextColor3 = point.color
	text.TextStrokeTransparency = 0.2
	text.TextSize = 17
	text.Font = Enum.Font.GothamMedium
	text.Text = point.text
	text.Parent = board
	-- Four original neon guide rails around each room's route center.
	for _, offset in {Vector3.new(0, -5, -5), Vector3.new(0, -5, 5), Vector3.new(0, 5, -5), Vector3.new(0, 5, 5)} do
		local guide = Instance.new("Part")
		guide.Name = point.name .. "Guide"
		guide.Anchored = true
		guide.Size = Vector3.new(10, 0.25, 0.25)
		guide.Position = marker.Position + offset
		guide.Color = point.color
		guide.Material = Enum.Material.Neon
		guide.CanCollide = false
		guide.CanTouch = false
		guide.CanQuery = false
		guide.Parent = sandbox
	end
end
sandbox.Parent = arena
game.Lighting.Ambient = Color3.fromRGB(150, 165, 180)
game.Lighting.OutdoorAmbient = Color3.fromRGB(160, 175, 195)
workspace.Gravity = 0
workspace.CurrentCamera.CFrame = CFrame.lookAt(origin + Vector3.new(-25, 16, 28), origin + Vector3.new(10, 0, 0))
return game:GetService("HttpService"):JSONEncode({model = sandbox:GetFullName(), walls = wallCount, cells = (function() local n=0 for _ in cells do n+=1 end return n end)(), route = "Start → LowerTurn → UpperTurn → UpperReturn → Start"})
