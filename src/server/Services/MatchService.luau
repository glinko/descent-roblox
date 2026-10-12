--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Workspace = game:GetService("Workspace")

local MatchConfig = require(ReplicatedStorage.Shared.Config.MatchConfig)
local ShipService = require(script.Parent.ShipService)

type Phase = "Waiting" | "Active" | "Results"

local MatchService = {}
local started = false
local phase: Phase = "Waiting"
local roundNumber = 0
local phaseEndsAt = 0
local winnerUserId = 0
local winnerName = ""
local winningKills = 0
local stateReason = "NeedPlayers"
local stateRevision = 0
local transitionToken = 0
local matchState: RemoteEvent
local requestMatchState: RemoteFunction
local killConnections: {[Player]: RBXScriptConnection} = {}
local beginRound: () -> ()
local refreshWaiting: () -> ()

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

local function playerCount(): number
	return #Players:GetPlayers()
end

local function playerKills(player: Player): number
	local kills = player:GetAttribute("Kills")
	return if typeof(kills) == "number" and kills >= 0 then math.floor(kills) else 0
end

local function ensureStats(player: Player)
	if player:GetAttribute("Score") == nil then player:SetAttribute("Score", 0) end
	if player:GetAttribute("Kills") == nil then player:SetAttribute("Kills", 0) end
	if player:GetAttribute("Deaths") == nil then player:SetAttribute("Deaths", 0) end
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
		reason = stateReason,
	}
end

local function publish()
	stateRevision += 1
	Workspace:SetAttribute("MatchPhase", phase)
	Workspace:SetAttribute("MatchPhaseEndsAt", phaseEndsAt)
	Workspace:SetAttribute("MatchRound", roundNumber)
	Workspace:SetAttribute("MatchWinnerUserId", winnerUserId)
	Workspace:SetAttribute("MatchEndReason", stateReason)
	matchState:FireAllClients(snapshot())
end

local function canStartRound(): (boolean, string)
	local count = playerCount()
	if count < MatchConfig.MinimumPlayers then return false, "NeedPlayers" end
	if count > MatchConfig.MaximumPlayers then return false, "TooManyPlayers" end
	return true, "Starting"
end

local function finishRound(reason: string, winner: Player?, tieKills: number?)
	if phase ~= "Active" then return end
	phase = "Results"
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.ResultsDurationSeconds
	winnerUserId = if winner then winner.UserId else 0
	winnerName = if winner then winner.Name else ""
	winningKills = if winner then playerKills(winner) else tieKills or 0
	stateReason = reason
	transitionToken += 1
	local token = transitionToken
	publish()

	task.delay(MatchConfig.ResultsDurationSeconds, function()
		if not started or transitionToken ~= token or phase ~= "Results" then return end
		phase = "Waiting"
		phaseEndsAt = 0
		winnerUserId = 0
		winnerName = ""
		winningKills = 0
		stateReason = "NeedPlayers"
		refreshWaiting()
	end)
end

local function resolveTimeout()
	if phase ~= "Active" then return end
	local count = playerCount()
	if count < MatchConfig.MinimumPlayers or count > MatchConfig.MaximumPlayers then
		finishRound("NoContest", nil)
		return
	end

	local highestKills = -1
	local leader: Player? = nil
	local tied = false
	for _, player in Players:GetPlayers() do
		local kills = playerKills(player)
		if kills > highestKills then
			highestKills = kills
			leader = player
			tied = false
		elseif kills == highestKills then
			tied = true
		end
	end

	if tied or not leader then
		finishRound("TimeDraw", nil, highestKills)
	else
		finishRound("Time", leader)
	end
end

beginRound = function()
	local ready = canStartRound()
	if phase ~= "Waiting" or not ready then return end

	transitionToken += 1
	local token = transitionToken
	for _, player in Players:GetPlayers() do
		ensureStats(player)
		player:SetAttribute("Score", 0)
		player:SetAttribute("Kills", 0)
		player:SetAttribute("Deaths", 0)
		-- A new round starts from a clean ship and pickup loadout.
		ShipService.Spawn(player)
	end

	roundNumber += 1
	phase = "Active"
	phaseEndsAt = Workspace:GetServerTimeNow() + MatchConfig.RoundDurationSeconds
	winnerUserId = 0
	winnerName = ""
	winningKills = 0
	stateReason = "Active"
	publish()
	task.delay(MatchConfig.RoundDurationSeconds, function()
		if started and transitionToken == token and phase == "Active" then resolveTimeout() end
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
	if phase == "Active" and player.Parent == Players and playerKills(player) >= MatchConfig.ScoreLimit then
		finishRound("Target", player)
	end
end

local function watchPlayer(player: Player)
	ensureStats(player)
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
	elseif phase == "Active" then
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
	task.defer(function()
		if not started then return end
		if phase == "Active" then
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
	return phase == "Active"
end

function MatchService.Start()
	assert(not started, "MatchService already started")
	started = true
	matchState = getOrCreateRemoteEvent("MatchState")
	requestMatchState = getOrCreateRemoteFunction("GetMatchState")
	requestMatchState.OnServerInvoke = function(_player: Player)
		return snapshot()
	end
	phase = "Waiting"
	phaseEndsAt = 0
	Workspace:SetAttribute("MatchPhase", phase)
	Players.PlayerAdded:Connect(onPlayerAdded)
	Players.PlayerRemoving:Connect(onPlayerRemoving)
	for _, player in Players:GetPlayers() do watchPlayer(player) end
	refreshWaiting()
	print("[Project Descent] M6 match service ready")
end

return MatchService
