--!strict
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local UserInputService = game:GetService("UserInputService")
local Theme = require(script.Parent.UITheme)
local UIState = require(script.Parent.UIState)
local Input = require(script.Parent.InputController)
local Combat = require(ReplicatedStorage.Shared.Config.CombatConfig)
local HUD = {}

function HUD.Start(respawn: () -> ())
	game:GetService("StarterGui"):SetCoreGuiEnabled(Enum.CoreGuiType.PlayerList, false)
	local player = Players.LocalPlayer
	local gui, canvas = Theme.Screen("FlightHUD", 10)
	local crosshair = Theme.Label(canvas, "Crosshair", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(28, 28), "+", 26)
	crosshair.AnchorPoint = Vector2.new(0.5, 0.5)
	local vitals = Theme.Panel(canvas, "Vitals", UDim2.new(0, 20, 1, -125), UDim2.fromOffset(260, 80))
	local health = Theme.Label(vitals, "Health", UDim2.fromOffset(12, 7), UDim2.fromOffset(236, 22), "HULL 100", 18)
	health.TextXAlignment = Enum.TextXAlignment.Left
	local shield = Theme.Label(vitals, "Shield", UDim2.fromOffset(12, 39), UDim2.fromOffset(236, 22), "SHIELD 0", 16)
	shield.TextXAlignment = Enum.TextXAlignment.Left
	local function bar(parent: Instance, name: string, y: number, color: Color3): Frame
		local back = Instance.new("Frame"); back.Name = name .. "Back"; back.Position = UDim2.fromOffset(12, y)
		back.Size = UDim2.fromOffset(236, 5); back.BackgroundColor3 = Color3.fromRGB(32, 49, 59); back.BorderSizePixel = 0; back.Parent = parent
		local fill = Instance.new("Frame"); fill.Name = name .. "Fill"; fill.Size = UDim2.fromScale(1, 1)
		fill.BackgroundColor3 = color; fill.BorderSizePixel = 0; fill.Parent = back; return fill
	end
	local hullFill = bar(vitals, "Hull", 31, Color3.fromRGB(113, 222, 183))
	local shieldFill = bar(vitals, "Shield", 65, Theme.Cyan)
	local function number(name: string, fallback: number): number
		local v = player:GetAttribute(name); return if typeof(v) == "number" then v else fallback
	end
	local function refreshVitals()
		local hp = number("Health", 100); local maxHp = number("MaxHealth", 100)
		local protected = player:GetAttribute("SpawnProtected") == true
		health.Text = if hp <= 0 then "HULL DESTROYED" else ("HULL %d%s"):format(math.ceil(hp), if protected then " / PROTECTED" else "")
		health.TextColor3 = if hp <= 35 then Color3.fromRGB(255, 170, 110) else Theme.Text
		shield.Text = ("SHIELD %d"):format(number("Shield", 0))
		hullFill.Size = UDim2.fromScale(math.clamp(hp / math.max(1, maxHp), 0, 1), 1)
		shieldFill.Size = UDim2.fromScale(math.clamp(number("Shield", 0) / math.max(1, number("MaxShield", 100)), 0, 1), 1)
	end
	for _, name in {"Health", "MaxHealth", "Shield", "MaxShield", "SpawnProtected"} do player:GetAttributeChangedSignal(name):Connect(refreshVitals) end
	refreshVitals()
	local heatFrame = Theme.Panel(canvas, "Weapon", UDim2.new(0, 20, 1, -174), UDim2.fromOffset(180, 39))
	heatFrame.BackgroundTransparency = 0.35
	local heatText = Theme.Label(heatFrame, "WeaponHeat", UDim2.fromOffset(0, 1), UDim2.fromOffset(180, 22), "LASER READY", 14)
	local heatFill = bar(heatFrame, "WeaponHeat", 28, Theme.Cyan)
	local heatBack = heatFill.Parent :: Frame
	heatBack.Size = UDim2.fromOffset(156, 4)
	local upgrades = Theme.Label(canvas, "Upgrades", UDim2.new(1, -300, 1, -109), UDim2.fromOffset(280, 44), "", 16)
	upgrades.TextXAlignment = Enum.TextXAlignment.Right; upgrades.TextWrapped = true
	local personal = Theme.Label(canvas, "PersonalScore", UDim2.new(1, -300, 1, -64), UDim2.fromOffset(280, 25), "", 18)
	personal.TextXAlignment = Enum.TextXAlignment.Right
	local function refreshScore() personal.Text = ("SCORE %d  /  K %d"):format(number("Score", 0), number("Kills", 0)) end
	player:GetAttributeChangedSignal("Score"):Connect(refreshScore); player:GetAttributeChangedSignal("Kills"):Connect(refreshScore); refreshScore()
	local controls = Theme.Label(canvas, "Controls", UDim2.new(0, 22, 1, -32), UDim2.new(1, -44, 0, 22), "TAB SCORES   /   F CURSOR", 14)
	controls.TextXAlignment = Enum.TextXAlignment.Left; controls.TextColor3 = Theme.Muted
	local reset = Theme.Button(canvas, "Respawn", UDim2.new(1, -130, 1, -32), UDim2.fromOffset(110, 25), "RESET / R")
	reset.TextSize = 13; reset.Activated:Connect(respawn)
	local status = Theme.Label(canvas, "Status", UDim2.new(0.5, -200, 1, -44), UDim2.fromOffset(400, 24), "", 16)
	local help = Theme.Button(canvas, "Help", UDim2.new(0, 20, 0, 80), UDim2.fromOffset(65, 26), "H HELP")
	help.TextSize = 13; help.Activated:Connect(function() UIState.Toggle("Help") end)
	local settings = Theme.Button(canvas, "Settings", UDim2.new(0, 90, 0, 80), UDim2.fromOffset(105, 26), "P SETTINGS")
	settings.TextSize = 13; settings.Activated:Connect(function() UIState.Toggle("Settings") end)
	local credits = Theme.Button(canvas, "Credits", UDim2.new(0, 200, 0, 80), UDim2.fromOffset(100, 26), "C CREDITS")
	credits.TextSize = 13; credits.Activated:Connect(function() UIState.Toggle("Credits") end)
	local board = Theme.Panel(canvas, "Scoreboard", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(550, 100))
	board.AnchorPoint = Vector2.new(0.5, 0.5); board.Visible = false
	local header = Theme.Label(board, "ScoreTitle", UDim2.fromOffset(20, 10), UDim2.fromOffset(510, 25), "PILOT                  SCORE    K    D", 18)
	header.Font = Enum.Font.Code; header.TextXAlignment = Enum.TextXAlignment.Left
	local rows: {TextLabel} = {}
	local connections: {[Player]: {RBXScriptConnection}} = {}
	local function renderBoard()
		local roster = Players:GetPlayers()
		table.sort(roster, function(a, b)
			local sa = a:GetAttribute("Score") or 0; local sb = b:GetAttribute("Score") or 0
			return if sa == sb then a.UserId < b.UserId else sa > sb
		end)
		board.Size = UDim2.fromOffset(550, 54 + #roster * 28)
		for i, pilot in roster do
			local row = rows[i]
			if not row then row = Theme.Label(board, "ScoreRow" .. i, UDim2.fromOffset(20, 39 + (i - 1) * 28), UDim2.fromOffset(510, 24), "", 18); row.Font = Enum.Font.Code; row.TextXAlignment = Enum.TextXAlignment.Left; rows[i] = row end
			row.Visible = true; row.TextColor3 = if pilot == player then Theme.Cyan else Theme.Text
			row.Text = ("%-20s %6d %4d %4d"):format(string.sub(pilot.Name, 1, 20), pilot:GetAttribute("Score") or 0, pilot:GetAttribute("Kills") or 0, pilot:GetAttribute("Deaths") or 0)
		end
		for i = #roster + 1, #rows do rows[i].Visible = false end
	end
	local function watch(pilot: Player)
		local list = {}
		for _, name in {"Score", "Kills", "Deaths"} do table.insert(list, pilot:GetAttributeChangedSignal(name):Connect(renderBoard)) end
		connections[pilot] = list; renderBoard()
	end
	for _, pilot in Players:GetPlayers() do watch(pilot) end
	Players.PlayerAdded:Connect(watch)
	Players.PlayerRemoving:Connect(function(pilot)
		for _, connection in connections[pilot] or {} do connection:Disconnect() end
		connections[pilot] = nil; task.defer(renderBoard)
	end)
	UserInputService.InputBegan:Connect(function(input, processed)
		if not processed and input.KeyCode == Enum.KeyCode.Tab and not UIState.Get() then board.Visible = true; renderBoard() end
	end)
	UserInputService.InputEnded:Connect(function(input) if input.KeyCode == Enum.KeyCode.Tab then board.Visible = false end end)
	UserInputService.WindowFocusReleased:Connect(function() board.Visible = false end)
	UIState.Changed:Connect(function() board.Visible = false end)
	local notice = Theme.Label(canvas, "Notice", UDim2.new(0.5, -220, 0, 116), UDim2.fromOffset(440, 28), "", 19)
	local generation = 0
	local function notify(text: string)
		generation += 1; local token = generation; notice.Text = text; notice.Visible = true
		task.delay(2.5, function() if token == generation then notice.Visible = false end end)
	end
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local pickupFeedback = remotes:WaitForChild("PickupFeedback") :: RemoteEvent
	local playerKilled = remotes:WaitForChild("PlayerKilled") :: RemoteEvent
	pickupFeedback.OnClientEvent:Connect(function(message: any) if typeof(message) == "string" then notify(message) end end)
	playerKilled.OnClientEvent:Connect(function(killerId: any, victimId: any)
		local killer = if typeof(killerId) == "number" then Players:GetPlayerByUserId(killerId) else nil
		local victim = if typeof(victimId) == "number" then Players:GetPlayerByUserId(victimId) else nil
		if killer and victim then notify(killer.Name .. " > " .. victim.Name) end
	end)
	local previousHeat = ""; local previousUpgrades = ""; local previousStatus = ""
	RunService.RenderStepped:Connect(function()
		local now = workspace:GetServerTimeNow(); local mode = player:GetAttribute("PrimaryWeaponState")
		local heat = math.clamp(number("PrimaryHeat", 0), 0, 1)
		local duration = number("PrimaryStateDuration", 0); local elapsed = math.max(0, now - number("PrimaryStateStartedAt", now))
		local remaining = math.max(0, duration - elapsed)
		if mode == "Firing" then heat = math.clamp(heat + elapsed / Combat.PrimaryOverheatSeconds, 0, 1)
		elseif mode == "Cooling" then heat = if duration > 0 then heat * remaining / duration else 0
		elseif mode == "Overheated" then heat = if remaining > 0 then 1 else 0 end
		local text = if mode == "Overheated" and remaining > 0 then ("OVERHEAT %.1fs"):format(remaining)
			elseif mode == "Cooling" and remaining > 0 then ("COOLING %.1fs"):format(remaining)
			elseif heat > 0 then ("HEAT %d%%"):format(math.floor(heat * 100 + 0.5)) else "LASER READY"
		if text ~= previousHeat then heatText.Text = text; previousHeat = text end
		heatFill.Size = UDim2.fromScale(heat, 1)
		heatFill.BackgroundColor3 = if heat >= 0.8 then Color3.fromRGB(255, 157, 82) else Theme.Cyan
		local lines = {}
		local laser = math.max(0, math.ceil(number("LaserUpgradeExpiresAt", 0) - now))
		local rapid = math.max(0, math.ceil(number("RapidFireExpiresAt", 0) - now))
		if laser > 0 then table.insert(lines, ("LASER UPGRADE %ds"):format(laser)) end
		if rapid > 0 then table.insert(lines, ("RAPID FIRE %ds"):format(rapid)) end
		local textUpgrades = table.concat(lines, "\n")
		if textUpgrades ~= previousUpgrades then upgrades.Text = textUpgrades; previousUpgrades = textUpgrades end
		local textStatus = if player:GetAttribute("Alive") == false then "DESTROYED / RESPAWNING" elseif not Input.IsCaptured() and not UIState.Get() then "F TO CAPTURE CURSOR" else ""
		if textStatus ~= previousStatus then status.Text = textStatus; previousStatus = textStatus end
	end)
end
return HUD
