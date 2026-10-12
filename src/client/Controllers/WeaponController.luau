--!strict

local UserInputService = game:GetService("UserInputService")
local Input = require(script.Parent.InputController)

local WeaponController = {}
local started = false

function WeaponController.Start(firePrimary: RemoteEvent)
	assert(not started, "WeaponController already started")
	started = true
	UserInputService.InputBegan:Connect(function(input, processed)
		if processed or input.UserInputType ~= Enum.UserInputType.MouseButton1 or not Input.IsCaptured() then return end
		local camera = workspace.CurrentCamera
		if not camera then return end
		firePrimary:FireServer(camera.CFrame.LookVector)
	end)
end

return WeaponController
