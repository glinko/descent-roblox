--!strict
-- Local cosmetic physics only. No Remote:FireServer or gameplay damage is performed.
local RS=game:GetService("ReplicatedStorage")
local Players=game:GetService("Players")
local Tween=game:GetService("TweenService")
local Debris=game:GetService("Debris")
local Run=game:GetService("RunService")
local Config=require(RS.Shared.Config.DestructionConfig)
local Catalog=require(RS.Shared.Config.ShipCatalog)
local Audio=require(RS.Shared.Config.AudioConfig)
local Flight=require(script.Parent.FlightController)
local Settings=require(script.Parent.PilotSettings)
local Controller={}
local started=false
local activeExplosions=0
local activeImpacts=0
local seen:{[number]:boolean}={}
local seenOrder:{number}={}
local random=Random.new()
type Sprite={image:ImageLabel,started:number,duration:number}
local sprites:{[BillboardGui]:Sprite}={}
local function assets():Folder?
	local a=RS:FindFirstChild("DestructionAssets")
	return if a and a:GetAttribute("Ready")==true then a :: Folder else nil
end
local function visible(position:Vector3):boolean
	local camera=workspace.CurrentCamera
	return camera~=nil and (camera.CFrame.Position-position).Magnitude<Config.MaxDistance
end
local function host(parent:Instance,position:Vector3):Part
	local p=Instance.new("Part");p.Name="FXOrigin";p.Size=Vector3.one*.1;p.Transparency=1
	p.Anchored=true;p.CanCollide=false;p.CanQuery=false;p.CanTouch=false;p.CastShadow=false;p.CFrame=CFrame.new(position);p.Parent=parent
	return p
end
local function flipbook(parent:Instance,id:string,size:number,count:number,locked:boolean?):Instance?
	local a=assets();local image=a and a.VFX:FindFirstChild(id)
	if not image or not image:IsA("Decal")then return nil end
	-- This Studio's ParticleEmitter accepts the Content property but cannot resolve
	-- Opaque/Object textures (Texture stays empty). BillboardGui can render them.
	if image.ColorMapContent.SourceType~=Enum.ContentSourceType.Uri then
		local last:BillboardGui?=nil
		for _=1,count do
			local gui=Instance.new("BillboardGui");gui.Name=id;gui.Size=UDim2.new(size,0,size,0)
			gui.LightInfluence=0;gui.AlwaysOnTop=false;gui.MaxDistance=Config.MaxDistance;gui.Parent=parent
			gui:SetAttribute("FlipbookFrames",16)
			local label=Instance.new("ImageLabel");label.Name="FlipbookFrame";label.Size=UDim2.fromScale(1,1);label.BackgroundTransparency=1
			label.ImageContent=image.ColorMapContent;label.ImageRectSize=Vector2.new(256,256);label.ImageRectOffset=Vector2.zero
			label.ImageTransparency=if Settings.Get("ReducedFlashes")==1 then .65 else .08;label.Rotation=random:NextNumber(-25,25);label.Parent=gui
			sprites[gui]={image=label,started=os.clock(),duration=image:GetAttribute("Duration") :: number};last=gui
		end
		return last
	end
	local e=Instance.new("ParticleEmitter");e.Name=id;e.TextureContent=image.ColorMapContent
	e.Enabled=false;e.Rate=0;e.FlipbookLayout=Enum.ParticleFlipbookLayout.Grid4x4
	e.FlipbookMode=Enum.ParticleFlipbookMode.OneShot;e.FlipbookStartRandom=false;e.FlipbookBlendFrames=true
	e.Lifetime=NumberRange.new(image:GetAttribute("Duration") :: number);e.Speed=NumberRange.new(0)
	e.LockedToPart=locked==true;e.LightEmission=if id=="Shared_Smoke"then .1 else 1;e.LightInfluence=0
	e.Size=NumberSequence.new(size);e.Rotation=NumberRange.new(-25,25)
	e.Transparency=NumberSequence.new(if Settings.Get("ReducedFlashes")==1 then .65 else .08)
	e.Parent=parent;e:Emit(count);return e
end
local function sparks(parent:Instance,color:Color3,count:number)
	local e=Instance.new("ParticleEmitter");e.Name="Sparks";e.Texture="rbxasset://textures/particles/sparkles_main.dds"
	e.Rate=0;e.Enabled=false;e.Color=ColorSequence.new(color);e.LightEmission=1;e.LightInfluence=0
	e.Lifetime=NumberRange.new(.2,.65);e.Speed=NumberRange.new(4,12);e.SpreadAngle=Vector2.new(75,75)
	e.Drag=3;e.EmissionDirection=Enum.NormalId.Front;e.Size=NumberSequence.new({NumberSequenceKeypoint.new(0,.14),NumberSequenceKeypoint.new(1,0)})
	e.Transparency=NumberSequence.new({NumberSequenceKeypoint.new(0,.15),NumberSequenceKeypoint.new(1,1)});e.Parent=parent;e:Emit(count)
