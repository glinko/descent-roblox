--!strict
-- Spaceship by Darren McNerney 3D, CC BY 4.0. Static geometry and UV atlas.
local AssetService = game:GetService("AssetService")
local EncodingService = game:GetService("EncodingService")
local HttpService = game:GetService("HttpService")
local ServerStorage = game:GetService("ServerStorage")
local Visual = {}

local function unpackData(folder: Folder): buffer
	local sources = folder:GetChildren()
	table.sort(sources, function(a,b) return a.Name < b.Name end)
	local chunks: {string} = {}
	for _, source in sources do
		assert(source:IsA("ModuleScript"), "Only asset data modules are accepted")
		table.insert(chunks, require(source))
	end
	local compressed = EncodingService:Base64Decode(buffer.fromstring(table.concat(chunks)))
	local size = EncodingService:GetDecompressedBufferSize(compressed, Enum.CompressionAlgorithm.Zstd)
	assert(size and size > 0 and size <= 2000000, "Unexpected default ship data size")
	return EncodingService:DecompressBuffer(compressed, Enum.CompressionAlgorithm.Zstd)
end

function Visual.BuildTemplate(): MeshPart
	local source = game.ServerScriptService.Assets.DefaultShipData
	local data = HttpService:JSONDecode(buffer.tostring(unpackData(source.Geometry)))
	assert(data.faceCount == 1733 and data.vertexCount == 2906, "Incomplete supplied ship geometry")
	local rawVertices = EncodingService:Base64Decode(buffer.fromstring(data.vertices))
	local rawFaces = EncodingService:Base64Decode(buffer.fromstring(data.indices))
	assert(buffer.len(rawVertices) == data.vertexCount * 32 and buffer.len(rawFaces) == data.faceCount * 6)
	local mesh = AssetService:CreateEditableMesh()
	assert(mesh, "Ship mesh budget exhausted")
	local vertices: {number} = {}; local normals: {number} = {}; local uvs: {number} = {}
	for i=1,data.vertexCount do
		local at = (i-1)*32
		vertices[i] = mesh:AddVertex(Vector3.new(buffer.readf32(rawVertices,at),buffer.readf32(rawVertices,at+4),buffer.readf32(rawVertices,at+8)))
		local normal = Vector3.new(buffer.readf32(rawVertices,at+12),buffer.readf32(rawVertices,at+16),buffer.readf32(rawVertices,at+20))
		normals[i] = mesh:AddNormal(if normal.Magnitude > 0.001 then normal.Unit else Vector3.yAxis)
		uvs[i] = mesh:AddUV(Vector2.new(buffer.readf32(rawVertices,at+24),buffer.readf32(rawVertices,at+28)))
		if i % 1000 == 0 then task.wait() end
	end
	for i=1,data.faceCount do
		local at = (i-1)*6
		local a=buffer.readu16(rawFaces,at)+1; local b=buffer.readu16(rawFaces,at+2)+1; local c=buffer.readu16(rawFaces,at+4)+1
		local face = mesh:AddTriangle(vertices[a],vertices[b],vertices[c])
		mesh:SetFaceNormals(face,{normals[a],normals[b],normals[c]})
		mesh:SetFaceUVs(face,{uvs[a],uvs[b],uvs[c]})
		if i % 1000 == 0 then task.wait() end
	end
	local status, meshContent = AssetService:CreateDataModelContentAsync(Content.fromObject(mesh))
	assert(status == Enum.CreateContentResult.Success, "Ship mesh bake failed: " .. tostring(status))
	local pixels = unpackData(source.Albedo)
	assert(buffer.len(pixels) == 512 * 512 * 4, "Unexpected ship atlas size")
	local image = AssetService:CreateEditableImage({Size=Vector2.new(512,512)})
	assert(image, "Ship texture budget exhausted")
	image:WritePixelsBuffer(Vector2.zero,image.Size,pixels)
	local imageStatus, imageContent = AssetService:CreateDataModelContentAsync(Content.fromObject(image))
	assert(imageStatus == Enum.CreateContentResult.Success, "Ship image bake failed: " .. tostring(imageStatus))
	local part = AssetService:CreateMeshPartAsync(meshContent)
	part.Name = "DefaultShipTemplate"; part.Size = Vector3.new(data.size[1],data.size[2],data.size[3])
	part.TextureContent = imageContent; part.CFrame = CFrame.identity
	part.Anchored = true; part.Massless = true; part.CanCollide = false; part.CanTouch = false; part.CanQuery = false
	part.Color = Color3.new(1,1,1); part.Material = Enum.Material.SmoothPlastic
	part.CastShadow = false; part.DoubleSided = true
	part:SetAttribute("AssetKey","DarrenSpaceship"); part:SetAttribute("TriangleCount",1733)
	part:SetAttribute("Author","Darren McNerney 3D"); part:SetAttribute("License","CC-BY-4.0")
	part:SetAttribute("Source","https://sketchfab.com/3d-models/spaceship-70e786969e70447c86bc4168df8ccbcd")
	local old = ServerStorage:FindFirstChild(part.Name)
	if old then old:Destroy() end
	part.Parent = ServerStorage
	mesh:Destroy(); image:Destroy()
	return part
end

function Visual.Start()
	Visual.BuildTemplate()
	print("[Project Descent] default Spaceship ready (1733 triangles / 512px atlas)")
end
return Visual
