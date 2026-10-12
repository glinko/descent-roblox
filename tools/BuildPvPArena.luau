--!strict
-- Run once in the local Edit DataModel through Roblox Studio MCP.
-- Adds only Workspace.Arena.PvPArena and preserves the M1 FlightSandbox.

local CollectionService = game:GetService("CollectionService")
local HttpService = game:GetService("HttpService")

local arena = workspace:FindFirstChild("Arena")
assert(arena and arena:IsA("Folder"), "M0 Workspace.Arena folder is missing")
local flightSandbox = arena:FindFirstChild("FlightSandbox")
assert(flightSandbox and flightSandbox:IsA("Model"), "M1 FlightSandbox is missing; inspect the place before building M4")
assert(workspace:FindFirstChild("Baseplate"), "Original Baseplate is missing; inspect the place before building M4")
assert(workspace:FindFirstChild("SpawnLocation"), "Original SpawnLocation is missing; inspect the place before building M4")
local previous = arena:FindFirstChild("PvPArena")
if previous then
	assert(previous:GetAttribute("BuilderId") == "ProjectDescent.BuildPvPArena.v1"
		and previous:GetAttribute("BuildState") == "Building",
		"PvPArena already exists; inspect it before rebuilding")
	previous:Destroy() -- recover only an incomplete model created by this builder
end

local CELL_SIZE = 16
local ORIGIN = Vector3.new(512, 160, 512)
local ROOM_OFFSET = 8

type Cell = {x: number, y: number, z: number}
type CellSet = {[string]: boolean}
type Axis = "X" | "Y" | "Z"
type FacePlane = {axis: Axis, index: number, tiles: {[string]: boolean}}

local cells: {[string]: Cell} = {}
local function cellKey(x: number, y: number, z: number): string
	return string.format("%d,%d,%d", x, y, z)
end
local function addCell(x: number, y: number, z: number)
	cells[cellKey(x, y, z)] = {x = x, y = y, z = z}
end

local function addRoom(cx: number, cy: number, cz: number, rx: number, ry: number, rz: number): CellSet
	local roomCells: CellSet = {}
	for x = cx - rx, cx + rx do
		for y = cy - ry, cy + ry do
			for z = cz - rz, cz + rz do
				local key = cellKey(x, y, z)
				cells[key] = {x = x, y = y, z = z}
				roomCells[key] = true
			end
		end
	end
	return roomCells
end

local function addLineX(y: number, z: number, fromX: number, toX: number)
	local step = if fromX <= toX then 1 else -1
	for x = fromX, toX, step do addCell(x, y, z) end
end
local function addLineZ(y: number, x: number, fromZ: number, toZ: number)
	local step = if fromZ <= toZ then 1 else -1
	for z = fromZ, toZ, step do addCell(x, y, z) end
end

local mainHubs: {[string]: CellSet} = {
	Central = addRoom(0, 0, 0, 2, 1, 2),
	East = addRoom(ROOM_OFFSET, 0, 0, 2, 1, 2),
	South = addRoom(0, 0, ROOM_OFFSET, 2, 1, 2),
	West = addRoom(-ROOM_OFFSET, 0, 0, 2, 1, 2),
	North = addRoom(0, 0, -ROOM_OFFSET, 2, 1, 2),
}
local upperHubs: {[string]: CellSet} = {
	Central = addRoom(0, 4, 0, 1, 1, 1),
	East = addRoom(ROOM_OFFSET, 4, 0, 1, 1, 1),
	South = addRoom(0, 4, ROOM_OFFSET, 1, 1, 1),
	West = addRoom(-ROOM_OFFSET, 4, 0, 1, 1, 1),
	North = addRoom(0, 4, -ROOM_OFFSET, 1, 1, 1),
}
local lowerHubs: {[string]: CellSet} = {
	Reactor = addRoom(0, -4, 0, 2, 1, 2),
	East = addRoom(ROOM_OFFSET, -4, 0, 1, 1, 1),
	South = addRoom(0, -4, ROOM_OFFSET, 1, 1, 1),
	West = addRoom(-ROOM_OFFSET, -4, 0, 1, 1, 1),
	North = addRoom(0, -4, -ROOM_OFFSET, 1, 1, 1),
}

