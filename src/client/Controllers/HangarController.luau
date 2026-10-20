--!strict
local Players=game:GetService("Players")
local ReplicatedStorage=game:GetService("ReplicatedStorage")
local RunService=game:GetService("RunService")
local UserInputService=game:GetService("UserInputService")
local GuiService=game:GetService("GuiService")
local StarterGui=game:GetService("StarterGui")
local View=require(script.Parent.HangarView)
local Orbit=require(script.Parent.PreviewOrbit)
local UIState=require(script.Parent.UIState)
local Input=require(script.Parent.InputController)
local Flight=require(ReplicatedStorage.Shared.Config.FlightConfig)
local Combat=require(ReplicatedStorage.Shared.Config.CombatConfig)
local Pickup=require(ReplicatedStorage.Shared.Config.PickupConfig)
local ShipCatalog=require(ReplicatedStorage.Shared.Config.ShipCatalog)
local Hangar={}

function Hangar.Start()
	local player=Players.LocalPlayer
	local chatWasEnabled=StarterGui:GetCoreGuiEnabled(Enum.CoreGuiType.Chat)
	-- Block input immediately, including the asynchronous art preparation period.
	UIState.SetBase("Hangar"); Input.SetBlocked(true)
	local sceneCamera=workspace.CurrentCamera
	sceneCamera.CameraType=Enum.CameraType.Scriptable
	sceneCamera.CFrame=CFrame.lookAt(Vector3.new(0,1000,0),Vector3.new(0,1000,-1))
	sceneCamera.Focus=CFrame.new(0,1000,-10)
	local remote=ReplicatedStorage.Remotes:WaitForChild("HangarAction") :: RemoteEvent
	local selectionRemote=ReplicatedStorage.Remotes:WaitForChild("SelectShip") :: RemoteEvent
	local assets=ReplicatedStorage:WaitForChild("HangarAssets",30)
	assert(assets,"Hangar assets were not prepared")
	local gui=Instance.new("ScreenGui"); gui.Name="Hangar"; gui.DisplayOrder=30; gui.IgnoreGuiInset=true; gui.ResetOnSpawn=false; gui.ZIndexBehavior=Enum.ZIndexBehavior.Sibling; gui.Parent=player:WaitForChild("PlayerGui")
	View.Image(gui,"HangarBackground",(assets:WaitForChild("Hangar") :: Decal).ColorMapContent)
	local tint=View.Frame(gui,"ReadabilityShade",Color3.fromRGB(2,9,18),.62); tint.Size=UDim2.fromScale(1,1)
	local canvas=Instance.new("ScrollingFrame"); canvas.Name="Canvas"; canvas.BackgroundTransparency=1; canvas.BorderSizePixel=0
	canvas.Active=true
	canvas.ScrollBarThickness=4; canvas.ScrollBarImageColor3=View.Cyan; canvas.ScrollingDirection=Enum.ScrollingDirection.Y; canvas.Parent=gui
	local scaler=Instance.new("UIScale"); scaler.Parent=canvas
	local title=View.Label(canvas,"HangarTitle","HANGAR",44); title.Font=Enum.Font.GothamBlack; title.TextColor3=Color3.fromRGB(177,232,255)
	local subtitle=View.Label(canvas,"HangarSubtitle","PREPARE   ›   CONFIGURE   ›   LAUNCH",11,View.Muted)
	local tabs: {[string]: TextButton}={}
	local selected="PLAY"
	local shipStage=View.Frame(canvas,"ShipStage",nil,1)
	local bay=View.Label(shipStage,"BayLabel","BAY 01  /  FLIGHT READY",12,View.Cyan); bay.Position=UDim2.fromOffset(20,14); bay.Size=UDim2.new(1,-40,0,24)
	local shipVP,shipWorld,shipCamera=View.Viewport(shipStage,"ShipViewport")
	shipVP.Position=UDim2.fromScale(0,.08); shipVP.Size=UDim2.fromScale(1,.89)
	local templates=assets:WaitForChild("ShipTemplates")
	local chosen=ShipCatalog.Default
	local confirmed=player:GetAttribute("SelectedShipId")
	if typeof(confirmed)=="string" and ShipCatalog.Definitions[confirmed] then chosen=confirmed end
	local ship=(templates:WaitForChild(chosen) :: MeshPart):Clone(); ship.CFrame=ship:GetAttribute("MeshRotation") or CFrame.identity; ship.Parent=shipWorld
	shipCamera.FieldOfView=30
	local function fitPreview() View.FitShipCamera(shipVP,shipCamera,ship.Size,ship.CFrame.Rotation) end
	shipVP:GetPropertyChangedSignal("AbsoluteSize"):Connect(fitPreview)
	local function capturePreview(captured:boolean)
		canvas.ScrollingEnabled=not captured and gui:GetAttribute("Layout")=="Stacked"
	end
	local shipOrbit=Orbit.Bind(shipVP,{
		Mode="Arcball",CanInteract=function()return gui.Enabled and shipStage.Visible and UIState.Get()=="Hangar"end,
		Captured=capturePreview,Changed=function(rotation:CFrame)
			ship.CFrame=CFrame.new(ship.Position)*rotation*(ship:GetAttribute("MeshRotation") or CFrame.identity)
			fitPreview()
		end,
	})
	local rotateHint=View.Label(shipStage,"RotateHint","DRAG TO ROTATE · DOUBLE-CLICK TO RESET",11,View.Muted)
	rotateHint.Position=UDim2.fromOffset(20,39);rotateHint.Size=UDim2.new(1,-40,0,18)
	local left=View.Button(shipStage,"PreviousShip","‹"); local right=View.Button(shipStage,"NextShip","›")
	left.Position=UDim2.new(0,12,.48,0); right.Position=UDim2.new(1,-62,.48,0); left.Size=UDim2.fromOffset(50,56); right.Size=left.Size
	left.TextSize=42; right.TextSize=42
	left.Active=false; right.Active=false
	local count=View.Label(shipStage,"ShipCount","01 / 01   ·   STRIKER",12,View.Muted); count.Position=UDim2.new(.5,-120,1,-32); count.Size=UDim2.fromOffset(240,24); count.TextXAlignment=Enum.TextXAlignment.Center
	local stats=View.Frame(canvas,"ShipStats",nil,.04); View.Border(stats)
	local shipName=View.Label(stats,"ShipName","STRIKER",27); shipName.Font=Enum.Font.GothamBold; shipName.Position=UDim2.fromOffset(22,12); shipName.Size=UDim2.new(1,-44,0,34)
	local shipDesc=View.Label(stats,"ShipDescription","6DOF INTERCEPTOR  /  Responsive flight, precise control",12,View.Muted); shipDesc.Position=UDim2.fromOffset(22,46); shipDesc.Size=UDim2.new(1,-44,0,24)
	local statSpecs={
		{"Speed",Flight.MaxSpeed,80,"stud/s",View.Cyan},
		{"Acceleration",Flight.Acceleration,220,"stud/s²",View.Green},
		{"Maneuverability",math.deg(Flight.MaxAngularSpeed),200,"°/s",Color3.fromRGB(255,192,74)},
		{"Hull",Combat.MaxHealth,150,"HP",Color3.fromRGB(150,173,255)},
	}
	for i,spec in statSpecs do
		local row=View.Frame(stats,"Stat"..i,nil,1); row.Position=UDim2.new(0,22,0,76+(i-1)*32); row.Size=UDim2.new(1,-44,0,27)
		local name=View.Label(row,"Name",spec[1] :: string,13); name.Size=UDim2.new(.27,0,1,0)
		local cells=View.Frame(row,"Segments",nil,1); cells.Position=UDim2.fromScale(.28,.26); cells.Size=UDim2.fromScale(.47,.48)
		local filled=math.round((spec[2] :: number)/(spec[3] :: number)*10)
		for n=1,10 do local cell=View.Frame(cells,"Segment"..n,if n<=filled then spec[5] :: Color3 else Color3.fromRGB(39,59,75)); cell.Position=UDim2.fromScale((n-1)/10,0); cell.Size=UDim2.new(.1,-3,1,0) end
		local value=View.Label(row,"Value",("%d %s"):format(math.round(spec[2] :: number),spec[4] :: string),13); value.TextXAlignment=Enum.TextXAlignment.Right; value.Position=UDim2.fromScale(.77,0); value.Size=UDim2.fromScale(.23,1)
	end
	local shield=View.Label(stats,"ShieldNote",("Shield: starts at 0 · pickups add up to %d · braking %d stud/s²"):format(Pickup.MaxShield,Flight.BrakeAcceleration),11,View.Muted)
	shield.Position=UDim2.new(0,22,1,-28); shield.Size=UDim2.new(1,-44,0,22)
	local pilotPanel=View.Frame(canvas,"PilotPanel",nil,0); pilotPanel.ClipsDescendants=true; View.Border(pilotPanel)
	View.Image(pilotPanel,"PilotBay",(assets:WaitForChild("PilotBay") :: Decal).ColorMapContent)
	local pilotShade=View.Frame(pilotPanel,"PilotShade",nil,.7); pilotShade.Size=UDim2.fromScale(1,1)
	local pilotTitle=View.Label(pilotPanel,"PilotTitle","PILOT",25); pilotTitle.Font=Enum.Font.GothamBold; pilotTitle.Position=UDim2.fromOffset(22,15); pilotTitle.Size=UDim2.new(1,-44,0,34)
	local pilotSub=View.Label(pilotPanel,"PilotSubtitle","COSMETIC PREVIEW",11,View.Muted); pilotSub.Position=UDim2.fromOffset(22,49); pilotSub.Size=UDim2.new(1,-44,0,22)
	local pilotVP,pilotWorld,pilotCamera=View.Viewport(pilotPanel,"PilotViewport"); pilotVP.Position=UDim2.fromScale(0,.13); pilotVP.Size=UDim2.fromScale(.91,.78)
	local pilot,accents=View.Pilot(pilotWorld); pilotCamera.FieldOfView=33; pilotCamera.CFrame=CFrame.lookAt(Vector3.new(-.4,3.2,-11),Vector3.new(0,2.8,0))
	local pilotHome=pilot:GetPivot()
	local pilotOrbit=Orbit.Bind(pilotVP,{
		Mode="Yaw",CanInteract=function()return gui.Enabled and pilotPanel.Visible and UIState.Get()=="Hangar"end,
		Captured=capturePreview,Changed=function(rotation:CFrame)pilot:PivotTo(pilotHome*rotation)end,
	})
	local palette={Color3.fromRGB(187,49,52),View.Cyan,View.Green}
	for i,color in palette do
		local b=View.Button(pilotPanel,"PilotColor"..i,"",color); b.Position=UDim2.new(1,-48,0,90+(i-1)*48); b.Size=UDim2.fromOffset(30,32)
		b.Activated:Connect(function() for _,part in accents do part.Color=color end; pilotSub.Text="COLOR "..i.." / PREVIEW ONLY" end)
	end
	local pilotNote=View.Label(pilotPanel,"PilotNote","Drag to turn · double-click to reset",11,View.Muted); pilotNote.Position=UDim2.new(0,16,1,-34); pilotNote.Size=UDim2.new(1,-32,0,25); pilotNote.TextXAlignment=Enum.TextXAlignment.Center
	local launch=View.Button(canvas,"Launch","▶   PLAY",Color3.fromRGB(0,100,68)); launch.TextSize=30
	local launchSub=View.Label(launch,"LaunchSubtitle","LAUNCH INTO THE STATION",10,View.Green); launchSub.TextXAlignment=Enum.TextXAlignment.Center; launchSub.Position=UDim2.new(0,0,1,-23); launchSub.Size=UDim2.new(1,0,0,18)
	local feedback=View.Label(canvas,"Feedback","Preparing the station...",12,View.Muted)
	local details=View.Frame(canvas,"Details",nil,.035); View.Border(details); details.Visible=false
	local detailsTitle=View.Label(details,"Title","",28); detailsTitle.Font=Enum.Font.GothamBold; detailsTitle.Position=UDim2.fromOffset(24,18); detailsTitle.Size=UDim2.new(1,-48,0,38)
	local detailsIntro=View.Label(details,"Intro","",13,View.Muted); detailsIntro.Position=UDim2.fromOffset(24,60); detailsIntro.Size=UDim2.new(1,-48,0,50)
	local cards: {Frame}={}
	local function card(index:number,name:string,body:string,badge:string,color:Color3)
		local f=View.Frame(details,"EquipmentCard"..index,Color3.fromRGB(12,31,45)); View.Border(f,color); table.insert(cards,f)
		local t=View.Label(f,"Title",name,19); t.Font=Enum.Font.GothamBold; t.Position=UDim2.fromOffset(16,12); t.Size=UDim2.new(1,-32,0,28)
		local tag=View.Label(f,"Status",badge,10,color); tag.Position=UDim2.fromOffset(16,43); tag.Size=UDim2.new(1,-32,0,18)
		local b=View.Label(f,"Description",body,13,View.Muted); b.TextYAlignment=Enum.TextYAlignment.Top; b.Position=UDim2.fromOffset(16,70); b.Size=UDim2.new(1,-32,1,-82)
	end
	local equipment={
		{"01 / PRIMARY LASER",("Damage %d  ·  %.0f shots/s\nOverheat %.0fs  ·  lock %.0fs\nRelease early: cool in %.0fs from full heat.\nResume anytime before overheat."):format(Combat.PrimaryDamage,1/Combat.PrimaryCooldown,Combat.PrimaryOverheatSeconds,Combat.PrimaryOverheatLockSeconds,Combat.PrimaryCoolingSeconds),"EQUIPPED",View.Cyan},
		{"02 / HOMING MISSILES","Three-missile volley.\nTarget tracking and curved flight.\nAmmo from station pickups.","PLANNED / NOT AVAILABLE",View.Muted},
		{"03 / TACTICAL DEVICE","Teleport module.\nA dedicated slot for positioning tools; separate cooldown and energy.","PLANNED / NOT AVAILABLE",View.Muted},
		{"04 / SUPPORT DEVICE","Trap or deployable module.\nA dedicated slot for area control; separate charges and cooldown.","PLANNED / NOT AVAILABLE",View.Muted},
	}
	local upgrades={
		{"AIRFRAME","Speed · acceleration · braking · turning.\nPermanent upgrade tracks need tradeoffs and a progression system.","PLANNED / NO PURCHASES",View.Muted},
		{"SURVIVABILITY","Hull and shield are separate.\nHull: 100 HP base.\nShield: temporary station pickups.","SHIELD PICKUPS LIVE",View.Cyan},
		{"LASER MODULE",("In-match pickups already work:\nLASER +%d DAMAGE (%ds)\nRAPID FIRE 20 SHOTS/S (%ds)\nThese reset between lives."):format(Pickup.LaserDamageBonus,Pickup.LaserDuration,Pickup.RapidFireDuration),"PICKUPS LIVE / PERMANENT UPGRADES PLANNED",View.Cyan},
		{"DEVICE UPGRADES","Future module tracks:\nmissile guidance · teleport recovery\ntrap charges · device energy.\nNo persistent upgrades yet.","PLANNED / NO PURCHASES",View.Muted},
	}
	local layout: () -> () = function() end
	local function selectTab(name:string)
		shipOrbit.Cancel();pilotOrbit.Cancel()
		selected=name; gui:SetAttribute("Tab",name)
		for key,b in tabs do b.BackgroundColor3=if key==name then Color3.fromRGB(0,102,152) else Color3.fromRGB(13,33,47) end
		local showDetails=name=="LOADOUT" or name=="UPGRADES"
		shipStage.Visible=not showDetails; stats.Visible=not showDetails; details.Visible=showDetails
		bay.Text=if name=="SHIPS" then "FLEET / SELECT YOUR AIRFRAME" else "BAY 01 / FLIGHT READY"
		if name=="PILOT" then pilotSub.Text="SELECT AN ACCENT COLOR / PREVIEW" end
		if showDetails then
			for _,f in cards do f:Destroy() end; table.clear(cards)
			detailsTitle.Text=if name=="LOADOUT" then "SHIP LOADOUT" else "UPGRADE WORKSHOP"
			detailsIntro.Text=if name=="LOADOUT" then "Primary laser equipped. More weapons and utility devices are coming." else "Pickups boost your equipment during a match. Permanent upgrades are coming."
			for i,spec in (if name=="LOADOUT" then equipment else upgrades) do card(i,spec[1] :: string,spec[2] :: string,spec[3] :: string,spec[4] :: Color3) end
		end
		layout()
	end
	local names={"PLAY","SHIPS","PILOT","LOADOUT","UPGRADES","SETTINGS"}
	for _,name in names do
		local b=View.Button(canvas,"Tab"..name,name); tabs[name]=b
		b.Activated:Connect(function() if name=="SETTINGS" then UIState.Open("Settings") else selectTab(name) end end)
	end
	local help=View.Button(canvas,"Help","?  HELP"); local credits=View.Button(canvas,"Credits","ASSET CREDITS")
	help.TextSize=11; credits.TextSize=11; help.Activated:Connect(function() UIState.Open("Help") end); credits.Activated:Connect(function() UIState.Open("Credits") end)
	local footer=View.Label(canvas,"BuildLabel","PROJECT DESCENT / LOCAL BUILD",10,View.Muted)
	local pending=false; local launchToken=0; local briefed=false
	local selectionGoal: string?=nil
	local function showShip(id:string)
		local spec=ShipCatalog.Definitions[id];if not spec then return end
		if chosen~=id or ship:GetAttribute("ShipId")~=id then
			local template=templates:FindFirstChild(id)
			if not template or not template:IsA("MeshPart") then return end
			local nextShip=template:Clone();nextShip.CFrame=nextShip:GetAttribute("MeshRotation") or CFrame.identity;nextShip.Parent=shipWorld
			ship:Destroy();ship=nextShip
			shipOrbit.Reset()
		end
		chosen=id;shipName.Text=spec.Name
		count.Text=("%02d / %02d  ·  %s"):format(table.find(ShipCatalog.Order,id) or 1,#ShipCatalog.Order,spec.Name)
		shipDesc.Text=if gui:GetAttribute("Layout")=="Stacked" then spec.ShortDescription else spec.Description
		fitPreview()
	end
	local function updateLaunch()
		local ready=assets:GetAttribute("LaunchReady")==true
		launch.Active=ready and not pending and selectionGoal==nil; launch.Selectable=launch.Active
		launch.Text=if selectionGoal then "SELECTING..." elseif pending then "LAUNCHING..." elseif ready then "▶   PLAY" else "PREPARING..."
		launch.BackgroundColor3=if launch.Active then Color3.fromRGB(0,100,68) else Color3.fromRGB(28,58,65)
		for _,button in {left,right} do button.Active=launch.Active;button.Selectable=button.Active;button.TextTransparency=if button.Active then 0 else .55 end
		if ready and not pending then feedback.Text="Launch to explore. A round starts with 2–8 ready pilots." end
	end
	local function requestSelection(delta:number)
		if pending or selectionGoal or not launch.Active or UIState.Get()~="Hangar" then return end
		local index=table.find(ShipCatalog.Order,chosen) or 1
		local id=ShipCatalog.Order[(index-1+delta)%#ShipCatalog.Order+1]
		selectionGoal=id;showShip(id);updateLaunch();selectionRemote:FireServer(id)
		task.delay(8,function()
			if selectionGoal~=id then return end
			selectionGoal=nil
			local actual=player:GetAttribute("SelectedShipId")
			if typeof(actual)=="string" then showShip(actual) end
			updateLaunch();feedback.Text="Ship selection timed out. Try again."
		end)
	end
	left.Activated:Connect(function()requestSelection(-1)end)
	right.Activated:Connect(function()requestSelection(1)end)
	selectionRemote.OnClientEvent:Connect(function(_ok:boolean,message:string,actual:string,echo:string)
		if selectionGoal and echo~=selectionGoal then return end
		selectionGoal=nil;showShip(actual);updateLaunch();feedback.Text=message
	end)
	player:GetAttributeChangedSignal("SelectedShipId"):Connect(function()
		local actual=player:GetAttribute("SelectedShipId")
		if typeof(actual)=="string" then showShip(actual) end
	end)
	launch.Activated:Connect(function()
		if pending or selectionGoal or assets:GetAttribute("LaunchReady")~=true or UIState.Get()~="Hangar" then return end
		pending=true; launchToken+=1; local token=launchToken; updateLaunch(); remote:FireServer("Launch")
		task.delay(8,function() if pending and launchToken==token then pending=false; updateLaunch(); feedback.Text="No response yet. Please try again." end end)
	end)
	remote.OnClientEvent:Connect(function(ok:boolean,message:string)
		pending=false; updateLaunch(); feedback.Text=message
	end)
	assets:GetAttributeChangedSignal("LaunchReady"):Connect(updateLaunch)
	local returnGui=Instance.new("ScreenGui"); returnGui.Name="HangarReturn"; returnGui.DisplayOrder=12; returnGui.ResetOnSpawn=false; returnGui.Parent=player.PlayerGui
	local returnButton=View.Button(returnGui,"Return","HANGAR / B"); returnButton.Size=UDim2.fromOffset(124,30); returnButton.Position=UDim2.new(0,20,0,115); returnButton.TextSize=12
	local function requestReturn() remote:FireServer("Return") end
	returnButton.Activated:Connect(requestReturn)
	UserInputService.InputBegan:Connect(function(input,processed) if not processed and input.KeyCode==Enum.KeyCode.B and player:GetAttribute("InHangar")==false then requestReturn() end end)
	local function refreshReturn() local phase=workspace:GetAttribute("MatchPhase"); returnGui.Enabled=player:GetAttribute("InHangar")==false and (phase=="Waiting" or phase=="Results") end
	workspace:GetAttributeChangedSignal("MatchPhase"):Connect(refreshReturn)
	local function refreshPresence()
		local inside=player:GetAttribute("InHangar")~=false
		gui.Enabled=inside; UIState.SetBase(if inside then "Hangar" else nil)
		StarterGui:SetCoreGuiEnabled(Enum.CoreGuiType.Chat,if inside then false else chatWasEnabled)
		for _,name in {"FlightHUD","MatchHUD"} do local hud=player.PlayerGui:FindFirstChild(name); if hud and hud:IsA("ScreenGui") then hud.Enabled=not inside end end
		if inside then
			UIState.Open(nil); GuiService.SelectedObject=nil
			sceneCamera.CFrame=CFrame.lookAt(Vector3.new(0,1000,0),Vector3.new(0,1000,-1)); sceneCamera.Focus=CFrame.new(0,1000,-10)
			feedback.Text="Welcome to the hangar. Prepare your ship and launch."
		elseif not briefed then briefed=true; UIState.Open("Help") end
		refreshReturn()
	end
	player:GetAttributeChangedSignal("InHangar"):Connect(refreshPresence)
	UserInputService.LastInputTypeChanged:Connect(function(kind)
		if kind==Enum.UserInputType.Gamepad1 and gui.Enabled and UIState.Get()=="Hangar" then GuiService.SelectedObject=launch end
	end)
	local function rect(obj:GuiObject,x:number,y:number,w:number,h:number) obj.Position=UDim2.fromOffset(x,y); obj.Size=UDim2.fromOffset(w,h) end
	layout = function()
		local inset=GuiService:GetGuiInset()
		local top=math.max(60,inset.Y)
		local size=gui.AbsoluteSize-Vector2.new(0,top)
		if size.X < 10 or size.Y < 10 then return end
		local wide=size.X/size.Y>=1.15 and size.X>=760
		local scale=if wide then math.min(size.X/1280,size.Y/720) else size.X/640
		local detailed=details.Visible
		local height=if wide then 720 elseif detailed then 2120 else 1550
		scaler.Scale=scale; canvas.Size=UDim2.fromOffset(if wide then 1280 else 640,size.Y/scale)
		canvas.Position=UDim2.fromOffset(if wide then (size.X-1280*scale)/2 else 0,top); canvas.CanvasSize=UDim2.fromOffset(0,height); canvas.ScrollingEnabled=not wide and not shipOrbit.IsDragging() and not pilotOrbit.IsDragging()
		gui:SetAttribute("Layout",if wide then "Wide" else "Stacked")
		rect(title,28,16,310,55); rect(subtitle,30,68,310,22)
		for i,name in names do
			tabs[name].TextSize=if wide then 15 else 21
			if wide then rect(tabs[name],355+(i-1)*148,23,138,47)
			else rect(tabs[name],24+((i-1)%3)*200,105+math.floor((i-1)/3)*54,190,44) end
		end
		if wide then
			rect(shipStage,24,100,776,344); rect(stats,28,454,772,228); rect(pilotPanel,832,103,420,470)
			rect(launch,846,588,392,80); rect(feedback,832,674,420,32); rect(details,28,103,772,579)
			rect(help,28,691,78,22); rect(credits,118,691,128,22); rect(footer,275,691,450,22)
		else
			rect(shipStage,20,215,600,365); rect(stats,24,590,592,228); rect(details,24,225,592,1164)
			local extra=if detailed then 572 else 0
			rect(pilotPanel,104,838+extra,432,490); rect(launch,72,1348+extra,496,92); rect(feedback,40,1446+extra,560,38)
			rect(help,32,1500+extra,94,30); rect(credits,140,1500+extra,144,30); rect(footer,300,1500+extra,310,30)
		end
		detailsIntro.TextSize=if wide then 13 else 19
		feedback.TextSize=if wide then 12 else 19
		pilotNote.TextSize=if wide then 11 else 16
		pilotSub.TextSize=if wide then 11 else 16
		shipDesc.TextSize=if wide then 12 else 18
		rotateHint.TextSize=if wide then 11 else 16
		local spec=ShipCatalog.Definitions[chosen]
		shipDesc.Text=if wide then spec.Description else spec.ShortDescription
		shield.TextSize=if wide then 11 else 17
		shield.Text=if wide then ("Shield: starts at 0 · pickups add up to %d · braking %d stud/s²"):format(Pickup.MaxShield,Flight.BrakeAcceleration) else ("Shield 0–%d from pickups · braking %d stud/s²"):format(Pickup.MaxShield,Flight.BrakeAcceleration)
		for i=1,4 do
			local row=stats:FindFirstChild("Stat"..i) :: Frame
			local label=row:FindFirstChild("Name") :: TextLabel
			local value=row:FindFirstChild("Value") :: TextLabel
			label.TextSize=if wide then 13 else 20
			value.TextSize=if wide then 13 else 19
		end
		for i,f in cards do
			if wide then rect(f,24+((i-1)%2)*(details.Size.X.Offset-36)/2,123+math.floor((i-1)/2)*214,(details.Size.X.Offset-60)/2,198)
			else rect(f,24,123+(i-1)*257,details.Size.X.Offset-48,245) end
			local body=f:FindFirstChild("Description") :: TextLabel
			local heading=f:FindFirstChild("Title") :: TextLabel
			local status=f:FindFirstChild("Status") :: TextLabel
			body.TextSize=if wide then 13 else 20
			heading.TextSize=if wide then 19 else 24
			status.TextSize=if wide then 10 else 16
		end
	end
	gui:GetPropertyChangedSignal("AbsoluteSize"):Connect(layout)
	local modalShade=View.Frame(gui,"ModalShade",Color3.new(0,0,0),.35)
	modalShade.Size=UDim2.fromScale(1,1); modalShade.ZIndex=100; modalShade.Active=true; modalShade.Visible=false
	UIState.Changed:Connect(function(name)
		modalShade.Visible=gui.Enabled and name~="Hangar"
		if name~="Hangar"then shipOrbit.Cancel();pilotOrbit.Cancel()end
	end)
	local clock=0
	RunService.RenderStepped:Connect(function(dt)
		if not gui.Enabled or not shipStage.Visible then return end
		clock+=dt; ship.CFrame=CFrame.new(0,math.sin(clock*.7)*.08,0)*shipOrbit.GetRotation()*(ship:GetAttribute("MeshRotation") or CFrame.identity)
	end)
	showShip(chosen);selectTab("PLAY"); layout(); updateLaunch(); refreshPresence()
	print("[Project Descent] Hangar UI ready")
end
return Hangar
