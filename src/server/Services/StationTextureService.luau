--!strict
-- Two shared static images, applied only to faces adjacent to playable interior.
local AssetService = game:GetService("AssetService")
local EncodingService = game:GetService("EncodingService")
local HttpService = game:GetService("HttpService")
local Station = {}
local TILE = 32
local BUILDER = "StationWallTextures.v1"

function Station.BuildContents(): {[string]: Content}
	local contents: {[string]: Content} = {}
	for _, folder in game.ServerScriptService.Assets.StationTextureData:GetChildren() do
		assert(folder:IsA("Folder"), "Each image has a packed chunk folder")
		local sources = folder:GetChildren()
		table.sort(sources, function(a, b) return a.Name < b.Name end)
		local chunks: {string} = {}
		for _, source in sources do
			assert(source:IsA("ModuleScript"), "Only pixel modules belong here")
			table.insert(chunks, require(source))
		end
		local compressed = EncodingService:Base64Decode(buffer.fromstring(table.concat(chunks)))
		assert(EncodingService:GetDecompressedBufferSize(compressed, Enum.CompressionAlgorithm.Zstd) == 512 * 512 * 4)
		local pixels = EncodingService:DecompressBuffer(compressed, Enum.CompressionAlgorithm.Zstd)
		local image = AssetService:CreateEditableImage({Size = Vector2.new(512, 512)})
		assert(image, "Station texture memory budget exhausted")
		image:WritePixelsBuffer(Vector2.zero, image.Size, pixels)
		local status, content = AssetService:CreateDataModelContentAsync(Content.fromObject(image))
		assert(status == Enum.CreateContentResult.Success, "Texture bake failed: " .. tostring(status))
		contents[folder.Name] = content
		image:Destroy()
		task.wait()
	end
	assert(contents.light and contents.dark, "Both station textures are required")
	return contents
end

function Station.Apply(contents: {[string]: Content}): number
	local arena = workspace.Arena.PvPArena
	local interior = HttpService:JSONDecode(arena:GetAttribute("FlightInteriorJSON"))
	local origin = Vector3.new(interior.origin[1], interior.origin[2], interior.origin[3])
	local faces = {
		{Enum.NormalId.Right, Vector3.xAxis, Vector3.zAxis, -Vector3.yAxis},
		{Enum.NormalId.Left, -Vector3.xAxis, -Vector3.zAxis, -Vector3.yAxis},
		{Enum.NormalId.Top, Vector3.yAxis, Vector3.xAxis, Vector3.zAxis},
		{Enum.NormalId.Bottom, -Vector3.yAxis, Vector3.xAxis, -Vector3.zAxis},
		{Enum.NormalId.Back, Vector3.zAxis, -Vector3.xAxis, -Vector3.yAxis},
		{Enum.NormalId.Front, -Vector3.zAxis, Vector3.xAxis, -Vector3.yAxis},
	}
	local count = 0
	for index, wall in arena.HullWalls:GetChildren() do
		if not wall:IsA("BasePart") then continue end
		local textures = {}
		for _, face in faces do
			local normal = face[2] :: Vector3
			-- Only the two broad faces of each thin panel need texture draw calls.
			if math.abs(wall.Size:Dot(normal)) > 2.1 then continue end
			local worldNormal = wall.CFrame:VectorToWorldSpace(normal)
			local cell = (wall.Position + worldNormal * interior.cellSize / 2 - origin) / interior.cellSize
			local key = ("%d,%d,%d"):format(math.round(cell.X), math.round(cell.Y), math.round(cell.Z))
			if not interior.cells[key] then continue end
			local texture = Instance.new("Texture")
			texture.Name = "StationSkin_" .. (face[1] :: Enum.NormalId).Name
			texture.Face = face[1] :: Enum.NormalId
			local variant = if wall.Position.Y < 125 or wall.Position.X < 420 then "dark" else "light"
			texture.ColorMapContent = contents[variant]
			texture.StudsPerTileU = TILE; texture.StudsPerTileV = TILE
			local u = wall.CFrame:VectorToWorldSpace(face[3] :: Vector3)
			local v = wall.CFrame:VectorToWorldSpace(face[4] :: Vector3)
			local corner = wall.Position - u * math.abs(wall.Size:Dot(face[3] :: Vector3)) / 2 - v * math.abs(wall.Size:Dot(face[4] :: Vector3)) / 2
			texture.OffsetStudsU = -corner:Dot(u) % TILE
			texture.OffsetStudsV = -corner:Dot(v) % TILE
			texture.Color3 = wall.Color:Lerp(Color3.new(1, 1, 1), 0.9)
			texture.Transparency = 0; texture.ZIndex = 1
			texture:SetAttribute("BuilderId", BUILDER); texture:SetAttribute("Variant", variant)
			table.insert(textures, texture)
		end
		-- Replace only our own previous pass; preserve unrelated wall children.
		for _, child in wall:GetChildren() do
			if child:IsA("Texture") and child:GetAttribute("BuilderId") == BUILDER then child:Destroy() end
		end
		for _, texture in textures do texture.Parent = wall; count += 1 end
		if index % 100 == 0 then task.wait() end
	end
	arena:SetAttribute("StationTextureVersion", 1)
	arena:SetAttribute("StationTexturedFaces", count)
	return count
end

function Station.Start()
	local count = Station.Apply(Station.BuildContents())
	print(("[Project Descent] station textures ready (2 shared images / %d interior faces)"):format(count))
end
return Station