end
local function pulse(parent:Instance,frame:CFrame,color:Color3,diameter:number,lifetime:number):Part
	local p=host(parent,frame.Position);p.Name="EnergyWave";p.CFrame=frame;p.Shape=Enum.PartType.Ball
	p.Color=color;p.Material=Enum.Material.Neon;p.Size=Vector3.one*.5
	p.Transparency=if Settings.Get("ReducedFlashes")==1 then .85 else .5
	Tween:Create(p,TweenInfo.new(lifetime,Enum.EasingStyle.Quad,Enum.EasingDirection.Out),{Size=Vector3.one*diameter,Transparency=1}):Play()
	Debris:AddItem(p,lifetime+.1);return p
end
function Controller.Impact(data:any)
	if typeof(data)~="table" or typeof(data.position)~="Vector3" or not visible(data.position) or activeImpacts>=Config.MaxImpacts then return end
	activeImpacts+=1
	local ship=data.ship
	if typeof(ship)=="Instance" and ship:IsA("Model") and ship:GetAttribute("OwnerUserId")==Players.LocalPlayer.UserId then ship=Flight.GetVisualShip() or ship end
	local root=if typeof(ship)=="Instance" and ship:IsA("Model")then ship.PrimaryPart else nil
	local normal=if typeof(data.normal)=="Vector3" and data.normal.Magnitude>.01 then data.normal.Unit else Vector3.yAxis
	local position=data.position
	if root and typeof(data.localPosition)=="Vector3" then position=root.CFrame:PointToWorldSpace(data.localPosition)end
	if root and typeof(data.localNormal)=="Vector3" then normal=root.CFrame:VectorToWorldSpace(data.localNormal)end
	local origin=host(workspace,position)
	local attachment=Instance.new("Attachment");attachment.Parent=origin
	attachment.CFrame=CFrame.lookAt(Vector3.zero,normal)
	local linked:Attachment?=nil
	if root then
		linked=Instance.new("Attachment");linked.Name="LocalDamageFX";linked.CFrame=root.CFrame:ToObjectSpace(CFrame.lookAt(position,position+normal));linked.Parent=root
	end
	local target=linked or attachment
	if data.shield==true then flipbook(target,"Shared_ShieldHit",3.4,1,true) end
	if data.damageType=="Missile"then
		flipbook(attachment,"Shared_MissileHit",4.5,1);sparks(attachment,Color3.fromRGB(255,180,95),12)
		pulse(origin,CFrame.new(position),Color3.fromRGB(255,160,80),5,.3)
		flipbook(attachment,"Shared_Smoke",2.3,1)
	else
		flipbook(target,"Shared_LaserHit",1.1,1,true);sparks(target,Color3.fromRGB(255,200,120),4)
	end
	Debris:AddItem(origin,1.7);if linked then Debris:AddItem(linked,1.7)end
	task.delay(1.7,function()activeImpacts-=1 end)
end
local function sound(parent:Instance)
	-- Reuse the already approved damage cue as a low, spatial destruction layer.
	local cue=Audio.HullHit;if not cue then return end
	local s=Instance.new("Sound");s.Name="DestructionSound";s.SoundId=cue.SoundId;s.Volume=.5;s.PlaybackSpeed=.6
	s.RollOffMinDistance=8;s.RollOffMaxDistance=90;s.Parent=parent;s:Play()
