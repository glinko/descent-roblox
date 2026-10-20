--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Workspace = game:GetService("Workspace")

local MatchConfig = require(ReplicatedStorage.Shared.Config.MatchConfig)
local FlightConfig = require(ReplicatedStorage.Shared.Config.FlightConfig)
local ShipService = require(script.Parent.ShipService)
local ScoreService = require(script.Parent.ScoreService)

type Phase = "Waiting" | "Active" | "Warning" | "Escape" | "Results"
type ExitState = "Locked" | "Warning" | "Open"

local MatchService = {}
local started = false
local phase: Phase = "Waiting"
local roundNumber = 0
local phaseEndsAt = 0
local winnerUserId = 0
local winnerName = ""
local winningKills = 0
local winningScore = 0
local stateReason = "NeedPlayers"
local stateRevision = 0
local transitionToken = 0
local matchState: RemoteEvent
local requestMatchState: RemoteFunction
local exitModel: Model? = nil
local exitSensor: BasePart? = nil
local exitGate: BasePart? = nil
local exitBeacon: BillboardGui? = nil
local exitLamp: PointLight? = nil
local exitLabel: TextLabel? = nil
local exitFrame: {BasePart} = {}
local escapedPlayers: {[Player]: boolean} = {}
local escapedLife: {[Player]: number} = {}
local lifeConnections: {[Player]: {RBXScriptConnection}} = {}
local firstEscapeUserId = 0
local killConnections: {[Player]: RBXScriptConnection} = {}
local beginRound: () -> ()
local refreshWaiting: () -> ()
local startWarning: () -> ()
local completeEscapePhase: () -> ()

local function getOrCreateRemoteEvent(name: string): RemoteEvent
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local existing = remotes:FindFirstChild(name)
	if existing then
		assert(existing:IsA("RemoteEvent"), name .. " must be a RemoteEvent")
		return existing
	end
	local remote = Instance.new("RemoteEvent")
	remote.Name = name
	remote.Parent = remotes
	return remote
end

local function getOrCreateRemoteFunction(name: string): RemoteFunction
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local existing = remotes:FindFirstChild(name)
	if existing then
		assert(existing:IsA("RemoteFunction"), name .. " must be a RemoteFunction")
		return existing
	end
	local remote = Instance.new("RemoteFunction")
	remote.Name = name
	remote.Parent = remotes
	return remote
end

local function participants(): {Player}
	local ready: {Player} = {}
	for _, player in Players:GetPlayers() do if player:GetAttribute("InHangar") == false then table.insert(ready, player) end end
	return ready
end
local function playerCount(): number return #participants() end

local function playerKills(player: Player): number
	local kills = player:GetAttribute("Kills")
	return if typeof(kills) == "number" and kills >= 0 then math.floor(kills) else 0
end

local function playerScore(player: Player): number
	local score = player:GetAttribute("Score")
	return if typeof(score) == "number" and score >= 0 then math.floor(score) else 0
end

local function ensureStats(player: Player)
	if player:GetAttribute("Score") == nil then player:SetAttribute("Score", 0) end
	if player:GetAttribute("Kills") == nil then player:SetAttribute("Kills", 0) end
	if player:GetAttribute("Deaths") == nil then player:SetAttribute("Deaths", 0) end
	if player:GetAttribute("Escaped") == nil then player:SetAttribute("Escaped", false) end
end

local function isCombatPhase(value: Phase): boolean
	return value == "Active" or value == "Warning" or value == "Escape"
end

local function isLivePhase(value: Phase): boolean
	return isCombatPhase(value)
end

local function escapedCount(): number
	local count = 0
	for player, escaped in escapedPlayers do
		if escaped and player.Parent == Players then count += 1 end
	end
	return count
end

local function snapshot(): {[string]: any}
	return {
		revision = stateRevision,
		phase = phase,
		round = roundNumber,
		phaseEndsAt = phaseEndsAt,
		playerCount = playerCount(),
		minimumPlayers = MatchConfig.MinimumPlayers,
		maximumPlayers = MatchConfig.MaximumPlayers,
		scoreLimit = MatchConfig.ScoreLimit,
		winnerUserId = winnerUserId,
		winnerName = winnerName,
		winningKills = winningKills,
		winningScore = winningScore,
		escapedCount = escapedCount(),
		reason = stateReason,
	}
end

local function publish()
	stateRevision += 1
	local state = snapshot()
	Workspace:SetAttribute("MatchPhase", phase)
	Workspace:SetAttribute("MatchPhaseEndsAt", phaseEndsAt)
	Workspace:SetAttribute("MatchRound", roundNumber)
	Workspace:SetAttribute("MatchWinnerUserId", winnerUserId)
	Workspace:SetAttribute("MatchWinnerScore", winningScore)
	Workspace:SetAttribute("MatchEscapedCount", state.escapedCount)
	Workspace:SetAttribute("MatchEndReason", stateReason)
	matchState:FireAllClients(state)
