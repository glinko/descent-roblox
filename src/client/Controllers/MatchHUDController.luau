--!strict

local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")

local MatchHUDController = {}

function MatchHUDController.Start()
	local playerGui = Players.LocalPlayer:WaitForChild("PlayerGui")
	local gui = Instance.new("ScreenGui")
	gui.Name = "MatchHUD"
	gui.ResetOnSpawn = false
	gui.IgnoreGuiInset = true
	gui.DisplayOrder = 11
	gui.Parent = playerGui
	local resetButton = playerGui:WaitForChild("FlightHUD"):WaitForChild("Respawn") :: TextButton

	local panel = Instance.new("Frame")
	panel.Name = "MatchPanel"
	panel.AnchorPoint = Vector2.new(0.5, 0)
	panel.Position = UDim2.new(0.5, 0, 0, 12)
	panel.Size = UDim2.fromOffset(520, 58)
	panel.BackgroundColor3 = Color3.fromRGB(10, 18, 28)
	panel.BackgroundTransparency = 0.22
	panel.BorderSizePixel = 0
	panel.Parent = gui
	local corner = Instance.new("UICorner")
	corner.CornerRadius = UDim.new(0, 6)
	corner.Parent = panel

	local title = Instance.new("TextLabel")
	title.Name = "MatchTitle"
	title.Position = UDim2.fromOffset(10, 5)
	title.Size = UDim2.new(1, -20, 0, 27)
	title.BackgroundTransparency = 1
	title.TextColor3 = Color3.fromRGB(112, 230, 255)
	title.Font = Enum.Font.GothamBold
	title.TextSize = 18
	title.Text = "MELTDOWN  •  CONNECTING"
	title.Parent = panel

	local subtitle = Instance.new("TextLabel")
	subtitle.Name = "MatchSubtitle"
	subtitle.Position = UDim2.fromOffset(10, 32)
	subtitle.Size = UDim2.new(1, -20, 0, 19)
	subtitle.BackgroundTransparency = 1
	subtitle.TextColor3 = Color3.fromRGB(198, 216, 228)
	subtitle.Font = Enum.Font.GothamMedium
	subtitle.TextSize = 14
	subtitle.Text = "WAITING FOR MATCH STATE"
	subtitle.Parent = panel

	local remotes = ReplicatedStorage:WaitForChild("Remotes")
	local matchRemote = remotes:WaitForChild("MatchState") :: RemoteEvent
	local getMatchState = remotes:WaitForChild("GetMatchState") :: RemoteFunction
	local matchSnapshot: {[string]: any}? = nil
	local latestRevision = -1
	local lastTitle = ""
	local lastSubtitle = ""

	local function formatTime(seconds: number): string
		local bounded = math.max(0, math.floor(seconds))
		return ("%02d:%02d"):format(math.floor(bounded / 60), bounded % 60)
	end

	local function render()
		local state = matchSnapshot
		if not state then return end
		local remaining = math.max(0, math.ceil((state.phaseEndsAt :: number) - workspace:GetServerTimeNow()))
		local phase = state.phase :: string
		local nextTitle: string
		local nextSubtitle: string
		if phase == "Active" then
			nextTitle = ("MELTDOWN  •  ROUND %02d  •  %s"):format(state.round :: number, formatTime(remaining))
			nextSubtitle = ("FIRST TO %d KILLS  •  %d / %d PILOTS"):format(
				state.scoreLimit :: number,
				state.playerCount :: number,
				state.maximumPlayers :: number
			)
			title.TextColor3 = Color3.fromRGB(112, 230, 255)
		elseif phase == "Warning" then
			nextTitle = "REACTOR CRITICAL  •  " .. formatTime(remaining)
			nextSubtitle = ("ESCAPE OPENS IN %s  •  COMBAT LIVE  •  %d / %d PILOTS"):format(
				formatTime(remaining),
				state.playerCount :: number,
				state.maximumPlayers :: number
			)
			title.TextColor3 = Color3.fromRGB(255, 184, 70)
		elseif phase == "Escape" then
			nextTitle = "ESCAPE  •  " .. formatTime(remaining)
			nextSubtitle = ("FLY THROUGH GREEN REACTOR EXIT  •  %d ESCAPED  •  COMBAT LIVE"):format(state.escapedCount :: number)
			title.TextColor3 = Color3.fromRGB(90, 255, 170)
		elseif phase == "Results" then
			local reason = state.reason :: string
			local winner = state.winnerName :: string
			if reason == "MeltdownDraw" then
				nextTitle = "MELTDOWN DRAW"
				nextSubtitle = ("TIED AT %d SCORE  •  %d KILLS  •  RESTART IN %s"):format(
					state.winningScore :: number,
					state.winningKills :: number,
					formatTime(remaining)
				)
			elseif reason == "NoContest" then
				nextTitle = "ROUND VOID  •  NO CONTEST"
				nextSubtitle = "NOT ENOUGH PILOTS  •  RESTART IN " .. formatTime(remaining)
			else
				nextTitle = ("ROUND OVER  •  %s WINS"):format(if winner ~= "" then string.upper(winner) else "PILOT")
				if reason == "Target" then
					nextSubtitle = ("TARGET REACHED  •  %d KILLS  •  RESTART IN %s"):format(
						state.winningKills :: number,
						formatTime(remaining)
					)
				else
					nextSubtitle = ("MELTDOWN COMPLETE  •  %d SCORE  •  %d KILLS  •  RESTART IN %s"):format(
						state.winningScore :: number,
						state.winningKills :: number,
						formatTime(remaining)
					)
				end
			end
			title.TextColor3 = Color3.fromRGB(255, 218, 125)
		else
			local count = state.playerCount :: number
			local minimum = state.minimumPlayers :: number
			local maximum = state.maximumPlayers :: number
			local scoreLimit = state.scoreLimit :: number
			if state.reason == "Starting" then
				nextTitle = "MELTDOWN STARTING  •  " .. formatTime(remaining)
				nextSubtitle = ("ROUND %02d  •  FIRST TO %d KILLS"):format((state.round :: number) + 1, scoreLimit)
			else
				nextTitle = ("WAITING FOR PILOTS  •  %d / %d"):format(count, minimum)
				nextSubtitle = if count > maximum
					then ("SERVER LIMIT IS %d PILOTS"):format(maximum)
					else ("MELTDOWN  •  FIRST TO %d KILLS"):format(scoreLimit)
			end
			title.TextColor3 = Color3.fromRGB(218, 239, 250)
		end

		if nextTitle ~= lastTitle then
			title.Text = nextTitle
			lastTitle = nextTitle
		end
		if nextSubtitle ~= lastSubtitle then
			subtitle.Text = nextSubtitle
			lastSubtitle = nextSubtitle
		end
	end

	local function acceptSnapshot(snapshot: any)
		if typeof(snapshot) ~= "table" or typeof(snapshot.revision) ~= "number"
			or typeof(snapshot.phase) ~= "string" or typeof(snapshot.phaseEndsAt) ~= "number"
			or typeof(snapshot.round) ~= "number" or typeof(snapshot.playerCount) ~= "number"
			or typeof(snapshot.minimumPlayers) ~= "number" or typeof(snapshot.maximumPlayers) ~= "number"
			or typeof(snapshot.scoreLimit) ~= "number" or typeof(snapshot.winnerName) ~= "string"
			or typeof(snapshot.winningKills) ~= "number" or typeof(snapshot.winningScore) ~= "number"
			or typeof(snapshot.escapedCount) ~= "number" or typeof(snapshot.reason) ~= "string" then return end
		if snapshot.revision < latestRevision then return end
		if snapshot.phase ~= "Waiting" and snapshot.phase ~= "Active" and snapshot.phase ~= "Warning"
			and snapshot.phase ~= "Escape" and snapshot.phase ~= "Results" then return end
		latestRevision = snapshot.revision
		matchSnapshot = snapshot :: {[string]: any}
		local canReset = snapshot.phase ~= "Active" and snapshot.phase ~= "Warning" and snapshot.phase ~= "Escape"
		resetButton.Active = canReset
		resetButton.AutoButtonColor = canReset
		resetButton.Text = if canReset then "RESET / R" elseif snapshot.phase == "Escape" then "ESCAPE LIVE" else "ROUND LIVE"
		render()
	end

	matchRemote.OnClientEvent:Connect(acceptSnapshot)
	RunService.RenderStepped:Connect(render)
	local ok, currentState = pcall(function()
		return getMatchState:InvokeServer()
	end)
	if ok then
		acceptSnapshot(currentState)
	else
		warn("[Project Descent] Could not request current match state")
	end
end

return MatchHUDController
