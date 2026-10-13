--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local MatchConfig = require(ReplicatedStorage.Shared.Config.MatchConfig)

local ScoreService = {}
local started = false
local scoreUpdated: RemoteEvent
local playerKilled: RemoteEvent

local function getOrCreateRemote(name: string): RemoteEvent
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

local function ensureStats(player: Player)
	if player:GetAttribute("Score") == nil then player:SetAttribute("Score", 0) end
	if player:GetAttribute("Kills") == nil then player:SetAttribute("Kills", 0) end
	if player:GetAttribute("Deaths") == nil then player:SetAttribute("Deaths", 0) end
end

local function publish(player: Player)
	local score = player:GetAttribute("Score")
	local kills = player:GetAttribute("Kills")
	local deaths = player:GetAttribute("Deaths")
	scoreUpdated:FireAllClients(player.UserId,
		if typeof(score) == "number" then score else 0,
		if typeof(kills) == "number" then kills else 0,
		if typeof(deaths) == "number" then deaths else 0)
end

function ScoreService.RecordElimination(killer: Player, victim: Player): boolean
	if victim.Parent ~= Players then return false end
	ensureStats(victim)
	victim:SetAttribute("Deaths", (victim:GetAttribute("Deaths") :: number) + 1)
	victim:SetAttribute("Alive", false)
	publish(victim)
	if killer.Parent == Players and killer ~= victim then
		ensureStats(killer)
		killer:SetAttribute("Score", (killer:GetAttribute("Score") :: number) + MatchConfig.KillScore)
		killer:SetAttribute("Kills", (killer:GetAttribute("Kills") :: number) + 1)
		publish(killer)
		playerKilled:FireAllClients(killer.UserId, victim.UserId)
	end
	return true
end

function ScoreService.AddPoints(player: Player, points: number): boolean
	if player.Parent ~= Players or points <= 0 or points ~= points or points == math.huge then return false end
	ensureStats(player)
	local currentScore = player:GetAttribute("Score") :: number
	player:SetAttribute("Score", currentScore + math.floor(points))
	publish(player)
	return true
end

function ScoreService.RecordEnvironmentalDeath(victim: Player): boolean
	if victim.Parent ~= Players then return false end
	ensureStats(victim)
	victim:SetAttribute("Deaths", (victim:GetAttribute("Deaths") :: number) + 1)
	victim:SetAttribute("Alive", false)
	publish(victim)
	return true
end

function ScoreService.Start()
	assert(not started, "ScoreService already started")
	started = true
	scoreUpdated = getOrCreateRemote("ScoreUpdated")
	playerKilled = getOrCreateRemote("PlayerKilled")
	Players.PlayerAdded:Connect(ensureStats)
	for _, player in Players:GetPlayers() do ensureStats(player) end
end

return ScoreService