end

local function setExitState(nextState: ExitState)
	local model = exitModel
	local sensor = exitSensor
	if not model or not sensor then return end

	local color = if nextState == "Open" then Color3.fromRGB(75, 255, 165)
		elseif nextState == "Warning" then Color3.fromRGB(255, 184, 70)
		else Color3.fromRGB(255, 86, 72)
	for _, part in exitFrame do part.Color = color end
	local gate = exitGate
	if gate then
		gate.Color = color
		gate.Transparency = if nextState == "Open" then 0.82 elseif nextState == "Warning" then 0.48 else 0.34
	end
	if exitLamp then
		exitLamp.Color = color
		exitLamp.Enabled = nextState ~= "Locked"
	end
	if exitLabel then
		exitLabel.TextColor3 = color
		exitLabel.Text = if nextState == "Open" then "ESCAPE  •  FLY THROUGH"
			elseif nextState == "Warning" then "REACTOR CRITICAL  •  EXIT LOCKED"
			else "REACTOR EXIT  •  LOCKED"
	end
	if exitBeacon then exitBeacon.Enabled = nextState ~= "Locked" end
	sensor.CanTouch = nextState == "Open"
	model:SetAttribute("ExitState", nextState)
end

local function findExit(): boolean
	local arena = Workspace:FindFirstChild("Arena")
	local pvpArena = if arena then arena:FindFirstChild("PvPArena") else nil
	local landmarks = if pvpArena then pvpArena:FindFirstChild("Landmarks") else nil
	local model = if landmarks then landmarks:FindFirstChild("MeltdownExit") else nil
	if not model or not model:IsA("Model") then return false end
	local sensor = model:FindFirstChild("EscapeTrigger", true)
	local gate = model:FindFirstChild("GatePanel", true)
	local beacon = model:FindFirstChild("ExitBeacon", true)
	local label = if beacon then beacon:FindFirstChild("Label", true) else nil
	if not sensor or not sensor:IsA("BasePart") or not gate or not gate:IsA("BasePart")
		or not beacon or not beacon:IsA("BillboardGui") or not label or not label:IsA("TextLabel") then
		return false
	end

	exitModel = model
	exitSensor = sensor
	exitGate = gate
	exitBeacon = beacon
	exitLabel = label
	local lamp = gate:FindFirstChild("ExitLamp")
	exitLamp = if lamp and lamp:IsA("PointLight") then lamp else nil
	table.clear(exitFrame)
	for _, name in {"FrameLeft", "FrameRight", "FrameTop", "FrameBottom"} do
		local part = model:FindFirstChild(name, true)
		if not part or not part:IsA("BasePart") then return false end
		table.insert(exitFrame, part)
	end
	return true
end

local function canStartRound(): (boolean, string)
	local count = playerCount()
	if count < MatchConfig.MinimumPlayers then return false, "NeedPlayers" end
	if count > MatchConfig.MaximumPlayers then return false, "TooManyPlayers" end
	return true, "Starting"
end

local function finishRound(reason: string, winner: Player?, tieKills: number?, tieScore: number?)
	if not isLivePhase(phase) then return end
	phase = "Results"
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.ResultsDurationSeconds
	winnerUserId = if winner then winner.UserId else 0
	winnerName = if winner then winner.Name else ""
	winningKills = if winner then playerKills(winner) else tieKills or 0
	winningScore = if winner then playerScore(winner) else tieScore or 0
	stateReason = reason
	transitionToken += 1
	local token = transitionToken
	setExitState("Locked")
	publish()

	task.delay(MatchConfig.ResultsDurationSeconds, function()
		if not started or transitionToken ~= token or phase ~= "Results" then return end
		phase = "Waiting"
		phaseEndsAt = 0
		winnerUserId = 0
		winnerName = ""
		winningKills = 0
		winningScore = 0
		stateReason = "NeedPlayers"
		refreshWaiting()
	end)
end

local function resolveMeltdownWinner()
	if phase ~= "Escape" then return end
	local valid, _reason = canStartRound()
	if not valid then
		finishRound("NoContest", nil)
		return
	end

	local highestScore = -1
	local highestKills = -1
	local leader: Player? = nil
	local tied = false
	for _, player in participants() do
		local score = playerScore(player)
		local kills = playerKills(player)
		if score > highestScore or (score == highestScore and kills > highestKills) then
			highestScore = score
			highestKills = kills
			leader = player
			tied = false
		elseif score == highestScore and kills == highestKills then
			tied = true
		end
	end

	if tied or not leader then
		finishRound("MeltdownDraw", nil, highestKills, highestScore)
	else
		finishRound("Meltdown", leader)
	end
