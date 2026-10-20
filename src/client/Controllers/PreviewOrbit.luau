--!strict
-- Local viewport inspection. One pointer owns capture; no gameplay input or remotes.
local Players=game:GetService("Players")
local UIS=game:GetService("UserInputService")
local Orbit={}
export type Options={Mode:"Arcball"|"Yaw",CanInteract:()->boolean,Changed:(CFrame)->(),Captured:(boolean)->()}
export type Handle={GetRotation:()->CFrame,IsDragging:()->boolean,Cancel:()->(),Reset:()->(),Destroy:()->()}
local cancelOwner:(()->())?=nil

local function point(input:InputObject):Vector2
 return Vector2.new(input.Position.X,input.Position.Y)
end
local function sphere(vp:ViewportFrame,p:Vector2):Vector3
 local radius=math.max(40,math.min(vp.AbsoluteSize.X,vp.AbsoluteSize.Y)*.5)
 local q=(p-vp.AbsolutePosition-vp.AbsoluteSize*.5)/radius
 local r2=q:Dot(q)
 return if r2<=1 then Vector3.new(q.X,-q.Y,math.sqrt(1-r2)) else Vector3.new(q.X,-q.Y,0).Unit
end
function Orbit.Bind(vp:ViewportFrame,options:Options):Handle
 local rotation=CFrame.identity
 local yaw=0
 local pointer:InputObject?=nil
 local previous=Vector2.zero
 local start=Vector2.zero
 local moved=false
 local lastTap=-math.huge
 local lastTapPosition=Vector2.zero
 local destroyed=false
 local connections:{RBXScriptConnection}={}
 local oldActive=vp.Active;vp.Active=true
 local function cancel()
  if not pointer then return end
  pointer=nil
  if cancelOwner==cancel then cancelOwner=nil end
  vp:SetAttribute("Dragging",false)
  options.Captured(false)
 end
 local function reset()
  cancel();rotation=CFrame.identity;yaw=0;lastTap=-math.huge
  options.Changed(rotation)
 end
 local function topmost(p:Vector2):boolean
  -- InputBegan alone also fires for covered GuiObjects; keep carousel/palette buttons usable.
  local objects=Players.LocalPlayer.PlayerGui:GetGuiObjectsAtPosition(math.floor(p.X),math.floor(p.Y))
  for _,obj in objects do
   if obj==vp or obj:IsDescendantOf(vp)then return true end
   if obj:IsA("GuiButton") or obj.Active then return false end
  end
  return false
 end
 table.insert(connections,vp.InputBegan:Connect(function(input:InputObject)
  if destroyed or not options.CanInteract() then return end
  if input.UserInputType~=Enum.UserInputType.MouseButton1 and input.UserInputType~=Enum.UserInputType.Touch then return end
  local p=point(input);if not topmost(p)then return end
  if cancelOwner then cancelOwner()end
  if os.clock()-lastTap<.35 and (p-lastTapPosition).Magnitude<10 then reset();return end
  pointer=input;previous=p;start=p;moved=false;cancelOwner=cancel
  vp:SetAttribute("Dragging",true);options.Captured(true)
 end))
 table.insert(connections,UIS.InputChanged:Connect(function(input:InputObject)
  if not pointer then return end
  if not options.CanInteract()then cancel();return end
  local mouse=pointer.UserInputType==Enum.UserInputType.MouseButton1
  if not ((mouse and input.UserInputType==Enum.UserInputType.MouseMovement) or input==pointer)then return end
  local p=point(input)
  if (p-start).Magnitude>5 then moved=true end
  if options.Mode=="Yaw"then
   yaw=(yaw+(p.X-previous.X)/math.max(vp.AbsoluteSize.X,120)*math.pi*2)%(math.pi*2)
   rotation=CFrame.Angles(0,yaw,0)
  else
   local a=sphere(vp,previous);local b=sphere(vp,p)
   local axis=a:Cross(b);local dot=math.clamp(a:Dot(b),-1,1)
   if axis.Magnitude<1e-6 and dot<-.999 then
    axis=a:Cross(Vector3.xAxis);if axis.Magnitude<1e-6 then axis=a:Cross(Vector3.yAxis)end
   end
   if axis.Magnitude>1e-6 then
    local camera=vp.CurrentCamera
    if camera then rotation=(CFrame.fromAxisAngle(camera.CFrame:VectorToWorldSpace(axis.Unit),math.acos(dot))*rotation).Rotation end
   end
  end
  previous=p;options.Changed(rotation)
 end))
 table.insert(connections,UIS.InputEnded:Connect(function(input:InputObject)
  if pointer and (input==pointer or (pointer.UserInputType==Enum.UserInputType.MouseButton1 and input.UserInputType==Enum.UserInputType.MouseButton1))then
   if not moved then lastTap=os.clock();lastTapPosition=previous else lastTap=-math.huge end
   cancel()
  end
 end))
 table.insert(connections,UIS.WindowFocusReleased:Connect(function()lastTap=-math.huge;cancel()end))
 local function destroy()
  if destroyed then return end
  cancel();destroyed=true
  for _,connection in connections do connection:Disconnect()end;table.clear(connections)
  vp.Active=oldActive
 end
 table.insert(connections,vp.Destroying:Connect(destroy))
 return {GetRotation=function()return rotation end,IsDragging=function()return pointer~=nil end,Cancel=cancel,Reset=reset,Destroy=destroy}
end
return Orbit
