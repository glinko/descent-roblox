--!strict
-- Supplied SciFi Reactor Core by iedalton, CC BY 4.0. Geometry is not simplified.
local AssetService = game:GetService("AssetService")
local EncodingService = game:GetService("EncodingService")
local HttpService = game:GetService("HttpService")
local ServerStorage = game:GetService("ServerStorage")
local configSource = game.ReplicatedStorage.Shared.Config.ReactorConfig:Clone()
local Config = require(configSource)
configSource:Destroy() -- Edit preview must pick up the current authored settings.
local Reactor = {}
local SOURCE = "https://sketchfab.com/3d-models/scifi-reactor-core-b3fe00d6b73841a0b6b3a288efc03668"

function Reactor.BuildTemplate(): Model
	local template = Instance.new("Model"); template.Name = "ReactorVisualTemplate"
	local root = Instance.new("Part")
	root.Name = "Origin"; root.Size = Vector3.one; root.Transparency = 1
	root.Anchored = true; root.CanCollide = false; root.CanTouch = false; root.CanQuery = false
	root.CFrame = CFrame.identity; root.Parent = template; template.PrimaryPart = root
	local sources = game.ServerScriptService.Assets.ReactorGeometry:GetChildren()
	table.sort(sources, function(a, b) return a.Name < b.Name end)
	local triangleCount = 0
	for _, source in sources do
		assert(source:IsA("ModuleScript"), "Only geometry modules belong in ReactorGeometry")
		local data = HttpService:JSONDecode(require(source))
		assert(data.faceCount <= 12000, "Reactor mesh batch exceeds budget")
		local rawVertices = EncodingService:Base64Decode(buffer.fromstring(data.vertices))
		local rawFaces = EncodingService:Base64Decode(buffer.fromstring(data.indices))
		assert(buffer.len(rawVertices) == data.vertexCount * 27 and buffer.len(rawFaces) == data.faceCount * 6)
		local mesh = AssetService:CreateEditableMesh()
		assert(mesh, "Reactor mesh memory budget exhausted")
		local vertices: {number} = {}; local normals: {number} = {}; local colors: {number} = {}
		for i = 1, data.vertexCount do
			local at = (i - 1) * 27
			vertices[i] = mesh:AddVertex(Vector3.new(buffer.readf32(rawVertices, at), buffer.readf32(rawVertices, at + 4), buffer.readf32(rawVertices, at + 8)))
			local normal = Vector3.new(buffer.readf32(rawVertices, at + 12), buffer.readf32(rawVertices, at + 16), buffer.readf32(rawVertices, at + 20))
			normals[i] = mesh:AddNormal(normal.Unit)
			colors[i] = mesh:AddColor(if data.material == "Bulb" then Config.CoreColor else Color3.fromRGB(buffer.readu8(rawVertices, at + 24), buffer.readu8(rawVertices, at + 25), buffer.readu8(rawVertices, at + 26)), 1)
			if i % 1000 == 0 then task.wait() end
		end
		for i = 1, data.faceCount do
			local at = (i - 1) * 6
			local a = buffer.readu16(rawFaces, at) + 1; local b = buffer.readu16(rawFaces, at + 2) + 1; local c = buffer.readu16(rawFaces, at + 4) + 1
			local face = mesh:AddTriangle(vertices[a], vertices[b], vertices[c])
			mesh:SetFaceNormals(face, {normals[a], normals[b], normals[c]})
			mesh:SetFaceColors(face, {colors[a], colors[b], colors[c]})
			if i % 1000 == 0 then task.wait() end
		end
		local status, content = AssetService:CreateDataModelContentAsync(Content.fromObject(mesh))
		assert(status == Enum.CreateContentResult.Success, "Reactor bake failed: " .. tostring(status))
		local part = AssetService:CreateMeshPartAsync(content)
		part.Name = data.name; part.Size = Vector3.new(data.size[1], data.size[2], data.size[3])
		part.CFrame = CFrame.new(data.offset[1], data.offset[2], data.offset[3])
		part.Anchored = true; part.CanCollide = false; part.CanTouch = false; part.CanQuery = false
		part.CastShadow = false; part.DoubleSided = true; part.Color = Color3.new(1, 1, 1)
		part.Material = if data.material == "Bulb" then Enum.Material.Neon elseif data.material == "Plastic" or data.material == "Rubber" then Enum.Material.SmoothPlastic else Enum.Material.Metal
		part:SetAttribute("TriangleCount", data.faceCount); part.Parent = template
		if data.material == "Bulb" then
			local light = Instance.new("PointLight"); light.Name = "CoreGlow"
			light.Color = Config.CoreColor; light.Brightness = 2; light.Range = 28; light.Shadows = false; light.Parent = part
		end
		triangleCount += data.faceCount; mesh:Destroy(); task.wait()
	end
	assert(triangleCount == 61296 and #sources == 9, "Reactor geometry incomplete")
	template:SetAttribute("License", "CC-BY-4.0"); template:SetAttribute("Author", "iedalton")
	template:SetAttribute("Source", SOURCE); template:SetAttribute("TriangleCount", triangleCount)
	local old = ServerStorage:FindFirstChild(template.Name)
	if old then old:Destroy() end
	template.Parent = ServerStorage
	return template
end

function Reactor.Apply(template: Model): Model
	local landmark = workspace.Arena.PvPArena.Landmarks.ReactorLandmark
	local core = landmark:FindFirstChild("Core") :: BasePart?
	assert(core, "Original reactor anchor is required")
	local replacement = template:Clone(); replacement.Name = "SciFiReactorCore"
	replacement:SetAttribute("BuilderId", "IedaltonReactor.v1")
	replacement:ScaleTo(Config.Scale)
	replacement:PivotTo(CFrame.new(Config.MountCenter) * Config.MountRotation)
	local old = landmark:FindFirstChild(replacement.Name)
	if old then assert(old:GetAttribute("BuilderId") == "IedaltonReactor.v1"); old:Destroy() end
	replacement.Parent = landmark
	local obstacles = workspace.Arena.PvPArena:FindFirstChild("Obstacles")
	if not obstacles then obstacles = Instance.new("Folder"); obstacles.Name = "Obstacles"; obstacles.Parent = workspace.Arena.PvPArena end
	local previousMount = obstacles:FindFirstChild("ReactorWallMount")
	if previousMount then assert(previousMount:GetAttribute("BuilderId") == "ReactorMount.v1"); previousMount:Destroy() end
	local mount = Instance.new("Model"); mount.Name = "ReactorWallMount"; mount:SetAttribute("BuilderId","ReactorMount.v1")
	local function block(name: string, size: Vector3, position: Vector3, invisible: boolean): Part
		local part = Instance.new("Part"); part.Name = name; part.Size = size; part.Position = position
		part.Anchored = true; part.CanCollide = true; part.CanQuery = true; part.CanTouch = false
		part.CastShadow = false; part.Color = Color3.fromRGB(51,67,78); part.Material = Enum.Material.Metal
		part.Transparency = if invisible then 1 else 0
		part.CustomPhysicalProperties = PhysicalProperties.new(1,0,0,100,100); part.Parent = mount
		return part
	end
	block("PressureVessel",Config.VesselSize,Config.VesselCenter,true)
	block("WallBackplate",Config.BackplateSize,Config.BackplateCenter,false)
	for _, y in {85,107} do for _, z in {511,529} do
		block("MountStrut",Vector3.new(24,0.8,0.8),Vector3.new(538.5,y,z),false)
	end end
	mount.Parent = obstacles
	for _, lamp in core:GetChildren() do if lamp:IsA("PointLight") then lamp.Enabled = false end end
	-- Keep Core as the stable anchor; hide the old sphere/rails only after success.
	for _, object in landmark:GetChildren() do
		if object:IsA("BasePart") and (object.Name == "Core" or object.Name:match("^ContainmentRail_")) then
			object.Transparency = 1
		end
	end
	return replacement
end

function Reactor.Start()
	local startedAt = os.clock()
	local template = Reactor.BuildTemplate()
	Reactor.Apply(template)
	print(("[Project Descent] iedalton reactor ready (61296 triangles / 9 meshes / %.2fs)"):format(os.clock() - startedAt))
end
return Reactor