end

local function playerFromShipPart(part: Instance): Player?
	local node: Instance? = part
	while node and node ~= Workspace.Ships do
		if node:IsA("Model") then
			local ownerUserId = node:GetAttribute("OwnerUserId")
			if typeof(ownerUserId) == "number" then
				local player = Players:GetPlayerByUserId(ownerUserId)
				if player and ShipService.GetShip(player) == node then return player end
			end
		end
		node = node.Parent
	end
	return nil
end

function MatchService.TryEscape(player: Player): boolean
	local sensor = exitSensor
	if phase ~= "Escape" or not sensor or player.Parent ~= Players
		or player:GetAttribute("Alive") ~= true or escapedPlayers[player] then return false end
	local ship = ShipService.GetShip(player)
	local root = if ship then ship.PrimaryPart else nil
	if not root or not root:IsA("BasePart") then return false end

	local localPosition = sensor.CFrame:PointToObjectSpace(root.Position)
	local halfSize = sensor.Size * 0.5
	local margin = FlightConfig.HullRadius
	if math.abs(localPosition.X) > halfSize.X + margin
		or math.abs(localPosition.Y) > halfSize.Y + margin
		or math.abs(localPosition.Z) > halfSize.Z + margin then return false end

	escapedPlayers[player] = true
	escapedLife[player] = player:GetAttribute("ShipLife") :: number
	player:SetAttribute("Escaped", true)
	player:SetAttribute("EscapeSurvivalEligible", true)
	ScoreService.AddPoints(player, MatchConfig.EscapeScore)
	if firstEscapeUserId == 0 then
		firstEscapeUserId = player.UserId
		ScoreService.AddPoints(player, MatchConfig.FirstEscapeBonus)
	end
	print(("[Project Descent] M8 escape accepted for %s (round %d)"):format(player.Name, roundNumber))
	publish()
	return true
end

local function onExitTouched(hit: BasePart)
	local player = playerFromShipPart(hit)
	if player then MatchService.TryEscape(player) end
end

local function enterEscape()
	if phase ~= "Warning" then return end
	local valid, _reason = canStartRound()
	if not valid then
		finishRound("NoContest", nil)
		return
	end
	phase = "Escape"
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.EscapeDurationSeconds
	stateReason = "Escape"
	setExitState("Open")
	transitionToken += 1
	local token = transitionToken
	publish()
	task.delay(MatchConfig.EscapeDurationSeconds, function()
		if not started or transitionToken ~= token or phase ~= "Escape" then return end
		completeEscapePhase()
	end)
end

startWarning = function()
	if phase ~= "Active" then return end
	local valid, _reason = canStartRound()
	if not valid then
		finishRound("NoContest", nil)
		return
	end
	phase = "Warning"
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.ReactorWarningSeconds
	stateReason = "ReactorCritical"
	setExitState("Warning")
	transitionToken += 1
	local token = transitionToken
	publish()
	task.delay(MatchConfig.ReactorWarningSeconds, function()
		if not started or transitionToken ~= token or phase ~= "Warning" then return end
		enterEscape()
	end)
end

completeEscapePhase = function()
	if phase ~= "Escape" then return end
	local valid, _reason = canStartRound()
	if not valid then
		finishRound("NoContest", nil)
		return
	end

	for _, player in participants() do
		if escapedPlayers[player] then
			if player:GetAttribute("Alive") == true and player:GetAttribute("ShipLife") == escapedLife[player]
				and player:GetAttribute("EscapeSurvivalEligible") == true then
				ScoreService.AddPoints(player, MatchConfig.SurvivalBonus)
			end
		elseif player:GetAttribute("Alive") == true then
			local eliminated = ShipService.Eliminate(player, false)
			if eliminated then ScoreService.RecordEnvironmentalDeath(player) end
		end
	end
	resolveMeltdownWinner()
end

beginRound = function()
	local ready = canStartRound()
	if phase ~= "Waiting" or not ready then return end

	transitionToken += 1
	local token = transitionToken
	table.clear(escapedPlayers)
	table.clear(escapedLife)
	firstEscapeUserId = 0
	for _, player in participants() do
		ensureStats(player)
		player:SetAttribute("Score", 0)
		player:SetAttribute("Kills", 0)
		player:SetAttribute("Deaths", 0)
		player:SetAttribute("Escaped", false)
		player:SetAttribute("EscapeSurvivalEligible", false)
		ShipService.Spawn(player)
	end

	roundNumber += 1
	phase = "Active"
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.RoundDurationSeconds
	winnerUserId = 0
	winnerName = ""
	winningKills = 0
	winningScore = 0
	stateReason = "Active"
	setExitState("Locked")
	publish()
	task.delay(MatchConfig.RoundDurationSeconds, function()
		if started and transitionToken == token and phase == "Active" then startWarning() end
	end)
