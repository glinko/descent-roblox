--!strict
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Theme = require(script.Parent.UITheme)
local HUD = {}
function HUD.Start()
	local gui, canvas = Theme.Screen("MatchHUD", 11)
	local panel = Theme.Panel(canvas, "MatchPanel", UDim2.new(0.5, 0, 0, 15), UDim2.fromOffset(470, 58)); panel.AnchorPoint = Vector2.new(0.5, 0)
	local title = Theme.Label(panel, "MatchTitle", UDim2.fromOffset(10, 5), UDim2.new(1, -20, 0, 26), "CONNECTING", 21)
	local subtitle = Theme.Label(panel, "MatchSubtitle", UDim2.fromOffset(10, 32), UDim2.new(1, -20, 0, 20), "", 15)
	local reset = game.Players.LocalPlayer:WaitForChild("PlayerGui"):WaitForChild("FlightHUD"):WaitForChild("Canvas"):WaitForChild("Respawn") :: TextButton
	local state: {[string]: any}? = nil
	local revision = -1
	local previousTitle = ""; local previousSubtitle = ""
	local function clock(seconds: number): string local n = math.max(0, math.floor(seconds)); return ("%02d:%02d"):format(math.floor(n / 60), n % 60) end
	local function render()
		local s = state; if not s then return end
		local time = clock(math.max(0, math.ceil(s.phaseEndsAt - workspace:GetServerTimeNow())))
		local phase = s.phase
		local a: string; local b: string
		if phase == "Active" then a = "MELTDOWN / " .. time; b = ("FIRST TO %d KILLS  /  %d PILOTS"):format(s.scoreLimit, s.playerCount)
		elseif phase == "Warning" then a = "REACTOR CRITICAL / " .. time; b = "REACH REACTOR / ESCAPE OPENS AFTER WARNING"
		elseif phase == "Escape" then a = "ESCAPE / " .. time; b = ("GREEN REACTOR GATE / %d CHECKPOINTS SECURED"):format(s.escapedCount)
		elseif phase == "Results" then
			a = if s.reason == "NoContest" then "ROUND VOID" elseif s.reason == "MeltdownDraw" then "MELTDOWN DRAW" else (if s.winnerName ~= "" then string.upper(s.winnerName) .. " WINS" else "ROUND OVER")
			b = ("SCORE %d / KILLS %d / RESTART %s"):format(s.winningScore, s.winningKills, time)
		elseif s.reason == "Starting" then a = "LAUNCH IN " .. time; b = "FIRST TO 20 KILLS OR REACTOR MELTDOWN"
		else a = ("WAITING FOR PILOTS / %d OF %d"):format(s.playerCount, s.minimumPlayers); b = "EXPLORE THE STATION / H HELP" end
		title.TextColor3 = if phase == "Escape" then Color3.fromRGB(105, 243, 166) elseif phase == "Warning" then Color3.fromRGB(255, 190, 90) else Theme.Cyan
		if a ~= previousTitle then title.Text = a; previousTitle = a end
		if b ~= previousSubtitle then subtitle.Text = b; previousSubtitle = b end
		reset.Visible = phase == "Waiting" or phase == "Results"
		reset.Active = reset.Visible
	end
	local function accept(value: any)
		if typeof(value) ~= "table" or typeof(value.revision) ~= "number" or value.revision < revision
			or typeof(value.phase) ~= "string" or typeof(value.phaseEndsAt) ~= "number" then return end
		for _, key in {"scoreLimit", "playerCount", "minimumPlayers", "escapedCount", "winningScore", "winningKills"} do if typeof(value[key]) ~= "number" then return end end
		if typeof(value.winnerName) ~= "string" or typeof(value.reason) ~= "string" then return end
		revision = value.revision; state = value; render()
	end
	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local event = remotes:WaitForChild("MatchState") :: RemoteEvent
	local request = remotes:WaitForChild("GetMatchState") :: RemoteFunction
	event.OnClientEvent:Connect(accept)
	local elapsed = 0
	RunService.Heartbeat:Connect(function(dt) elapsed += dt; if elapsed >= 0.1 then elapsed = 0; render() end end)
	task.spawn(function() local ok, snapshot = pcall(function() return request:InvokeServer() end); if ok then accept(snapshot) else warn("[Project Descent] Match snapshot unavailable") end end)
end
return HUD
