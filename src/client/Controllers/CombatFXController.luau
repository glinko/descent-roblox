--!strict

local Debris = game:GetService("Debris")
local Players = game:GetService("Players")
local TweenService = game:GetService("TweenService")

local CombatFXController = {}
local started = false

local function makeEffectPart(name: string, color: Color3): Part
	local part = Instance.new("Part")
	part.Name = name
	part.Anchored = true
	part.CanCollide = false
	part.CanTouch = false
	part.CanQuery = false
	part.CastShadow = false
	part.Material = Enum.Material.Neon
	part.Color = color
	part.Parent = workspace.Projectiles
	return part
end

function CombatFXController.Start(combatFX: RemoteEvent)
	assert(not started, "CombatFXController already started")
	started = true
	local feedbackGui = Instance.new("ScreenGui")
	feedbackGui.Name = "CombatFeedback"
	feedbackGui.ResetOnSpawn = false
	feedbackGui.IgnoreGuiInset = true
	feedbackGui.DisplayOrder = 13
	feedbackGui.Parent = Players.LocalPlayer:WaitForChild("PlayerGui")

	local hitMarker = Instance.new("TextLabel")
	hitMarker.Name = "HitConfirm"
	hitMarker.AnchorPoint = Vector2.new(0.5, 0.5)
	hitMarker.Position = UDim2.fromScale(0.5, 0.5)
	hitMarker.Size = UDim2.fromOffset(34, 34)
	hitMarker.BackgroundTransparency = 1
	hitMarker.Text = "×"
	hitMarker.TextColor3 = Color3.fromRGB(255, 255, 255)
	hitMarker.TextStrokeColor3 = Color3.fromRGB(7, 17, 25)
	hitMarker.TextStrokeTransparency = 0.1
	hitMarker.Font = Enum.Font.GothamBold
	hitMarker.TextSize = 30
	hitMarker.Visible = false
	hitMarker.Parent = feedbackGui

	local damageNotice = Instance.new("TextLabel")
	damageNotice.Name = "DamageNotice"
	damageNotice.AnchorPoint = Vector2.new(0.5, 0.5)
	damageNotice.Position = UDim2.new(0.5, 0, 0.58, 0)
	damageNotice.Size = UDim2.fromOffset(280, 32)
	damageNotice.BackgroundTransparency = 1
	damageNotice.TextStrokeColor3 = Color3.fromRGB(7, 17, 25)
	damageNotice.TextStrokeTransparency = 0.15
	damageNotice.Font = Enum.Font.GothamBold
	damageNotice.TextSize = 18
	damageNotice.Visible = false
	damageNotice.Parent = feedbackGui
	local hitGeneration = 0
	local damageGeneration = 0

	combatFX.OnClientEvent:Connect(function(kind: string, first: any, second: any)
		if kind == "HitConfirm" then
			hitGeneration += 1
			local generation = hitGeneration
			hitMarker.Visible = true
			task.delay(0.2, function()
				if hitGeneration == generation then hitMarker.Visible = false end
			end)
		elseif kind == "ShieldHit" or kind == "HullHit" then
			damageGeneration += 1
			local generation = damageGeneration
			damageNotice.Text = if kind == "ShieldHit" then "SHIELD HIT" else "HULL HIT"
			damageNotice.TextColor3 = if kind == "ShieldHit" then Color3.fromRGB(112, 230, 255) else Color3.fromRGB(255, 155, 132)
			damageNotice.Visible = true
			task.delay(0.75, function()
				if damageGeneration == generation then damageNotice.Visible = false end
			end)
		elseif kind == "Laser" and typeof(first) == "Vector3" and typeof(second) == "Vector3" then
			local delta = second - first
			local length = delta.Magnitude
			if length < 0.05 then return end
			local tracer = makeEffectPart("LaserTracer", Color3.fromRGB(80, 225, 255))
			tracer.Size = Vector3.new(0.09, 0.09, length)
			tracer.CFrame = CFrame.lookAt(first, second) * CFrame.new(0, 0, -length / 2)
			Debris:AddItem(tracer, 0.09)
		elseif kind == "Impact" and typeof(first) == "Vector3" then
			local flash = makeEffectPart("LaserImpact", Color3.fromRGB(150, 245, 255))
			flash.Shape = Enum.PartType.Ball
			flash.Size = Vector3.one * 0.7
			flash.CFrame = CFrame.new(first)
			Debris:AddItem(flash, 0.14)
		elseif kind == "Explosion" and typeof(first) == "Vector3" then
			local pulse = makeEffectPart("ShipExplosion", Color3.fromRGB(255, 142, 70))
			pulse.Shape = Enum.PartType.Ball
			pulse.Size = Vector3.one * 1.2
			pulse.Transparency = 0.12
			pulse.CFrame = CFrame.new(first)
			TweenService:Create(pulse, TweenInfo.new(0.28, Enum.EasingStyle.Quad, Enum.EasingDirection.Out), {
				Size = Vector3.one * 8,
				Transparency = 1,
			}):Play()
			Debris:AddItem(pulse, 0.32)
		end
	end)
end

return CombatFXController
