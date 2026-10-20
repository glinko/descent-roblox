--!strict
local Workspace = game:GetService("Workspace")
local HttpService = game:GetService("HttpService")
export type Interior = {origin: Vector3, cellSize: number, cells: {[string]: boolean}, count: number, walls: Instance}
local ArenaGeometry = {}
local cachedInteriors: {[Model]: Interior} = {}
local function key(cell: Vector3): string
	return ("%d,%d,%d"):format(cell.X, cell.Y, cell.Z)
end

function ArenaGeometry.BuildInterior(arena: Model, forceRebuild: boolean?): Interior
	local cached = cachedInteriors[arena]
	if cached and not forceRebuild then return cached end
	local walls = arena:FindFirstChild("HullWalls")
	assert(walls, "Arena has no HullWalls")
	local markers = arena:FindFirstChild("Markers")
	local central = markers and markers:FindFirstChild("Spawn_Central")
	local authoredOrigin = arena:GetAttribute("LayoutOrigin")
	local origin = if typeof(authoredOrigin) == "Vector3" then authoredOrigin
		else if central and central:IsA("BasePart") then central.Position else nil
	assert(origin, "Arena needs LayoutOrigin or Spawn_Central")
	local cellSize = arena:GetAttribute("CellSize")
	assert(typeof(cellSize) == "number" and cellSize > 0, "Arena CellSize is missing")
	local authored = arena:GetAttribute("FlightInteriorJSON")
	if typeof(authored) == "string" and not forceRebuild then
		local ok, data = pcall(function() return HttpService:JSONDecode(authored) end)
		if ok and typeof(data) == "table" and data.wallCount == #walls:GetChildren()
			and data.cellSize == cellSize and typeof(data.cells) == "table"
			and typeof(data.origin) == "table" and typeof(data.count) == "number" and data.count > 0
			and data.origin[1] == origin.X and data.origin[2] == origin.Y and data.origin[3] == origin.Z then
			local result: Interior = {origin = origin, cellSize = cellSize, cells = data.cells, count = data.count, walls = walls}
			cachedInteriors[arena] = result
			arena.Destroying:Once(function() cachedInteriors[arena] = nil end)
			return result
		end
	end
	local low = Vector3.new(math.huge, math.huge, math.huge)
	local high = -low
	for _, part in walls:GetChildren() do
		if part:IsA("BasePart") then low = low:Min(part.Position - part.Size / 2); high = high:Max(part.Position + part.Size / 2) end
	end
	local params = RaycastParams.new()
	params.FilterType = Enum.RaycastFilterType.Include
	params.FilterDescendantsInstances = {walls}
	local directions = {Vector3.xAxis, -Vector3.xAxis, Vector3.yAxis, -Vector3.yAxis, Vector3.zAxis, -Vector3.zAxis}
	local queue = {Vector3.zero}
	local cells: {[string]: boolean} = {[key(Vector3.zero)] = true}
	local head = 1
	while head <= #queue do
		local cell = queue[head]
		local position = origin + cell * cellSize
		for _, direction in directions do
			local nextCell = cell + direction
			local nextKey = key(nextCell)
			local candidate = origin + nextCell * cellSize
			if cells[nextKey] or candidate.X <= low.X or candidate.X >= high.X
				or candidate.Y <= low.Y or candidate.Y >= high.Y or candidate.Z <= low.Z or candidate.Z >= high.Z then continue end
			if not Workspace:Spherecast(position, 3, direction * cellSize, params) then
				cells[nextKey] = true; table.insert(queue, nextCell)
			end
		end
		if head % 100 == 0 then task.wait() end
		head += 1
	end
	local result: Interior = {origin = origin, cellSize = cellSize, cells = cells, count = #queue, walls = walls}
	cachedInteriors[arena] = result
	arena.Destroying:Once(function() cachedInteriors[arena] = nil end)
	return result
end

function ArenaGeometry.Invalidate(arena: Model)
	cachedInteriors[arena] = nil
end

function ArenaGeometry.Bake(arena: Model): number
	local volume = ArenaGeometry.BuildInterior(arena, true)
	arena:SetAttribute("FlightInteriorJSON", HttpService:JSONEncode({cells = volume.cells, count = volume.count,
		origin = {volume.origin.X, volume.origin.Y, volume.origin.Z}, cellSize = volume.cellSize, wallCount = #volume.walls:GetChildren()}))
	return volume.count
end

function ArenaGeometry.Contains(interior: Interior, position: Vector3, radius: number): boolean
	local offset = (position - interior.origin) / interior.cellSize
	local cell = Vector3.new(math.round(offset.X), math.round(offset.Y), math.round(offset.Z))
	if not interior.cells[key(cell)] then return false end
	local params = OverlapParams.new()
	params.FilterType = Enum.RaycastFilterType.Include
	params.FilterDescendantsInstances = {interior.walls}
	local obstacles = interior.walls.Parent and interior.walls.Parent:FindFirstChild("Obstacles")
	if obstacles then params.FilterDescendantsInstances = {interior.walls, obstacles} end
	return #Workspace:GetPartBoundsInRadius(position, radius, params) == 0
end

return ArenaGeometry
