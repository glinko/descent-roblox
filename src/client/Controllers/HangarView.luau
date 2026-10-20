--!strict
-- Hangar presentation helpers. The only world objects are local viewport clones.
local View = {}
View.Cyan = Color3.fromRGB(68,210,255)
View.Text = Color3.fromRGB(226,241,255)
View.Muted = Color3.fromRGB(145,177,198)
View.Green = Color3.fromRGB(65,247,164)
function View.Frame(parent: Instance, name: string, color: Color3?, alpha: number?): Frame
	local f = Instance.new("Frame"); f.Name=name; f.BorderSizePixel=0
	f.BackgroundColor3=color or Color3.fromRGB(5,17,28); f.BackgroundTransparency=alpha or 0; f.Parent=parent
	return f
end
function View.Label(parent: Instance,name:string,text:string,size:number,color:Color3?): TextLabel
	local l=Instance.new("TextLabel"); l.Name=name; l.BackgroundTransparency=1; l.Text=text; l.TextSize=size
	l.TextColor3=color or View.Text; l.Font=Enum.Font.GothamMedium; l.TextXAlignment=Enum.TextXAlignment.Left
	l.TextWrapped=true; l.Parent=parent; return l
end
function View.Border(parent: GuiObject,color:Color3?)
	local corner=Instance.new("UICorner"); corner.CornerRadius=UDim.new(0,10); corner.Parent=parent
	local stroke=Instance.new("UIStroke"); stroke.Color=color or Color3.fromRGB(51,111,145); stroke.Thickness=1.5; stroke.ApplyStrokeMode=Enum.ApplyStrokeMode.Border; stroke.Parent=parent
	local line=View.Frame(parent,"LightEdge",color or View.Cyan,0.25)
	line.Position=UDim2.new(0.04,0,0,0); line.Size=UDim2.new(0.18,0,0,2)
end
function View.Button(parent:Instance,name:string,text:string,color:Color3?): TextButton
	local b=Instance.new("TextButton"); b.Name=name; b.Text=text; b.Font=Enum.Font.GothamBold; b.TextSize=15
	b.TextColor3=View.Text; b.BackgroundColor3=color or Color3.fromRGB(13,33,47); b.BorderSizePixel=0; b.AutoButtonColor=true
	b.Parent=parent; View.Border(b,if color then View.Green else nil)
	return b
end
function View.Image(parent:Instance,name:string,content:Content): ImageLabel
	local im=Instance.new("ImageLabel"); im.Name=name; im.BackgroundTransparency=1; im.ImageContent=content
	im.ScaleType=Enum.ScaleType.Crop; im.Size=UDim2.fromScale(1,1); im.Parent=parent; return im
end
function View.Viewport(parent:Instance,name:string): (ViewportFrame,WorldModel,Camera)
	local vp=Instance.new("ViewportFrame"); vp.Name=name; vp.BackgroundTransparency=1; vp.Size=UDim2.fromScale(1,1)
	vp.Ambient=Color3.fromRGB(150,163,188); vp.LightColor=Color3.fromRGB(255,236,218); vp.LightDirection=Vector3.new(-1,-2,-3); vp.Parent=parent
	-- Viewports need a cubemap of their own for PBR metal reflections.
	local sky=game:GetService("Lighting"):FindFirstChildOfClass("Sky")
	if sky then sky:Clone().Parent=vp end
	local world=Instance.new("WorldModel"); world.Parent=vp
	local camera=Instance.new("Camera"); camera.FieldOfView=34; camera.Parent=vp; vp.CurrentCamera=camera
	return vp,world,camera
end
function View.FitShipCamera(vp:ViewportFrame,camera:Camera,size:Vector3,orientation:CFrame?)
	local aspect=vp.AbsoluteSize.X/math.max(1,vp.AbsoluteSize.Y)
	if aspect<.1 then return end
	local direction=Vector3.new(-3.4,1.8,-4.8).Unit
	local rotation=CFrame.lookAt(direction,Vector3.zero).Rotation
	local tangent=math.tan(math.rad(camera.FieldOfView)/2)
	local distance=0
	for _,x in {-1,1} do for _,y in {-1,1} do for _,z in {-1,1} do
		local corner=rotation:VectorToObjectSpace((orientation or CFrame.identity):VectorToWorldSpace(size*Vector3.new(x,y,z)*.5))
		distance=math.max(distance,corner.Z+math.abs(corner.Y)/tangent,corner.Z+math.abs(corner.X)/(tangent*aspect))
	end end end
	camera.CFrame=CFrame.lookAt(direction*(distance*1.04+.1),Vector3.zero)
end
function View.Pilot(world:WorldModel): (Model,{BasePart})
	local model=Instance.new("Model"); model.Name="PilotMannequin"
	local accents: {BasePart}={}
	local function part(name:string,size:Vector3,pos:Vector3,color:Color3,accent:boolean?): Part
		local p=Instance.new("Part"); p.Name=name; p.Size=size; p.CFrame=CFrame.new(pos); p.Color=color
		p.Material=Enum.Material.SmoothPlastic; p.Anchored=true; p.CanCollide=false; p.CanTouch=false; p.CanQuery=false; p.Parent=model
		if accent then table.insert(accents,p) end; return p
	end
	local ivory=Color3.fromRGB(211,219,226); local dark=Color3.fromRGB(26,33,44); local red=Color3.fromRGB(187,49,52)
	part("Torso",Vector3.new(1.6,1.65,.78),Vector3.new(0,3.3,0),ivory)
	part("ChestPlate",Vector3.new(1.15,.9,.1),Vector3.new(0,3.48,-.43),dark)
	part("ChestStripe",Vector3.new(.26,1.45,.12),Vector3.new(.5,3.4,-.44),red,true)
	part("Belt",Vector3.new(1.6,.3,.85),Vector3.new(0,2.48,0),dark)
	part("Helmet",Vector3.new(1.25,1.18,1.1),Vector3.new(0,4.75,0),ivory).Shape=Enum.PartType.Ball
	part("Visor",Vector3.new(1.18,.4,.23),Vector3.new(0,4.79,-.51),dark)
	local visor=part("VisorLight",Vector3.new(1.05,.055,.04),Vector3.new(0,4.91,-.65),red,true); visor.Material=Enum.Material.Neon
	part("HelmetStripe",Vector3.new(.23,.12,.85),Vector3.new(0,5.3,-.04),red,true)
	for _, side in {-1,1} do
		part("Shoulder",Vector3.new(.74,.7,.87),Vector3.new(side*1.14,3.85,0),ivory)
		part("ShoulderMark",Vector3.new(.52,.16,.08),Vector3.new(side*1.14,4,-.46),red,true)
		part("Arm",Vector3.new(.56,1.05,.62),Vector3.new(side*1.17,3.06,0),dark)
		part("Glove",Vector3.new(.65,.61,.72),Vector3.new(side*1.17,2.43,-.05),ivory)
		part("Leg",Vector3.new(.68,1.55,.75),Vector3.new(side*.43,1.57,0),dark)
		part("Knee",Vector3.new(.65,.65,.16),Vector3.new(side*.43,1.72,-.46),ivory)
		part("Boot",Vector3.new(.74,.61,1),Vector3.new(side*.43,.48,-.15),ivory)
	end
	model.Parent=world; return model,accents
end
return View