local function addSpokes(y: number, centerRadius: number, sideRadius: number)
	local first = centerRadius + 1
	local last = ROOM_OFFSET - sideRadius - 1
	addLineX(y, 0, first, last)
	addLineX(y, 0, -last, -first)
	addLineZ(y, 0, first, last)
	addLineZ(y, 0, -last, -first)
end

local function addOuterLoop(y: number, sideRadius: number)
	local edge = sideRadius + 1
	local lane = ROOM_OFFSET - sideRadius
	-- East -> South -> West -> North -> East; every bend is face-connected.
	addLineZ(y, ROOM_OFFSET, edge, lane)
	addLineX(y, lane, edge, ROOM_OFFSET)
	addLineX(y, lane, -ROOM_OFFSET, -edge)
	addLineZ(y, -ROOM_OFFSET, edge, lane)
	addLineZ(y, -ROOM_OFFSET, -lane, -edge)
	addLineX(y, -lane, -ROOM_OFFSET, -edge)
	addLineX(y, -lane, edge, ROOM_OFFSET)
	addLineZ(y, ROOM_OFFSET, -lane, -edge)
end

local function addVerticalShaft(cx: number, cz: number)
	for y = -3, 3 do
		for dx = -1, 0 do
			for dz = -1, 0 do addCell(cx + dx, y, cz + dz) end
		end
	end
end

local function addDiagonalTunnel(y: number, fromX: number, fromZ: number, toX: number, toZ: number)
	local dx = toX - fromX
	local dz = toZ - fromZ
	local steps = math.max(math.abs(dx), math.abs(dz))
	for step = 0, steps do
		local x = math.round(fromX + dx * step / steps)
		local z = math.round(fromZ + dz * step / steps)
		-- A 2x2 cross-section keeps successive diagonal cells face-connected.
		for ox = 0, 1 do
			for oz = 0, 1 do addCell(x + ox, y, z + oz) end
		end
	end
end

addSpokes(0, 2, 2)
addOuterLoop(0, 2)
addDiagonalTunnel(0, 2, 2, 6, 6) -- diagonal shortcut from Central to the southeast loop

addSpokes(4, 1, 1)
addOuterLoop(4, 1)
addSpokes(-4, 2, 1)
addOuterLoop(-4, 1)

for _, center in {
	Vector3.new(0, 0, 0),
	Vector3.new(ROOM_OFFSET, 0, 0),
	Vector3.new(-ROOM_OFFSET, 0, 0),
	Vector3.new(0, 0, ROOM_OFFSET),
	Vector3.new(0, 0, -ROOM_OFFSET),
} do
	addVerticalShaft(center.X, center.Z)
end

local directions: {{x: number, y: number, z: number}} = {
	{x = 1, y = 0, z = 0}, {x = -1, y = 0, z = 0},
	{x = 0, y = 1, z = 0}, {x = 0, y = -1, z = 0},
	{x = 0, y = 0, z = 1}, {x = 0, y = 0, z = -1},
}

local function hasAdjacentRoomCell(roomCells: CellSet, x: number, y: number, z: number): boolean
	for _, direction in directions do
		if roomCells[cellKey(x + direction.x, y + direction.y, z + direction.z)] then return true end
	end
	return false
end

local function validateHub(name: string, roomCells: CellSet, ports: {Cell})
	local validPorts = 0
	for _, port in ports do
		local key = cellKey(port.x, port.y, port.z)
		assert(cells[key], name .. " expected route cell is missing: " .. key)
		assert(not roomCells[key] and hasAdjacentRoomCell(roomCells, port.x, port.y, port.z),
			name .. " expected entrance does not touch the room: " .. key)
		validPorts += 1
	end
	assert(validPorts >= 2, name .. " must have at least two independent route entrances")
end