end

refreshWaiting = function()
	if phase ~= "Waiting" then return end
	local ready, reason = canStartRound()
	if not ready then
		transitionToken += 1
		phaseEndsAt = 0
		stateReason = reason
		publish()
		return
	end
	if stateReason == "Starting" and phaseEndsAt > Workspace:GetServerTimeNow() then
		publish()
		return
	end
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.ReadyCountdownSeconds
	stateReason = "Starting"
	transitionToken += 1
	local token = transitionToken
	publish()
	task.delay(MatchConfig.ReadyCountdownSeconds, function()
		if not started or transitionToken ~= token or phase ~= "Waiting" then return end
		local stillReady = canStartRound()
		if stillReady then
			beginRound()
		else
			refreshWaiting()
		end
	end)
end

local function onKillsChanged(player: Player)
	if phase == "Active" and player:GetAttribute("InHangar") == false and player.Parent == Players and playerKills(player) >= MatchConfig.ScoreLimit then
		finishRound("Target", player)
	end
end

local function watchPlayer(player: Player)
	ensureStats(player)
	local oldLife = lifeConnections[player]
	if oldLife then for _, connection in oldLife do connection:Disconnect() end end
	local function checkSurvival()
		if escapedPlayers[player] and (player:GetAttribute("Alive") ~= true or player:GetAttribute("ShipLife") ~= escapedLife[player]) then
			player:SetAttribute("EscapeSurvivalEligible", false)
		end
	end
	lifeConnections[player] = {player:GetAttributeChangedSignal("Alive"):Connect(checkSurvival), player:GetAttributeChangedSignal("ShipLife"):Connect(checkSurvival), player:GetAttributeChangedSignal("InHangar"):Connect(function()
		if phase == "Waiting" then refreshWaiting() else publish() end
	end)}
	local previous = killConnections[player]
	if previous then previous:Disconnect() end
	killConnections[player] = player:GetAttributeChangedSignal("Kills"):Connect(function()
		onKillsChanged(player)
	end)
end

local function onPlayerAdded(player: Player)
	watchPlayer(player)
	if phase == "Waiting" then
		refreshWaiting()
	elseif isLivePhase(phase) then
		local count = playerCount()
		if count > MatchConfig.MaximumPlayers then
			finishRound("NoContest", nil)
		else
			publish()
		end
	else
		publish()
	end
end

local function onPlayerRemoving(player: Player)
	local connection = killConnections[player]
	if connection then connection:Disconnect() end
	killConnections[player] = nil
	local life = lifeConnections[player]
	if life then for _, item in life do item:Disconnect() end end
	lifeConnections[player] = nil
	escapedLife[player] = nil
	escapedPlayers[player] = nil
	task.defer(function()
		if not started then return end
		if isLivePhase(phase) then
			local count = playerCount()
			if count < MatchConfig.MinimumPlayers or count > MatchConfig.MaximumPlayers then
				finishRound("NoContest", nil)
			else
				publish()
			end
		elseif phase == "Waiting" then
			refreshWaiting()
		else
			publish()
		end
	end)
end

function MatchService.IsActive(): boolean
	return isCombatPhase(phase)
end

function MatchService.Start()
	assert(not started, "MatchService already started")
	started = true
	matchState = getOrCreateRemoteEvent("MatchState")
	requestMatchState = getOrCreateRemoteFunction("GetMatchState")
	requestMatchState.OnServerInvoke = function(_player: Player)
		return snapshot()
	end
	assert(findExit(), "M8 requires Workspace.Arena.PvPArena.Landmarks.MeltdownExit")
	setExitState("Locked")
	local sensor = exitSensor
	assert(sensor, "M8 exit trigger was not resolved")
	sensor.Touched:Connect(onExitTouched)
	phase = "Waiting"
	phaseEndsAt = 0
	Workspace:SetAttribute("MatchPhase", phase)
	Players.PlayerAdded:Connect(onPlayerAdded)
	Players.PlayerRemoving:Connect(onPlayerRemoving)
	for _, player in Players:GetPlayers() do watchPlayer(player) end
	refreshWaiting()
	print("[Project Descent] M8 Meltdown match service ready")
end

return MatchService
