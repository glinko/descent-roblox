--!strict
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local CombatConfig = require(ReplicatedStorage.Shared.Config.CombatConfig)
local PickupConfig = require(ReplicatedStorage.Shared.Config.PickupConfig)
local Flight = require(script.Parent.FlightController)
local Input = require(script.Parent.InputController)
local HUDController = {}

local function label(parent: Instance, name: string, position: UDim2, size: UDim2, text: string): TextLabel
	local result = Instance.new("TextLabel")
	result.Name = name
	result.Position = position
	result.Size = size
	result.BackgroundTransparency = 1
	result.TextColor3 = Color3.fromRGB(218, 239, 250)
	result.TextStrokeTransparency = 0.4
	result.Font = Enum.Font.GothamMedium
	result.TextSize = 15
	result.Text = text
	result.Parent = parent
	return result
end

function HUDController.Start(respawn: () -> ())
	game:GetService("StarterGui"):SetCoreGuiEnabled(Enum.CoreGuiType.PlayerList, false)
	local gui = Instance.new("ScreenGui")
	gui.Name = "FlightHUD"
	gui.ResetOnSpawn = false
	gui.IgnoreGuiInset = true
	gui.DisplayOrder = 10
	gui.Parent = Players.LocalPlayer:WaitForChild("PlayerGui")
	local crosshair = label(gui, "Crosshair", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(30, 30), "+")
	crosshair.AnchorPoint = Vector2.new(0.5, 0.5)
	crosshair.TextSize = 26
	local title = label(gui, "Title", UDim2.fromOffset(22, 44), UDim2.fromOffset(220, 30), "PROJECT DESCENT")
	title.TextXAlignment = Enum.TextXAlignment.Left
	local healthText = label(gui, "Health", UDim2.fromOffset(22, 78), UDim2.fromOffset(210, 24), "HULL  100 / 100")
	healthText.TextXAlignment = Enum.TextXAlignment.Left
	local healthBack = Instance.new("Frame")
	healthBack.Name = "HealthBarBack"
	healthBack.Position = UDim2.fromOffset(22, 104)
	healthBack.Size = UDim2.fromOffset(210, 8)
	healthBack.BackgroundColor3 = Color3.fromRGB(32, 43, 56)
	healthBack.BorderSizePixel = 0
	healthBack.Parent = gui
	local healthFill = Instance.new("Frame")
	healthFill.Name = "HealthBarFill"
	healthFill.Size = UDim2.fromScale(1, 1)
	healthFill.BackgroundColor3 = Color3.fromRGB(88, 220, 180)
	healthFill.BorderSizePixel = 0
	healthFill.Parent = healthBack
	local resources = label(gui, "Resources", UDim2.fromOffset(22, 117), UDim2.fromOffset(410, 22), "SHIELD  0 / 100  |  ENERGY  0 / 100  |  MISSILES  0 / 12")
	resources.TextXAlignment = Enum.TextXAlignment.Left
	resources.TextSize = 13
	local upgrades = label(gui, "Upgrades", UDim2.fromOffset(22, 139), UDim2.fromOffset(410, 20), "PICKUPS  fly through glowing orbs")
	upgrades.TextXAlignment = Enum.TextXAlignment.Left
	upgrades.TextSize = 13
	local weaponHeatText = label(gui, "WeaponHeat", UDim2.fromOffset(22, 161), UDim2.fromOffset(300, 18), "LASER  10 SHOTS/S  •  READY")
	weaponHeatText.TextXAlignment = Enum.TextXAlignment.Left
	weaponHeatText.TextSize = 13
	local weaponHeatBack = Instance.new("Frame")
	weaponHeatBack.Name = "WeaponHeatBarBack"
	weaponHeatBack.Position = UDim2.fromOffset(22, 181)
	weaponHeatBack.Size = UDim2.fromOffset(210, 7)
	weaponHeatBack.BackgroundColor3 = Color3.fromRGB(32, 43, 56)
	weaponHeatBack.BorderSizePixel = 0
	weaponHeatBack.Parent = gui
	local weaponHeatFill = Instance.new("Frame")
	weaponHeatFill.Name = "WeaponHeatBarFill"
	weaponHeatFill.Size = UDim2.fromScale(0, 1)
	weaponHeatFill.BackgroundColor3 = Color3.fromRGB(88, 220, 230)
	weaponHeatFill.BorderSizePixel = 0
	weaponHeatFill.Parent = weaponHeatBack
	local pickupNotice = label(gui, "PickupNotice", UDim2.new(0.5, -180, 0, 148), UDim2.fromOffset(360, 26), "")
	pickupNotice.TextSize = 18
	pickupNotice.Visible = false
	local pickupFeedback = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("PickupFeedback") :: RemoteEvent
	local noticeGeneration = 0
	pickupFeedback.OnClientEvent:Connect(function(message: any)
		if typeof(message) ~= "string" then return end
		noticeGeneration += 1
		local generation = noticeGeneration
		pickupNotice.Text = "PICKUP  " .. message
		pickupNotice.TextColor3 = Color3.fromRGB(160, 242, 255)
		pickupNotice.Visible = true
		task.delay(2.5, function()
			if noticeGeneration == generation then pickupNotice.Visible = false end
		end)
	end)
	local status = label(gui, "Status", UDim2.new(0, 22, 1, -88), UDim2.new(1, -44, 0, 25), "Waiting for ship...")
	status.TextXAlignment = Enum.TextXAlignment.Left
	local controls = label(gui, "Controls", UDim2.new(0, 22, 1, -55), UDim2.new(1, -44, 0, 40), "H  FLIGHT BRIEFING  |  F  FREE / CAPTURE CURSOR  |  R  RESET OUTSIDE ACTIVE ROUNDS")
	controls.TextSize = 14
	controls.TextXAlignment = Enum.TextXAlignment.Left
	controls.TextWrapped = true
	local button = Instance.new("TextButton")
	button.Name = "Respawn"
	button.Position = UDim2.new(1, -130, 1, -130)
	button.Size = UDim2.fromOffset(108, 30)
	button.BackgroundColor3 = Color3.fromRGB(28, 43, 57)
	button.TextColor3 = Color3.fromRGB(220, 240, 250)
	button.Font = Enum.Font.GothamMedium
	button.TextSize = 13
	button.Text = "RESET / R"
	button.Parent = gui
	button.Activated:Connect(respawn)
	local board = Instance.new("Frame")
	board.Name = "Scoreboard"
	board.AnchorPoint = Vector2.new(1, 0)
	board.Position = UDim2.new(1, -20, 0, 84)
	board.Size = UDim2.fromOffset(320, 48)
	board.BackgroundColor3 = Color3.fromRGB(13, 23, 33)
	board.BackgroundTransparency = 0.18
	board.BorderSizePixel = 0
	board.Parent = gui
	local header = label(board, "ScoreTitle", UDim2.fromOffset(10, 3), UDim2.new(1, -20, 0, 18), ("%-14s %5s %5s %6s"):format("PILOT", "SCORE", "KILLS", "DEATHS"))
	header.TextXAlignment = Enum.TextXAlignment.Left
	header.TextSize = 12
	header.Font = Enum.Font.Code
	type ScoreEntry = {player: Player, score: number, kills: number, deaths: number}
	local scoreRows: {TextLabel} = {}
	local scoreCache: {[number]: {score: number, kills: number, deaths: number}} = {}
	local scoreRemote = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("ScoreUpdated") :: RemoteEvent
	local killedRemote = ReplicatedStorage:WaitForChild("Remotes"):WaitForChild("PlayerKilled") :: RemoteEvent
	local function readStat(player: Player, name: string): number
		local value = player:GetAttribute(name)
		return if typeof(value) == "number" then value else 0
	end
	local function renderScoreboard()
		local roster: {ScoreEntry} = {}
		for _, otherPlayer in Players:GetPlayers() do
			local cached = scoreCache[otherPlayer.UserId]
			table.insert(roster, {
				player = otherPlayer,
				score = if cached then cached.score else readStat(otherPlayer, "Score"),
				kills = if cached then cached.kills else readStat(otherPlayer, "Kills"),
				deaths = if cached then cached.deaths else readStat(otherPlayer, "Deaths"),
			})
		end
		table.sort(roster, function(a: ScoreEntry, b: ScoreEntry): boolean
			if a.score ~= b.score then return a.score > b.score end
			if a.kills ~= b.kills then return a.kills > b.kills end
			return a.player.UserId < b.player.UserId
		end)
		board.Size = UDim2.fromOffset(320, 28 + #roster * 20)
		for index, entry in roster do
			local row = scoreRows[index]
			if not row then
				row = label(board, "ScoreRow" .. index, UDim2.fromOffset(10, 24 + (index - 1) * 20), UDim2.new(1, -20, 0, 18), "")
				row.TextSize = 13
				row.Font = Enum.Font.Code
				row.TextXAlignment = Enum.TextXAlignment.Left
				scoreRows[index] = row
			end
			row.Position = UDim2.fromOffset(10, 24 + (index - 1) * 20)
			row.Text = ("%-14s %5d %5d %6d"):format(string.sub(entry.player.Name, 1, 14), entry.score, entry.kills, entry.deaths)
			row.TextColor3 = if entry.player == Players.LocalPlayer then Color3.fromRGB(112, 230, 255) else Color3.fromRGB(218, 239, 250)
			row.Visible = true
		end
		for index = #roster + 1, #scoreRows do scoreRows[index].Visible = false end
	end
	local function watchScore(player: Player)
		local function refresh()
			scoreCache[player.UserId] = {
				score = readStat(player, "Score"),
				kills = readStat(player, "Kills"),
				deaths = readStat(player, "Deaths"),
			}
			renderScoreboard()
		end
		for _, attribute in {"Score", "Kills", "Deaths"} do
			player:GetAttributeChangedSignal(attribute):Connect(refresh)
		end
		refresh()
	end
	for _, otherPlayer in Players:GetPlayers() do watchScore(otherPlayer) end
	Players.PlayerAdded:Connect(watchScore)
	Players.PlayerRemoving:Connect(function(otherPlayer)
		scoreCache[otherPlayer.UserId] = nil
		task.defer(renderScoreboard)
	end)
	scoreRemote.OnClientEvent:Connect(function(userId: any, score: any, kills: any, deaths: any)
		if typeof(userId) ~= "number" or typeof(score) ~= "number"
			or typeof(kills) ~= "number" or typeof(deaths) ~= "number" then return end
		scoreCache[userId] = {score = score, kills = kills, deaths = deaths}
		renderScoreboard()
	end)
	local feed = label(gui, "KillFeed", UDim2.new(0.5, -210, 0, 115), UDim2.fromOffset(420, 28), "")
	feed.TextSize = 18
	feed.Visible = false
	local feedGeneration = 0
	killedRemote.OnClientEvent:Connect(function(killerUserId: any, victimUserId: any)
		if typeof(killerUserId) ~= "number" or typeof(victimUserId) ~= "number" then return end
		local killer = Players:GetPlayerByUserId(killerUserId)
		local victim = Players:GetPlayerByUserId(victimUserId)
		if not killer or not victim then return end
		feedGeneration += 1
		local generation = feedGeneration
		feed.Text = killer.Name .. "  >  " .. victim.Name
		feed.TextColor3 = if killer == Players.LocalPlayer then Color3.fromRGB(112, 230, 255) else Color3.fromRGB(255, 185, 116)
		feed.Visible = true
		task.delay(3, function()
			if feedGeneration == generation then feed.Visible = false end
		end)
	end)
	local lastResources = ""
	local lastUpgrades = ""
	RunService.RenderStepped:Connect(function()
		local ship = Flight.GetShip()
		local root = if ship and ship.Parent then ship.PrimaryPart else nil
		local player = Players.LocalPlayer
		local health = player:GetAttribute("Health")
		local maxHealth = player:GetAttribute("MaxHealth")
		local shield = player:GetAttribute("Shield")
		local maxShield = player:GetAttribute("MaxShield")
		local energy = player:GetAttribute("Energy")
		local maxEnergy = player:GetAttribute("MaxEnergy")
		local missiles = player:GetAttribute("MissileAmmo")
		local maxMissiles = player:GetAttribute("MaxMissileAmmo")
		if typeof(shield) == "number" and typeof(maxShield) == "number"
			and typeof(energy) == "number" and typeof(maxEnergy) == "number"
			and typeof(missiles) == "number" and typeof(maxMissiles) == "number" then
			local resourceText = ("SHIELD  %d / %d  |  ENERGY  %d / %d  |  MISSILES  %d / %d")
				:format(shield, maxShield, energy, maxEnergy, missiles, maxMissiles)
			if resourceText ~= lastResources then
				resources.Text = resourceText
				lastResources = resourceText
			end
		end
		local serverNow = workspace:GetServerTimeNow()
		local laserExpires = player:GetAttribute("LaserUpgradeExpiresAt")
		local rapidExpires = player:GetAttribute("RapidFireExpiresAt")
		local laserRemaining = if typeof(laserExpires) == "number" then math.max(0, math.ceil(laserExpires - serverNow)) else 0
		local rapidRemaining = if typeof(rapidExpires) == "number" then math.max(0, math.ceil(rapidExpires - serverNow)) else 0
		local activeUpgrades: {string} = {}
		if laserRemaining > 0 then
			table.insert(activeUpgrades, ("LASER +%d  %ds"):format(PickupConfig.LaserDamageBonus, laserRemaining))
		end
		if rapidRemaining > 0 then
			table.insert(activeUpgrades, ("RAPID FIRE  %ds"):format(rapidRemaining))
		end
		local upgradeText = if #activeUpgrades > 0 then table.concat(activeUpgrades, "   |   ") else "PICKUPS  fly through glowing orbs"
		if upgradeText ~= lastUpgrades then
			upgrades.Text = upgradeText
			lastUpgrades = upgradeText
		end
		local weaponMode = player:GetAttribute("PrimaryWeaponState")
		local heatAtStart = player:GetAttribute("PrimaryHeat")
		local weaponPhaseStart = player:GetAttribute("PrimaryStateStartedAt")
		local weaponPhaseDuration = player:GetAttribute("PrimaryStateDuration")
		local heat = if typeof(heatAtStart) == "number" then math.clamp(heatAtStart, 0, 1) else 0
		local phaseRemaining = 0
		if typeof(weaponPhaseStart) == "number" and typeof(weaponPhaseDuration) == "number" then
			local elapsed = math.max(0, serverNow - weaponPhaseStart)
			phaseRemaining = math.max(0, weaponPhaseDuration - elapsed)
			if weaponMode == "Firing" then
				heat = math.clamp(heat + elapsed / CombatConfig.PrimaryOverheatSeconds, 0, 1)
			elseif weaponMode == "Cooling" then
				heat = if weaponPhaseDuration > 0 then heat * (phaseRemaining / weaponPhaseDuration) else 0
			elseif weaponMode == "Overheated" then
				heat = if phaseRemaining > 0 then 1 else 0
			end
		end
		local rapidActive = rapidRemaining > 0
		local shotsPerSecond = if rapidActive then 1 / PickupConfig.RapidFireCooldown else 1 / CombatConfig.PrimaryCooldown
		local heatPercent = math.floor(heat * 100 + 0.5)
		if weaponMode == "Overheated" and phaseRemaining > 0 then
			weaponHeatText.Text = ("LASER OVERHEATED  •  %0.1fs"):format(phaseRemaining)
			weaponHeatText.TextColor3 = Color3.fromRGB(255, 112, 96)
		elseif weaponMode == "Cooling" and phaseRemaining > 0 then
			weaponHeatText.Text = ("LASER COOLING  •  %d%%  •  %0.1fs"):format(heatPercent, phaseRemaining)
			weaponHeatText.TextColor3 = Color3.fromRGB(255, 194, 94)
		elseif weaponMode == "Firing" then
			weaponHeatText.Text = ("LASER HEAT  %d%%  •  %d SHOTS/S"):format(heatPercent, math.floor(shotsPerSecond + 0.5))
			weaponHeatText.TextColor3 = if heat >= 0.8 then Color3.fromRGB(255, 150, 90) else Color3.fromRGB(218, 239, 250)
		else
			weaponHeatText.Text = ("LASER  %d SHOTS/S  •  READY"):format(math.floor(shotsPerSecond + 0.5))
			weaponHeatText.TextColor3 = Color3.fromRGB(112, 230, 255)
		end
		weaponHeatFill.Size = UDim2.fromScale(heat, 1)
		weaponHeatFill.BackgroundColor3 = if weaponMode == "Overheated" then Color3.fromRGB(255, 78, 72)
			elseif heat >= 0.8 then Color3.fromRGB(255, 153, 76)
			elseif weaponMode == "Cooling" then Color3.fromRGB(255, 198, 80)
			else Color3.fromRGB(88, 220, 230)
		if typeof(health) == "number" and typeof(maxHealth) == "number" and maxHealth > 0 then
			local ratio = math.clamp(health / maxHealth, 0, 1)
			local protected = player:GetAttribute("SpawnProtected") == true
			healthText.Text = if ratio <= 0 then "HULL  DESTROYED"
				else ("HULL  %d / %d%s"):format(math.ceil(health), maxHealth, if protected then "  /  SPAWN SHIELD" else "")
			healthText.TextColor3 = if protected then Color3.fromRGB(112, 230, 255) else Color3.fromRGB(218, 239, 250)
			healthFill.Size = UDim2.fromScale(ratio, 1)
			healthFill.BackgroundColor3 = if ratio > 0.45 then Color3.fromRGB(88, 220, 180) else Color3.fromRGB(255, 164, 78)
		end
		if root then
			status.Text = ("SPEED  %02d studs/s   |   %s"):format(math.floor(root.AssemblyLinearVelocity.Magnitude + 0.5), if Input.IsCaptured() then "FLIGHT ACTIVE" else "CURSOR FREE — F TO FLY")
		elseif player:GetAttribute("Alive") == false then
			status.Text = "DESTROYED  |  respawning in 3 seconds"
		end
	end)
end

return HUDController
