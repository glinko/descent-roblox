--!strict
-- Run once in the local Edit DataModel through Roblox Studio MCP.
-- Adds only tagged M5 pickup spawn markers; it does not edit the M4 hull.

local CollectionService = game:GetService("CollectionService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Workspace = game:GetService("Workspace")
local PickupConfig = require(ReplicatedStorage.Shared.Config.PickupConfig)
local ArenaGeometry = require(ReplicatedStorage.Shared.Math.ArenaGeometry)

local arena = Workspace:FindFirstChild("Arena")
local pvpArena = arena and arena:FindFirstChild("PvPArena")
assert(pvpArena and pvpArena:IsA("Model"), "M4 PvPArena is missing")
assert(pvpArena:GetAttribute("BuildState") == "Ready", "M4 arena is not ready")
local markers = pvpArena:FindFirstChild("Markers")
assert(markers and markers:IsA("Folder"), "M4 arena Markers folder is missing")
local walls = pvpArena:FindFirstChild("HullWalls")
assert(walls and walls:IsA("Folder"), "M4 arena HullWalls folder is missing")

local cellSize = pvpArena:GetAttribute("CellSize")
assert(typeof(cellSize) == "number" and cellSize == 16, "Unexpected M4 cell size")
local spawnCenter = markers:FindFirstChild("Spawn_Central")
assert(spawnCenter and spawnCenter:IsA("BasePart"), "Central arena spawn marker is missing")
local origin = spawnCenter.Position
local specs = PickupConfig.SpawnPoints
local interior = ArenaGeometry.BuildInterior(pvpArena)
for _, spec in specs do
	local position = origin + spec.CellOffset * cellSize
	assert(ArenaGeometry.Contains(interior, position, 3)
		and ArenaGeometry.Contains(interior, position + Vector3.yAxis * PickupConfig.VisualHeight, 3),
		"Pickup must be inside the connected flight volume: " .. spec.Name)
end

local folder = markers:FindFirstChild("PickupSpawns")
if folder then
	assert(folder:IsA("Folder") and #folder:GetChildren() == #specs,
		"PickupSpawns already exists but does not match this builder; inspect it before retrying")
	for _, spec in specs do
		local marker = folder:FindFirstChild(spec.Name)
		assert(marker and marker:IsA("BasePart")
			and marker:GetAttribute("PickupType") == spec.PickupType
			and marker:GetAttribute("PickupIndex") == spec.PickupIndex
			and CollectionService:HasTag(marker, "PickupSpawn"),
			"Existing pickup marker failed verification: " .. spec.Name)
		marker.Position = origin + spec.CellOffset * cellSize
	end
	return "M5 pickup markers already exist and match the builder"
end

local overlap = OverlapParams.new()
overlap.FilterType = Enum.RaycastFilterType.Include
overlap.FilterDescendantsInstances = {walls}
for _, spec in specs do
	local position = origin + spec.CellOffset * cellSize
	assert(#Workspace:GetPartBoundsInRadius(position, 3, overlap) == 0,
		"Pickup marker is blocked by an arena wall: " .. spec.Name)
end

local folderToAdd = Instance.new("Folder")
folderToAdd.Name = "PickupSpawns"
folderToAdd.Parent = markers
for _, spec in specs do
	local marker = Instance.new("Part")
	marker.Name = spec.Name
	marker.Anchored = true
	marker.Size = Vector3.one
	marker.Transparency = 1
	marker.CanCollide = false
	marker.CanTouch = false
	marker.CanQuery = false
	marker.Position = origin + spec.CellOffset * cellSize
	marker:SetAttribute("PickupType", spec.PickupType)
	marker:SetAttribute("PickupIndex", spec.PickupIndex)
	marker:SetAttribute("ArenaRole", "PickupSpawn")
	CollectionService:AddTag(marker, "PickupSpawn")
	marker.Parent = folderToAdd
end

local pickupTypes: {string} = {}
for _, spec in specs do table.insert(pickupTypes, spec.PickupType) end
return {
	folder = folderToAdd:GetFullName(),
	markerCount = #folderToAdd:GetChildren(),
	types = pickupTypes,
}
