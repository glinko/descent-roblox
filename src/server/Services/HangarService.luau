--!strict
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local AssetService = game:GetService("AssetService")
local EncodingService = game:GetService("EncodingService")
local ShipService = require(script.Parent.ShipService)
local MatchConfig = require(ReplicatedStorage.Shared.Config.MatchConfig)
local ShipCatalog = require(ReplicatedStorage.Shared.Config.ShipCatalog)
local Hangar = {}
local lastRequest: {[Player]: number} = {}
local lastSelection: {[Player]: number} = {}
local ready = false

function Hangar.PrepareNetwork()
	Players.CharacterAutoLoads=false
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	if not remotes:FindFirstChild("HangarAction") then
		local remote = Instance.new("RemoteEvent"); remote.Name = "HangarAction"; remote.Parent = remotes
	end
	if not remotes:FindFirstChild("SelectShip") then
		local remote=Instance.new("RemoteEvent");remote.Name="SelectShip";remote.Parent=remotes
	end
	local function initialize(player: Player)
		player:SetAttribute("InHangar", true); player:SetAttribute("Alive", false)
		player:SetAttribute("SelectedShipId",ShipCatalog.Default)
	end
	Players.PlayerAdded:Connect(initialize)
	Players.PlayerRemoving:Connect(function(player) lastRequest[player] = nil; lastSelection[player]=nil end)
	for _, player in Players:GetPlayers() do initialize(player) end
end

function Hangar.BuildAssets(): Folder
	local assets = Instance.new("Folder"); assets.Name = "HangarAssets"
	for _, folder in game.ServerScriptService.Assets.HangarData:GetChildren() do
		local dimensions = require(folder.Dimensions)
		local sources = folder:GetChildren()
		table.sort(sources, function(a,b) return a.Name < b.Name end)
		local chunks: {string} = {}
		for _, source in sources do
			if source.Name:match("^Chunk") then table.insert(chunks, require(source :: ModuleScript)) end
		end
		local packed = EncodingService:Base64Decode(buffer.fromstring(table.concat(chunks)))
		assert(EncodingService:GetDecompressedBufferSize(packed, Enum.CompressionAlgorithm.Zstd) == dimensions.X * dimensions.Y * 4)
		local image = AssetService:CreateEditableImage({Size=dimensions})
		assert(image, "Hangar image memory budget exhausted")
		image:WritePixelsBuffer(Vector2.zero, dimensions, EncodingService:DecompressBuffer(packed, Enum.CompressionAlgorithm.Zstd))
		local status, content = AssetService:CreateDataModelContentAsync(Content.fromObject(image))
		assert(status == Enum.CreateContentResult.Success, "Hangar image bake failed")
		local carrier = Instance.new("Decal"); carrier.Name = folder.Name; carrier.ColorMapContent = content; carrier.Parent = assets
		image:Destroy(); task.wait()
	end
	local templates=Instance.new("Folder");templates.Name="ShipTemplates"
	local fleet=game.ServerStorage:FindFirstChild("FleetTemplates");assert(fleet,"Fleet must be built before hangar")
	for _,id in ShipCatalog.Order do
		local template=fleet:FindFirstChild(id);assert(template and template:IsA("MeshPart"),"Missing hangar ship")
		local ship=template:Clone();ship.CFrame=CFrame.identity;ship.Parent=templates
	end
	templates.Parent=assets
	local old = ReplicatedStorage:FindFirstChild("HangarAssets"); if old then old:Destroy() end
	assets:SetAttribute("ArtReady",true); assets.Parent = ReplicatedStorage
	return assets
end

function Hangar.SelectShip(player:Player,id:any):(boolean,string)
	if player.Parent~=Players or typeof(id)~="string" or not ShipCatalog.Definitions[id] then return false,"Unknown ship" end
	local now=os.clock()
	if now-(lastSelection[player] or -math.huge)<.2 then return false,"Please wait a moment" end
	lastSelection[player]=now
	if not ready then return false,"Preparing the station..." end
	if player:GetAttribute("InHangar")~=true then return false,"Choose a ship in the hangar" end
	local templates=game.ServerStorage:FindFirstChild("FleetTemplates")
	if not templates or not templates:FindFirstChild(id) then return false,"Ship unavailable" end
	player:SetAttribute("SelectedShipId",id)
	return true,ShipCatalog.Definitions[id].Name.." selected · flight stats unchanged"
end

function Hangar.Request(player: Player, action: any): (boolean, string)
	if player.Parent ~= Players or typeof(action) ~= "string" or (action ~= "Launch" and action ~= "Return") then return false, "Invalid request" end
	local now = os.clock()
	if now - (lastRequest[player] or -math.huge) < 0.75 then return false, "Please wait a moment" end
	lastRequest[player] = now
	if not ready then return false, "Preparing the station..." end
	if action == "Launch" then
		if player:GetAttribute("InHangar") ~= true then return false, "Already in flight" end
		local count = 0
		for _, other in Players:GetPlayers() do if other:GetAttribute("InHangar") == false then count += 1 end end
		if count >= MatchConfig.MaximumPlayers then return false, "Arena full — wait for a slot" end
		player:SetAttribute("InHangar", false)
		local ok, problem = pcall(function() ShipService.Spawn(player) end)
		if not ok then
			player:SetAttribute("InHangar",true); ShipService.RemoveToHangar(player)
			warn("[Project Descent] Hangar launch failed: "..tostring(problem)); return false, "Launch failed; try again"
		end
		return true, "Launch cleared"
	end
	if player:GetAttribute("InHangar") == true then return false, "Already in hangar" end
	local phase = workspace:GetAttribute("MatchPhase")
	if phase ~= "Waiting" and phase ~= "Results" then return false, "Return to hangar after the round" end
	player:SetAttribute("InHangar",true); ShipService.RemoveToHangar(player)
	return true, "Welcome back, pilot"
end

function Hangar.Start()
	ready = true
	local assets = ReplicatedStorage:FindFirstChild("HangarAssets")
	assert(assets, "Hangar art must be prepared first"); assets:SetAttribute("LaunchReady",true)
	local remote = ReplicatedStorage.Remotes.HangarAction :: RemoteEvent
	remote.OnServerEvent:Connect(function(player, action)
		local ok, message = Hangar.Request(player,action)
		remote:FireClient(player,ok,message)
	end)
	local selection=ReplicatedStorage.Remotes.SelectShip :: RemoteEvent
	selection.OnServerEvent:Connect(function(player,id)
		local ok,message=Hangar.SelectShip(player,id)
		local echo=if typeof(id)=="string" and #id<=32 then id else ""
		selection:FireClient(player,ok,message,player:GetAttribute("SelectedShipId"),echo)
	end)
	print("[Project Descent] Hangar ready; launch is server verified")
end
return Hangar