validateHub("Central", mainHubs.Central, {
	{x = 3, y = 0, z = 0}, {x = -3, y = 0, z = 0},
	{x = 0, y = 0, z = 3}, {x = 0, y = 0, z = -3},
})
validateHub("East", mainHubs.East, {
	{x = 5, y = 0, z = 0}, {x = ROOM_OFFSET, y = 0, z = 3},
	{x = ROOM_OFFSET, y = 0, z = -3}, {x = ROOM_OFFSET, y = 2, z = 0},
})
validateHub("South", mainHubs.South, {
	{x = 0, y = 0, z = 5}, {x = 3, y = 0, z = 6},
	{x = -3, y = 0, z = 6}, {x = 0, y = -2, z = ROOM_OFFSET},
})
validateHub("West", mainHubs.West, {
	{x = -5, y = 0, z = 0}, {x = -ROOM_OFFSET, y = 0, z = 3},
	{x = -ROOM_OFFSET, y = 0, z = -3}, {x = -ROOM_OFFSET, y = 2, z = 0},
})
validateHub("North", mainHubs.North, {
	{x = 0, y = 0, z = -5}, {x = 3, y = 0, z = -6},
	{x = -3, y = 0, z = -6}, {x = 0, y = -2, z = -ROOM_OFFSET},
})
validateHub("Upper Central", upperHubs.Central, {
	{x = 2, y = 4, z = 0}, {x = -2, y = 4, z = 0}, {x = 0, y = 2, z = 0},
})
validateHub("Upper East", upperHubs.East, {
	{x = 6, y = 4, z = 0}, {x = ROOM_OFFSET, y = 4, z = 2}, {x = ROOM_OFFSET, y = 2, z = 0},
})
validateHub("Upper South", upperHubs.South, {
	{x = 0, y = 4, z = 6}, {x = 2, y = 4, z = 7}, {x = 0, y = 2, z = ROOM_OFFSET},
})
validateHub("Upper West", upperHubs.West, {
	{x = -6, y = 4, z = 0}, {x = -ROOM_OFFSET, y = 4, z = 2}, {x = -ROOM_OFFSET, y = 2, z = 0},
})
validateHub("Upper North", upperHubs.North, {
	{x = 0, y = 4, z = -6}, {x = 2, y = 4, z = -7}, {x = 0, y = 2, z = -ROOM_OFFSET},
})
validateHub("Reactor", lowerHubs.Reactor, {
	{x = 3, y = -4, z = 0}, {x = -3, y = -4, z = 0},
	{x = 0, y = -4, z = 3}, {x = 0, y = -2, z = 0},
})
validateHub("Lower East", lowerHubs.East, {
	{x = 6, y = -4, z = 0}, {x = ROOM_OFFSET, y = -4, z = 2}, {x = ROOM_OFFSET, y = -2, z = 0},
})
validateHub("Lower South", lowerHubs.South, {
	{x = 0, y = -4, z = 6}, {x = 2, y = -4, z = 7}, {x = 0, y = -2, z = ROOM_OFFSET},
})
validateHub("Lower West", lowerHubs.West, {
	{x = -6, y = -4, z = 0}, {x = -ROOM_OFFSET, y = -4, z = 2}, {x = -ROOM_OFFSET, y = -2, z = 0},
})
validateHub("Lower North", lowerHubs.North, {
	{x = 0, y = -4, z = -6}, {x = 2, y = -4, z = -7}, {x = 0, y = -2, z = -ROOM_OFFSET},
})

local cellCount = 0
local startKey = cellKey(0, 0, 0)
local firstCell = cells[startKey]
assert(firstCell, "Central hub has no interior cell")
local queue: {Cell} = {firstCell}
local visited: CellSet = {[startKey] = true}
local queueIndex = 1
while queueIndex <= #queue do
	local current = queue[queueIndex]
	queueIndex += 1
	for _, direction in directions do
		local key = cellKey(current.x + direction.x, current.y + direction.y, current.z + direction.z)
		local neighbor = cells[key]
		if neighbor and not visited[key] then
			visited[key] = true
			table.insert(queue, neighbor)
		end
	end
