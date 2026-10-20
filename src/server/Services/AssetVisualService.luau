--!strict
-- Licensed geometry is baked once per DataModel and shared by all its clones.
-- Opaque mesh content is session scoped; persisted vertex data restores it on startup.
local AssetService = game:GetService("AssetService")
local ServerStorage = game:GetService("ServerStorage")
local HttpService = game:GetService("HttpService")
local Visuals = {}

function Visuals.BuildTemplates(): Folder
	local old = ServerStorage:FindFirstChild("CC0Templates")
	if old then old:Destroy() end
	local templates = Instance.new("Folder")
	templates.Name = "CC0Templates"
	templates.Parent = ServerStorage
	local geometry = require(game.ServerScriptService.Assets.CC0MeshData)
	for _, encoded in geometry do
		local data = HttpService:JSONDecode(encoded)
		local mesh = AssetService:CreateEditableMesh()
		assert(mesh, "CC0 geometry memory budget exhausted")
		local vertices: {number} = {}; local normals: {number} = {}; local colors: {number} = {}
		for i, v in data.vertices do
			vertices[i] = mesh:AddVertex(Vector3.new(v[1], v[2], v[3]))
			local normal = Vector3.new(v[4], v[5], v[6])
			normals[i] = mesh:AddNormal(if normal.Magnitude > 0.001 then normal.Unit else Vector3.yAxis)
			colors[i] = mesh:AddColor(Color3.new(v[7], v[8], v[9]), 1)
		end
		for _, f in data.faces do
			local face = mesh:AddTriangle(vertices[f[1]], vertices[f[2]], vertices[f[3]])
			mesh:SetFaceNormals(face, {normals[f[1]], normals[f[2]], normals[f[3]]})
			mesh:SetFaceColors(face, {colors[f[1]], colors[f[2]], colors[f[3]]})
		end
		local status, content = AssetService:CreateDataModelContentAsync(Content.fromObject(mesh))
		assert(status == Enum.CreateContentResult.Success, "CC0 bake failed: " .. tostring(status))
		local part = AssetService:CreateMeshPartAsync(content)
		part.Name = data.name; part.Size = Vector3.new(data.size[1], data.size[2], data.size[3])
		part.Anchored = true; part.CanCollide = false; part.CanTouch = false; part.CanQuery = false
		part.CastShadow = false; part.DoubleSided = true; part.Material = Enum.Material.SmoothPlastic
		part.Color = Color3.new(1, 1, 1)
		part:SetAttribute("AssetKey", data.name); part:SetAttribute("License", "CC0-1.0")
		part:SetAttribute("TriangleCount", #data.faces); part.Parent = templates
		mesh:Destroy()
		task.wait()
	end
	return templates
end

function Visuals.ApplyScene(templates: Folder): Folder
	local arena = workspace.Arena.PvPArena
	local old = arena:FindFirstChild("LicensedArt")
	if old then
		assert(old:GetAttribute("BuilderId") == "CC0Art.v1", "Preserve unknown art folder")
		old:Destroy()
	end
	local folder = Instance.new("Folder"); folder.Name = "LicensedArt"
	folder:SetAttribute("BuilderId", "CC0Art.v1"); folder.Parent = arena
	local placementSource = game.ServerScriptService.Assets.CC0Placements:Clone()
	local placements = require(placementSource)
	placementSource:Destroy()
	for index, spec in placements do
		local template = templates:FindFirstChild(spec.key) :: MeshPart?
		assert(template, "Missing CC0 template: " .. spec.key)
		local part = template:Clone()
		part.Name = spec.key .. "_" .. index
		part.Size = Vector3.new(spec.size[1], spec.size[2], spec.size[3])
		part.CFrame = CFrame.new(table.unpack(spec.frame))
		part.Parent = folder
	end
	folder:SetAttribute("MeshCount", #placements)
	return folder
end

function Visuals.Start()
	local templates = Visuals.BuildTemplates()
	Visuals.ApplyScene(templates)
	print("[Project Descent] CC0 art ready (6 shared mesh templates)")
end
return Visuals