end
function Controller.DestroyShip(data:any)
	if typeof(data)~="table" or typeof(data.cframe)~="CFrame" or typeof(data.sequence)~="number" then return end
	if seen[data.sequence]then return end
	seen[data.sequence]=true;table.insert(seenOrder,data.sequence);if #seenOrder>128 then seen[table.remove(seenOrder,1)]=nil end
	local a=assets();local spec=Catalog.Definitions[data.shipId]
	if not a or not spec or not visible(data.cframe.Position) or activeExplosions>=Config.MaxExplosions then return end
	local template=a.Wreckage:FindFirstChild(data.shipId);if not template or not template:IsA("Model")then return end
	local frame=data.cframe;local velocity=if typeof(data.velocity)=="Vector3"then data.velocity else Vector3.zero
	local own=Flight.GetVisualShip()
	if data.ownerUserId==Players.LocalPlayer.UserId and own and own.PrimaryPart and own:GetAttribute("ShipLife")==data.life then
		frame=own.PrimaryPart.CFrame;velocity=Flight.GetPredictedVelocity()
		for _,p in own:GetDescendants()do
			if p:IsA("BasePart")then p.LocalTransparencyModifier=1
			elseif p:IsA("Beam") or p:IsA("Trail") or p:IsA("ParticleEmitter")then p.Enabled=false end
		end
	end
	activeExplosions+=1
	local scale=if typeof(data.scale)=="number"then math.clamp(data.scale,.1,2)else 1
	local wreck=template:Clone();wreck.Name="LocalWreckage_"..data.shipId;wreck:ScaleTo(scale);wreck:PivotTo(frame);wreck.Parent=workspace
	wreck:SetAttribute("ClientCosmetic",true);wreck:SetAttribute("DamageType",data.damageType)
	local styles=Config.Styles :: {[string]:{Effect:string,Color:Color3}}
	local style=styles[spec.EffectStyle] or Config.Styles.Mechanical
	local coreOffset=template:GetAttribute("CoreOffset") :: Vector3
	local center=frame:PointToWorldSpace(coreOffset*scale)
	local origin=host(wreck,center);local attachment=Instance.new("Attachment");attachment.Parent=origin
	pulse(wreck,CFrame.new(center),style.Color,2,.14)
	if spec.EffectStyle=="Energy"then
		local core=host(wreck,center);core.Name="CollapsingPlasmaCore";core.Shape=Enum.PartType.Ball;core.Material=Enum.Material.Neon;core.Color=style.Color;core.Transparency=.1
		core.Size=Vector3.one*math.max(.2,(template:GetAttribute("CoreRadius") :: number)*scale*2)
		Tween:Create(core,TweenInfo.new(.55,Enum.EasingStyle.Quad,Enum.EasingDirection.In),{Size=Vector3.one*.04,Transparency=1}):Play()
	end
	task.delay(.12,function()
		if not wreck.Parent then return end
		flipbook(attachment,style.Effect,7*scale,1);sparks(attachment,style.Color,if Settings.Get("ReducedFlashes")==1 then 8 else 20);sound(origin)
		pulse(wreck,CFrame.new(center),style.Color,8*scale,.45)
		local collisions=0
		for _,fragment in wreck:GetChildren()do
			if not fragment:IsA("Model")then continue end
			local root=fragment.PrimaryPart;if not root then continue end
			if fragment:GetAttribute("Collapse")==true then
				for _,p in fragment:GetDescendants()do if p:IsA("BasePart")then Tween:Create(p,TweenInfo.new(.5),{Size=Vector3.one*.04,Transparency=1}):Play()end end
				continue
			end
			local collides=fragment:GetAttribute("PhysicsRecommended")==true and collisions<Config.MaxCollidingFragments
			if collides then collisions+=1 end
			for _,p in fragment:GetDescendants()do if p:IsA("BasePart")then
				p.CollisionGroup=Config.DebrisCollisionGroup;p.CanQuery=false;p.CanTouch=false;p.CanCollide=collides and p==root
				p.Massless=p~=root;p.CustomPhysicalProperties=PhysicalProperties.new(.5,.35,.4,100,100);p.Anchored=false
			end end
			local delta=root.Position-center
			local outward=if delta.Magnitude>.05 then delta.Unit else frame.UpVector
			root:ApplyImpulse((velocity*.6+outward*Config.FragmentSpeed*random:NextNumber(.6,1.2))*root.AssemblyMass)
			local spin=Vector3.new(random:NextNumber(-1,1),random:NextNumber(-1,1),random:NextNumber(-1,1))
			root:ApplyAngularImpulse(spin*Config.AngularSpeed*root.AssemblyMass*root.Size.Magnitude^2/12)
		end
		wreck:SetAttribute("CollidingFragments",collisions)
	end)
	task.delay(.4,function()if wreck.Parent then flipbook(attachment,"Shared_Smoke",4*scale,2)end end)
	task.delay(Config.FadeAt,function()
		if not wreck.Parent then return end
		for _,p in wreck:GetDescendants()do if p:IsA("BasePart") and p.Name=="Art"then Tween:Create(p,TweenInfo.new(Config.Lifetime-Config.FadeAt),{Transparency=1}):Play()end end
	end)
	Debris:AddItem(wreck,Config.Lifetime)
	task.delay(Config.Lifetime,function()activeExplosions-=1 end)
	if Run:IsStudio()then workspace:SetAttribute("LastDestructionStyle",spec.EffectStyle);workspace:SetAttribute("LastDestructionShip",data.shipId)end
end
function Controller.GetStats():{[string]:number}
	local n=0;for _ in sprites do n+=1 end
	return {explosions=activeExplosions,impacts=activeImpacts,sprites=n}
end
function Controller.Start()
	assert(not started,"Ship destruction already started");started=true
	Run:BindToRenderStep("DescentFlipbooks",Enum.RenderPriority.Last.Value,function()
		local now=os.clock()
		for gui,sprite in sprites do
			if not gui.Parent or now-sprite.started>=sprite.duration then
				sprites[gui]=nil;gui:Destroy();continue
			end
			local frame=math.clamp(math.floor((now-sprite.started)/sprite.duration*16),0,15)
			sprite.image.ImageRectOffset=Vector2.new(frame%4*256,math.floor(frame/4)*256)
		end
	end)
	local destruction=RS.Remotes:WaitForChild("ShipDestruction") :: RemoteEvent
	local impact=RS.Remotes:WaitForChild("ShipImpact") :: UnreliableRemoteEvent
	destruction.OnClientEvent:Connect(Controller.DestroyShip)
	impact.OnClientEvent:Connect(Controller.Impact)
end
return Controller