end
for key in cells do
	cellCount += 1
	assert(visited[key], "Arena contains a disconnected interior cell: " .. key)
end

local minX, maxX = math.huge, -math.huge
local minY, maxY = math.huge, -math.huge
local minZ, maxZ = math.huge, -math.huge
for _, cell in cells do
	minX, maxX = math.min(minX, cell.x), math.max(maxX, cell.x)
	minY, maxY = math.min(minY, cell.y), math.max(maxY, cell.y)
	minZ, maxZ = math.min(minZ, cell.z), math.max(maxZ, cell.z)
end
local bounds = Vector3.new(
	(maxX - minX + 1) * CELL_SIZE,
	(maxY - minY + 1) * CELL_SIZE,
	(maxZ - minZ + 1) * CELL_SIZE
)
assert(bounds.X >= 300 and bounds.X <= 360 and bounds.Z >= 300 and bounds.Z <= 360,
	"PvPArena horizontal bounds are outside the planned compact range")
assert(bounds.Y >= 160 and bounds.Y <= 200, "PvPArena vertical bounds are outside the planned range")

local model = Instance.new("Model")
model.Name = "PvPArena"
model.ModelStreamingMode = Enum.ModelStreamingMode.Persistent
model:SetAttribute("BuilderId", "ProjectDescent.BuildPvPArena.v1")
model:SetAttribute("Milestone", "M4")
model:SetAttribute("BuildState", "Building")
model:SetAttribute("CellSize", CELL_SIZE)
model:SetAttribute("InteriorCellCount", cellCount)
model:SetAttribute("ApproxBoundsStuds", bounds)
model:SetAttribute("HasDiagonalTunnel", true)
model.Parent = arena

local walls = Instance.new("Folder")
walls.Name = "HullWalls"
walls.Parent = model
local markers = Instance.new("Folder")
markers.Name = "Markers"
markers.Parent = model
local landmarks = Instance.new("Folder")
landmarks.Name = "Landmarks"
landmarks.Parent = model

local facePlanes: {[string]: FacePlane} = {}
local function tileKey(u: number, v: number): string
	return string.format("%d,%d", u, v)
end
local function addFace(axis: Axis, planeIndex: number, u: number, v: number)
	local key = axis .. ":" .. planeIndex
	local plane = facePlanes[key]
	if not plane then
		plane = {axis = axis, index = planeIndex, tiles = {}}
		facePlanes[key] = plane
	end
	plane.tiles[tileKey(u, v)] = true
end

for _, cell in cells do
	for _, direction in directions do
		if not cells[cellKey(cell.x + direction.x, cell.y + direction.y, cell.z + direction.z)] then
			if direction.x ~= 0 then
				addFace("X", cell.x * 2 + direction.x, cell.y, cell.z)
			elseif direction.y ~= 0 then
				addFace("Y", cell.y * 2 + direction.y, cell.x, cell.z)
			else
				addFace("Z", cell.z * 2 + direction.z, cell.x, cell.y)
			end
		end
	end
end

local wallCount = 0
local function createWall(axis: Axis, planeIndex: number, u: number, v: number, uCount: number, vCount: number)
	local uCenter = (u + (uCount - 1) / 2) * CELL_SIZE
	local vCenter = (v + (vCount - 1) / 2) * CELL_SIZE
	local planeCenter = planeIndex * CELL_SIZE / 2
	local size: Vector3
	local position: Vector3
	if axis == "X" then
		size = Vector3.new(2, uCount * CELL_SIZE, vCount * CELL_SIZE)
		position = ORIGIN + Vector3.new(planeCenter, uCenter, vCenter)
	elseif axis == "Y" then
		size = Vector3.new(uCount * CELL_SIZE, 2, vCount * CELL_SIZE)
		position = ORIGIN + Vector3.new(uCenter, planeCenter, vCenter)
	else
		size = Vector3.new(uCount * CELL_SIZE, vCount * CELL_SIZE, 2)
		position = ORIGIN + Vector3.new(uCenter, vCenter, planeCenter)
	end

	wallCount += 1
	local wall = Instance.new("Part")
	wall.Name = "Panel_" .. wallCount
	wall.Anchored = true
	wall.Size = size
	wall.Position = position
	wall.Material = Enum.Material.Concrete
	wall.Color = if axis == "Y" and planeIndex < 0
		then Color3.fromRGB(47, 62, 78)
		else Color3.fromRGB(69, 88, 108)
	wall.CustomPhysicalProperties = PhysicalProperties.new(1, 0, 0, 100, 100)
	wall.CanTouch = false
	wall.Parent = walls
	if wallCount % 80 == 0 then task.wait() end
