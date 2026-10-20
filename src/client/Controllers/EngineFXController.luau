--!strict
-- Cosmetic local effects; no extra physics, lights or network stream.
local Players=game:GetService("Players")
local RunService=game:GetService("RunService")
local Config=require(game.ReplicatedStorage.Shared.Config.EngineFXConfig)
local ShipCatalog=require(game.ReplicatedStorage.Shared.Config.ShipCatalog)
local FlightConfig=require(game.ReplicatedStorage.Shared.Config.FlightConfig)
local Flight=require(script.Parent.FlightController)
local Settings=require(script.Parent.PilotSettings)
type Jet={glow:Part,tip:Attachment,beam:Beam,trail:Trail,offset:Vector3,diameter:number}
type Effect={root:BasePart,folder:Folder,jets:{Jet},intensity:number,previous:Vector3}
local tracked:{[Model]:Effect}={}
local Engine={}
local started=false
local function attach(model:Model):Effect?
 local root=model.PrimaryPart
 local visual=model:FindFirstChild("Visual")
 local art=if visual then visual:FindFirstChild("DefaultSpaceship")else nil
 if not root or not art or not art:IsA("MeshPart")then return nil end
 local old=model:FindFirstChild("EngineFX")
 if old then assert(old:GetAttribute("BuilderId")=="TriplePlasma.v1");old:Destroy()end
 local id=model:GetAttribute("ShipId")
 local spec=if typeof(id)=="string" then ShipCatalog.Definitions[id] else nil
 local scale=art.Size.Z/(if spec then spec.SourceLength else Config.SourceLength)
 local nozzles=if spec then spec.Nozzles else Config.Nozzles
 local color=if spec then spec.EngineColor else Config.Color
 local tipColor=if spec then spec.EngineTip else Config.TipColor
 local folder=Instance.new("Folder");folder.Name="EngineFX";folder:SetAttribute("BuilderId","TriplePlasma.v1")
 local jets:{Jet}={}
 for index,spec in nozzles do
  local offset=spec.Position*scale;local diameter=spec.Radius*2*scale
  local glow=Instance.new("Part");glow.Name="NozzleGlow_"..index;glow.Shape=Enum.PartType.Ball
  glow.Size=Vector3.new(diameter,diameter,0.045)
  glow.Anchored=true;glow.Massless=true;glow.CanCollide=false;glow.CanTouch=false;glow.CanQuery=false
  glow.Material=Enum.Material.Neon;glow.Color=color;glow.Transparency=0.25;glow.CastShadow=false
  glow.CFrame=root.CFrame*CFrame.new(offset);glow.Parent=folder
  local first=Instance.new("Attachment");first.Name="PlasmaStart";first.Parent=glow
  local tip=Instance.new("Attachment");tip.Name="PlasmaTip";tip.Position=Vector3.new(0,0,0.5);tip.Parent=glow
  local beam=Instance.new("Beam");beam.Name="PlasmaJet";beam.Attachment0=first;beam.Attachment1=tip
  beam.FaceCamera=true;beam.Width0=diameter*0.8;beam.Width1=0.015;beam.Segments=4
  beam.Color=ColorSequence.new(color:Lerp(Color3.new(1,1,1),.65),tipColor)
  beam.Transparency=NumberSequence.new({NumberSequenceKeypoint.new(0,0.12),NumberSequenceKeypoint.new(0.5,0.35),NumberSequenceKeypoint.new(1,1)})
  beam.LightEmission=1;beam.LightInfluence=0;beam.Enabled=false;beam.Parent=glow
  local left=Instance.new("Attachment");left.Name="TrailLeft";left.Position=Vector3.new(-diameter*0.32,0,0);left.Parent=glow
  local right=Instance.new("Attachment");right.Name="TrailRight";right.Position=Vector3.new(diameter*0.32,0,0);right.Parent=glow
  local trail=Instance.new("Trail");trail.Name="PlasmaTrail";trail.Attachment0=left;trail.Attachment1=right;trail.FaceCamera=true
  trail.Lifetime=Config.TrailLifetime;trail.MaxLength=Config.TrailMaxLength;trail.MinLength=0.02
  trail.Color=ColorSequence.new(color,tipColor)
  trail.Transparency=NumberSequence.new({NumberSequenceKeypoint.new(0,0.45),NumberSequenceKeypoint.new(1,1)})
  trail.WidthScale=NumberSequence.new(1,0);trail.LightEmission=1;trail.LightInfluence=0
  trail.Enabled=false;trail.Parent=glow
  table.insert(jets,{glow=glow,tip=tip,beam=beam,trail=trail,offset=offset,diameter=diameter})
 end
 folder.Parent=model
 local effect:Effect={root=root,folder=folder,jets=jets,intensity=0,previous=root.Position}
 tracked[model]=effect;return effect
end
function Engine.Start()
 assert(not started,"EngineFX already started");started=true
 RunService:BindToRenderStep("DescentEngineFX",Enum.RenderPriority.Camera.Value+2,function(dt)
  local own=Flight.GetVisualShip();local authoritative=Flight.GetAuthoritativeShip()
  if own and own~=authoritative and not tracked[own]then attach(own)end
  for _,model in workspace.Ships:GetChildren()do
   if model:IsA("Model")and typeof(model:GetAttribute("OwnerUserId"))=="number"
    and model:GetAttribute("OwnerUserId")~=Players.LocalPlayer.UserId and not tracked[model]then attach(model)end
  end
  for model,effect in tracked do
   if not model.Parent or not effect.root.Parent or(model==authoritative and model~=own)then
    effect.folder:Destroy();tracked[model]=nil;continue
   end
   local root=effect.root
   local teleported=(root.Position-effect.previous).Magnitude>6 or dt>0.2
   local velocity=if model==own then Flight.GetPredictedVelocity()else root.AssemblyLinearVelocity
   local speed=velocity.Magnitude
   local target=if speed>Config.MinSpeed then math.clamp(speed/FlightConfig.MaxSpeed,0.1,1)else 0
   effect.intensity+=(target-effect.intensity)*(1-math.exp(-Config.Response*math.min(dt,0.1)))
   local motion=effect.intensity
   local pulse=if Settings.Get("ReducedFlashes")==1 then 1 else 1+0.025*math.sin(os.clock()*15)
   for _,jet in effect.jets do
    jet.glow.CFrame=root.CFrame*CFrame.new(jet.offset)
    jet.glow.Transparency=0.25*(1-motion)
    jet.tip.Position=Vector3.new(0,0,(0.25+1.35*motion)*pulse)
    jet.beam.Width0=jet.diameter*(0.5+0.35*motion)
    jet.beam.Enabled=motion>0.035
    jet.trail.Enabled=speed>Config.MinSpeed and not teleported
    if teleported then jet.trail:Clear()end
   end
   effect.previous=root.Position
  end
 end)
end
return Engine
