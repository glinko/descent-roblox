--!strict
-- Common local DataModel content builder. Editable resources are released after baking.
local Asset=game:GetService("AssetService")
local Encoding=game:GetService("EncodingService")
local Http=game:GetService("HttpService")
local Static={}
function Static.Decode(folder:Instance):buffer
	local list=folder:GetChildren();table.sort(list,function(a,b)return a.Name<b.Name end)
	local chunks:{string}={}
	for _,child in list do assert(child:IsA("ModuleScript"));table.insert(chunks,require(child)) end
	local packed=Encoding:Base64Decode(buffer.fromstring(table.concat(chunks)))
	local n=Encoding:GetDecompressedBufferSize(packed,Enum.CompressionAlgorithm.Zstd)
	assert(n>0 and n<=4500000,"Unexpected static payload size")
	return Encoding:DecompressBuffer(packed,Enum.CompressionAlgorithm.Zstd)
end
function Static.Image(folder:Instance,dimension:number?):Content
	local n=dimension or 512
	local pixels=Static.Decode(folder);assert(buffer.len(pixels)==n*n*4)
	local image=Asset:CreateEditableImage({Size=Vector2.new(n,n)});assert(image,"Static image budget exhausted")
	image:WritePixelsBuffer(Vector2.zero,image.Size,pixels)
	local status,content=Asset:CreateDataModelContentAsync(Content.fromObject(image));image:Destroy()
	assert(status==Enum.CreateContentResult.Success,"Static image bake failed");return content
end
function Static.Mesh(folder:Instance,texture:Content?,collision:boolean?):MeshPart
	local data=Http:JSONDecode(buffer.tostring(Static.Decode(folder)))
	assert(data.faceCount>0 and data.faceCount<20000 and data.vertexCount<65536)
	local p=Encoding:Base64Decode(buffer.fromstring(data.vertices));local ix=Encoding:Base64Decode(buffer.fromstring(data.indices))
	assert(buffer.len(p)==data.vertexCount*32 and buffer.len(ix)==data.faceCount*6)
	local mesh=Asset:CreateEditableMesh();assert(mesh,"Static mesh budget exhausted")
	local vertices:{number}={};local normals:{number}={};local uvs:{number}={}
	for i=1,data.vertexCount do
		local at=(i-1)*32
		vertices[i]=mesh:AddVertex(Vector3.new(-buffer.readf32(p,at),buffer.readf32(p,at+4),-buffer.readf32(p,at+8)))
		local normal=Vector3.new(-buffer.readf32(p,at+12),buffer.readf32(p,at+16),-buffer.readf32(p,at+20))
		normals[i]=mesh:AddNormal(if normal.Magnitude>.001 then normal.Unit else Vector3.yAxis)
		uvs[i]=mesh:AddUV(Vector2.new(buffer.readf32(p,at+24),buffer.readf32(p,at+28)))
		if i%1000==0 then task.wait() end
	end
	for i=1,data.faceCount do
		local at=(i-1)*6;local a=buffer.readu16(ix,at)+1;local b=buffer.readu16(ix,at+2)+1;local c=buffer.readu16(ix,at+4)+1
		assert(a<=data.vertexCount and b<=data.vertexCount and c<=data.vertexCount)
		local face=mesh:AddTriangle(vertices[a],vertices[b],vertices[c]);mesh:SetFaceNormals(face,{normals[a],normals[b],normals[c]});mesh:SetFaceUVs(face,{uvs[a],uvs[b],uvs[c]})
		if i%1000==0 then task.wait() end
	end
	local status,content=Asset:CreateDataModelContentAsync(Content.fromObject(mesh));mesh:Destroy()
	assert(status==Enum.CreateContentResult.Success,"Static mesh bake failed")
	local part=Asset:CreateMeshPartAsync(content,{CollisionFidelity=Enum.CollisionFidelity.Hull})
	part.Size=Vector3.new(data.size[1],data.size[2],data.size[3])
	local offset=data.offset or {0,0,0};part.CFrame=CFrame.new(-offset[1],offset[2],-offset[3])
	part.Color=Color3.new(1,1,1);part.Material=Enum.Material.SmoothPlastic
	if texture then part.TextureContent=texture end
	part.Anchored=true;part.Massless=true;part.CanCollide=collision==true;part.CanQuery=false;part.CanTouch=false;part.CastShadow=false;part.DoubleSided=true
	part:SetAttribute("TriangleCount",data.faceCount);part:SetAttribute("VertexCount",data.vertexCount)
	return part
end
return Static