end

for _, plane in facePlanes do
	local tiles = plane.tiles
	local tileKeys: {string} = {}
	for key in tiles do table.insert(tileKeys, key) end
	table.sort(tileKeys)
	for _, key in tileKeys do
		if tiles[key] then
			local uString, vString = string.match(key, "^(-?%d+),(-?%d+)$")
			local u, v = tonumber(uString), tonumber(vString)
			assert(u and v, "Invalid wall grid coordinate")
			local uCount = 1
			while tiles[tileKey(u + uCount, v)] do uCount += 1 end
			local vCount = 1
			while true do
				local completeRow = true
				for du = 0, uCount - 1 do
					if not tiles[tileKey(u + du, v + vCount)] then
						completeRow = false
						break
					end
				end
				if not completeRow then break end
				vCount += 1
			end
			for du = 0, uCount - 1 do
				for dv = 0, vCount - 1 do tiles[tileKey(u + du, v + dv)] = nil end
			end
			createWall(plane.axis, plane.index, u, v, uCount, vCount)
		end
	end
end

type MarkerSpec = {name: string, text: string, x: number, y: number, z: number, index: number, color: Color3}
local markerSpecs: {MarkerSpec} = {
	{name = "Spawn_Central", text = "01 / CENTRAL HUB", x = 0, y = 0, z = 0, index = 1, color = Color3.fromRGB(80, 230, 255)},
	{name = "Spawn_CentralEast", text = "02 / CENTRAL HUB", x = 1, y = 0, z = 0, index = 2, color = Color3.fromRGB(116, 206, 255)},
	{name = "Spawn_East", text = "03 / EAST HUB", x = ROOM_OFFSET, y = 0, z = 0, index = 3, color = Color3.fromRGB(255, 184, 92)},
	{name = "Spawn_South", text = "04 / SOUTH HUB", x = 0, y = 0, z = ROOM_OFFSET, index = 4, color = Color3.fromRGB(113, 239, 171)},
	{name = "Spawn_West", text = "05 / WEST HUB", x = -ROOM_OFFSET, y = 0, z = 0, index = 5, color = Color3.fromRGB(179, 144, 255)},
	{name = "Spawn_North", text = "06 / NORTH HUB", x = 0, y = 0, z = -ROOM_OFFSET, index = 6, color = Color3.fromRGB(255, 144, 186)},
	{name = "Spawn_Upper", text = "07 / UPPER LOOP", x = 0, y = 4, z = 0, index = 7, color = Color3.fromRGB(132, 218, 255)},
	{name = "Spawn_Reactor", text = "08 / REACTOR", x = 0, y = -4, z = 0, index = 8, color = Color3.fromRGB(255, 151, 73)},
}
assert(#markerSpecs == 8, "PvPArena must define eight indexed spawn markers")
local spawnCells: CellSet = {}
local spawnIndices: {[number]: boolean} = {}
for _, spec in markerSpecs do
	local key = cellKey(spec.x, spec.y, spec.z)
	assert(cells[key], "Spawn marker is outside the interior: " .. spec.name)
	assert(not spawnCells[key], "Spawn markers must use distinct cells: " .. spec.name)
	assert(spec.index >= 1 and spec.index <= 8 and not spawnIndices[spec.index],
		"Spawn marker indices must be unique values from 1 to 8")
	spawnCells[key] = true
	spawnIndices[spec.index] = true
end
for index = 1, 8 do assert(spawnIndices[index], "Missing spawn marker index " .. index) end

local function createMarker(spec: MarkerSpec): BasePart
	local marker = Instance.new("Part")
	marker.Name = spec.name
	marker.Anchored = true
	marker.Size = Vector3.one
	marker.Transparency = 1
	marker.CanCollide = false
	marker.CanTouch = false
	marker.CanQuery = false
	local position = ORIGIN + Vector3.new(spec.x, spec.y, spec.z) * CELL_SIZE
	local look = if spec.x == 0 and spec.z == 0 then Vector3.xAxis
		else Vector3.new(-spec.x, 0, -spec.z)
	marker.CFrame = CFrame.lookAt(position, position + look)
	marker:SetAttribute("SpawnIndex", spec.index)
	marker:SetAttribute("SpawnPriority", 100)
	marker:SetAttribute("ArenaRole", "PlayerSpawn")
	marker.Parent = markers

	local board = Instance.new("BillboardGui")
	board.Name = "RoomLabel"
	board.Adornee = marker
	board.Size = UDim2.fromOffset(230, 34)
	board.StudsOffsetWorldSpace = Vector3.new(0, 9, 0)
	board.MaxDistance = 150
	board.Parent = marker
	local label = Instance.new("TextLabel")
	label.Name = "Label"
	label.Size = UDim2.fromScale(1, 1)
	label.BackgroundTransparency = 1
	label.TextColor3 = spec.color
	label.TextStrokeTransparency = 0.15
	label.TextSize = 16
	label.Font = Enum.Font.GothamMedium
	label.Text = spec.text
	label.Parent = board
	return marker
end

local spawnMarkers: {BasePart} = {}
for _, spec in markerSpecs do table.insert(spawnMarkers, createMarker(spec)) end

local reactor = Instance.new("Model")
reactor.Name = "ReactorLandmark"
reactor.Parent = landmarks
local core = Instance.new("Part")
core.Name = "Core"
core.Shape = Enum.PartType.Ball
core.Anchored = true
core.Size = Vector3.one * 12
core.Position = ORIGIN + Vector3.new(0, -4 * CELL_SIZE, 0)
core.Material = Enum.Material.Neon
core.Color = Color3.fromRGB(255, 117, 54)
core.CanCollide = false
core.CanTouch = false
core.CanQuery = false
core.Parent = reactor
local light = Instance.new("PointLight")
light.Color = core.Color
light.Brightness = 1.2
light.Range = 40
light.Parent = core
for index = 1, 4 do
	local rail = Instance.new("Part")
	rail.Name = "ContainmentRail_" .. index
	rail.Anchored = true
	rail.Size = Vector3.new(24, 1.5, 1.5)
	rail.Position = core.Position + Vector3.new(0, (index - 2.5) * 5, 0)
	rail.CFrame *= CFrame.Angles(0, math.rad(45 * (index % 2)), 0)
	rail.Material = Enum.Material.Metal
	rail.Color = Color3.fromRGB(96, 116, 134)
	rail.CanCollide = false
	rail.CanTouch = false
	rail.CanQuery = false
	rail.Parent = reactor
end

for _, marker in spawnMarkers do CollectionService:AddTag(marker, "FlightSpawn") end
model:SetAttribute("WallPanelCount", wallCount)
model:SetAttribute("SpawnPointCount", #spawnMarkers)
model:SetAttribute("BuildState", "Ready")

return HttpService:JSONEncode({
	model = model:GetFullName(),
	state = model:GetAttribute("BuildState"),
	interiorCells = cellCount,
	mergedWallPanels = wallCount,
	spawnPoints = #spawnMarkers,
	approxBoundsStuds = {x = bounds.X, y = bounds.Y, z = bounds.Z},
	connectedComponents = 1,
	routes = "central cross + outer loop + upper loop + lower reactor loop + diagonal shortcut + five vertical shafts",
})
