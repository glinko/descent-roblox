--!strict

local Players = game:GetService("Players")
local TweenService = game:GetService("TweenService")
local Settings = require(script.Parent.PilotSettings)

local CombatFXController = {}
local started = false
local pools: {[string]: {Part}} = {}
local active: {[Part]: boolean} = {}

local function retire(part: Part, lifetime: number)
	task.delay(lifetime, function() if part.Parent then part.Transparency = 1; active[part] = nil end end)
end

local function makeEffectPart(name: string, color: Color3): Part?
	local pool = pools[name]
	if not pool then pool = {}; pools[name] = pool end
	for _, part in pool do
		if not active[part] then active[part] = true; part.Transparency = 0; part.Color = color; return part end
	end
	if #pool >= (if name == "ShipExplosion" then 8 else 24) then return nil end
	local part = Instance.new("Part")
	part.Name = name
	part.Anchored = true
	part.CanCollide = false
	part.CanTouch = false
	part.CanQuery = false
	part.CastShadow = false
	part.Material = Enum.Material.Neon
	part.Color = color
	part.Parent = workspace:FindFirstChild("Projectiles") or workspace
	table.insert(pool, part); active[part] = true
	return part
end

local function drawTracer(origin: Vector3, endpoint: Vector3)
	local delta = endpoint - origin
	local length = delta.Magnitude
	if length < 0.05 then return end
	local tracer = makeEffectPart("LaserTracer", Color3.fromRGB(80, 225, 255))
	if not tracer then return end
	tracer.Size = Vector3.new(0.09, 0.09, length)
	tracer.CFrame = CFrame.lookAt(origin, endpoint) * CFrame.new(0, 0, -length / 2)
	retire(tracer, 0.09)
end

local function drawImpact(position: Vector3)
	local flash = makeEffectPart("LaserImpact", Color3.fromRGB(150, 245, 255))
	if not flash then return end
	flash.Shape = Enum.PartType.Ball
	flash.Size = Vector3.one * 0.7
	flash.CFrame = CFrame.new(position)
	flash.Transparency = if Settings.Get("ReducedFlashes") == 1 then 0.65 else 0
	retire(flash, 0.14)
end

function CombatFXController.DrawPredictedLaser(origin: Vector3, endpoint: Vector3)
	drawTracer(origin, endpoint)
end

function CombatFXController.Start(combatFX: RemoteEvent, laserFX: UnreliableRemoteEvent)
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
	local direction = Instance.new("TextLabel")
	direction.Name = "IncomingDirection"; direction.AnchorPoint = Vector2.new(0.5, 0.5)
	direction.Position = UDim2.fromScale(0.5, 0.5); direction.Size = UDim2.fromOffset(60, 40)
	direction.BackgroundTransparency = 1; direction.TextColor3 = Color3.fromRGB(255, 173, 110)
	direction.Font = Enum.Font.GothamBold; direction.TextSize = 29; direction.Visible = false; direction.Parent = feedbackGui
	local hitGeneration = 0
	local damageGeneration = 0
	laserFX.OnClientEvent:Connect(function(origin: any, endpoint: any, shooterUserId: any, didHit: any)
		if typeof(origin) ~= "Vector3" or typeof(endpoint) ~= "Vector3" then return end
		if shooterUserId ~= Players.LocalPlayer.UserId then drawTracer(origin, endpoint) end
		if didHit == true then drawImpact(endpoint) end
	end)

	combatFX.OnClientEvent:Connect(function(kind: string, first: any, second: any)
		if kind == "HitConfirm" or kind == "KillConfirm" then
			hitGeneration += 1
			local generation = hitGeneration
			hitMarker.Visible = true
			hitMarker.Text = if kind == "KillConfirm" then "X" else "×"
			hitMarker.TextColor3 = if kind == "KillConfirm" then Color3.fromRGB(255, 201, 113) else Color3.new(1, 1, 1)
			task.delay(0.2, function()
				if hitGeneration == generation then hitMarker.Visible = false end
			end)
		elseif kind == "ShieldHit" or kind == "HullHit" then
			damageGeneration += 1
			local generation = damageGeneration
			damageNotice.Text = if kind == "ShieldHit" then "SHIELD HIT" else "HULL HIT"
			damageNotice.TextColor3 = if kind == "ShieldHit" then Color3.fromRGB(112, 230, 255) else Color3.fromRGB(255, 155, 132)
			damageNotice.Visible = true
			local camera = workspace.CurrentCamera
			if camera and typeof(first) == "Vector3" then
				local source = camera.CFrame:PointToObjectSpace(first)
				local planar = Vector2.new(source.X, -source.Y)
				local offset = if planar.Magnitude > 0.1 then planar.Unit * 88 else Vector2.new(0, 88)
				direction.Position = UDim2.new(0.5, offset.X, 0.5, offset.Y)
				direction.Text = if source.Z > 0 then "REAR" elseif math.abs(source.X) > math.abs(source.Y) then (if source.X > 0 then ">" else "<") else (if source.Y > 0 then "^" else "v")
				direction.Visible = true
			end
			task.delay(0.75, function()
				if damageGeneration == generation then damageNotice.Visible = false; direction.Visible = false end
			end)
		elseif kind == "Laser" and typeof(first) == "Vector3" and typeof(second) == "Vector3" then
			drawTracer(first, second)
		elseif kind == "Impact" and typeof(first) == "Vector3" then
			drawImpact(first)
		elseif kind == "Explosion" and typeof(first) == "Vector3" then
			local pulse = makeEffectPart("ShipExplosion", Color3.fromRGB(255, 142, 70))
			if not pulse then return end
			pulse.Shape = Enum.PartType.Ball
			pulse.Size = Vector3.one * 1.2
			pulse.Transparency = if Settings.Get("ReducedFlashes") == 1 then 0.7 else 0.12
			pulse.CFrame = CFrame.new(first)
			TweenService:Create(pulse, TweenInfo.new(0.28, Enum.EasingStyle.Quad, Enum.EasingDirection.Out), {
				Size = Vector3.one * 8,
				Transparency = 1,
			}):Play()
			retire(pulse, 0.32)
		end
	end)
end

return CombatFXController
