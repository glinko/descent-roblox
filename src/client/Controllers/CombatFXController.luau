--!strict

local Debris = game:GetService("Debris")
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
	combatFX.OnClientEvent:Connect(function(kind: string, first: Vector3, second: Vector3?)
		if kind == "Laser" and second then
			local delta = second - first
			local length = delta.Magnitude
			if length < 0.05 then return end
			local tracer = makeEffectPart("LaserTracer", Color3.fromRGB(80, 225, 255))
			tracer.Size = Vector3.new(0.09, 0.09, length)
			tracer.CFrame = CFrame.lookAt(first, second) * CFrame.new(0, 0, -length / 2)
			Debris:AddItem(tracer, 0.09)
		elseif kind == "Impact" then
			local flash = makeEffectPart("LaserImpact", Color3.fromRGB(150, 245, 255))
			flash.Shape = Enum.PartType.Ball
			flash.Size = Vector3.one * 0.7
			flash.CFrame = CFrame.new(first)
			Debris:AddItem(flash, 0.14)
		elseif kind == "Explosion" then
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
