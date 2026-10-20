--!strict
local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local CollectionService = game:GetService("CollectionService")
local Theme = require(script.Parent.UITheme)
local Controller = {}
function Controller.Start()
	local gui, canvas = Theme.Screen("EscapeNavigation", 12)
	local marker = Theme.Panel(canvas, "ExitMarker", UDim2.fromOffset(0, 0), UDim2.fromOffset(220, 48))
	marker.AnchorPoint = Vector2.new(0.5, 0.5)
	local label = Theme.Label(marker, "ExitDirection", UDim2.fromOffset(4, 2), UDim2.new(1, -8, 1, -4), "", 15); label.TextWrapped = true
	local exit = workspace:WaitForChild("Arena"):WaitForChild("PvPArena"):WaitForChild("Landmarks"):WaitForChild("MeltdownExit"):WaitForChild("GatePanel") :: BasePart
	local player = Players.LocalPlayer
	local active = false
	local function phaseChanged()
		local phase = workspace:GetAttribute("MatchPhase")
		active = phase == "Warning" or phase == "Escape"; gui.Enabled = active
		local color = if phase == "Escape" then Color3.fromRGB(105, 243, 166) else Color3.fromRGB(255, 190, 90)
		label.TextColor3 = color
		for _, part in CollectionService:GetTagged("EscapeRoute") do if part:IsA("BasePart") then part.Color = if active then color else Color3.fromRGB(149, 134, 109) end end
	end
	workspace:GetAttributeChangedSignal("MatchPhase"):Connect(phaseChanged); phaseChanged()
	RunService.RenderStepped:Connect(function()
		if not active then return end
		local camera = workspace.CurrentCamera; if not camera then return end
		local viewport = camera.ViewportSize
		local projected = camera:WorldToViewportPoint(exit.Position)
		local dx = projected.X - viewport.X / 2; local dy = projected.Y - viewport.Y / 2
		if projected.Z <= 0 then dx = -dx; dy = -dy end
		local x = math.clamp(viewport.X / 2 + dx, 112, viewport.X - 112)
		local y = math.clamp(viewport.Y / 2 + dy, 155, viewport.Y - 130)
		local scaler = canvas:FindFirstChildOfClass("UIScale")
		local scale = if scaler then scaler.Scale else 1
		marker.Position = UDim2.fromOffset(x / scale, y / scale)
		if player:GetAttribute("Escaped") == true then
			label.Text = if player:GetAttribute("EscapeSurvivalEligible") == true then "CHECKPOINT SECURED\nSTAY ALIVE +100" else "CHECKPOINT SECURED\nSURVIVAL BONUS LOST"
		else
			local direction = if math.abs(dx) > math.abs(dy) then (if dx > 0 then ">" else "<") else (if dy > 0 then "v" else "^")
			label.Text = ("REACTOR %s / %d STUDS\n%s"):format(direction, math.floor((camera.CFrame.Position - exit.Position).Magnitude), if workspace:GetAttribute("MatchPhase") == "Escape" then "GREEN GATE OPEN" else "FIND A ROUTE TO CORE")
		end
	end)
end
return Controller
