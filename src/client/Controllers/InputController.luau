--!strict
local UserInputService = game:GetService("UserInputService")
local GuiService = game:GetService("GuiService")
local RunService = game:GetService("RunService")
local Config = require(game.ReplicatedStorage.Shared.Config.FlightConfig)

export type Frame = {translation: Vector3, rotation: Vector3}
local InputController = {}
local keys: {[Enum.KeyCode]: boolean} = {}
local PilotSettings = require(script.Parent.PilotSettings)
local mouse = Vector2.zero
local override: Frame? = nil
local captured = true
local focused = true
local menuOpen = false
local inputBlocked = false
local started = false

local function clear()
	table.clear(keys)
	mouse = Vector2.zero
end

local function updateMouse()
	local active = captured and focused and not menuOpen and not inputBlocked and UserInputService:GetFocusedTextBox() == nil
	UserInputService.MouseBehavior = if active then Enum.MouseBehavior.LockCenter else Enum.MouseBehavior.Default
	UserInputService.MouseIconEnabled = not active
end

function InputController.IsCaptured(): boolean
	return captured and focused and not menuOpen and not inputBlocked and UserInputService:GetFocusedTextBox() == nil
end

function InputController.SetBlocked(blocked: boolean)
	inputBlocked = blocked
	clear()
	updateMouse()
end

function InputController.SetStudioOverride(frame: Frame?)
	assert(RunService:IsStudio(), "Input override is Studio-only")
	override = frame
	clear()
end

function InputController.Read(dt: number): Frame
	if override then return override end
	updateMouse()
	if not InputController.IsCaptured() then
		clear()
		return {translation = Vector3.zero, rotation = Vector3.zero}
	end
	local function held(key: Enum.KeyCode): number return if keys[key] then 1 else 0 end
	local translation = Vector3.new(held(Enum.KeyCode.D) - held(Enum.KeyCode.A),
		held(Enum.KeyCode.Space) - math.max(held(Enum.KeyCode.LeftControl), held(Enum.KeyCode.RightControl)),
		held(Enum.KeyCode.S) - held(Enum.KeyCode.W))
	local delta = mouse
	mouse = Vector2.zero
	local rotation = Vector3.new(-delta.Y * Config.MouseSensitivity * PilotSettings.Get("Sensitivity") / math.max(dt, 1/240),
		-delta.X * Config.MouseSensitivity * PilotSettings.Get("Sensitivity") / math.max(dt, 1/240),
		(held(Enum.KeyCode.Q) - held(Enum.KeyCode.E)) * Config.RollSpeed)
	return {translation = translation, rotation = rotation}
end

function InputController.Start(respawn: () -> ())
	assert(not started, "InputController already started")
	started = true
	UserInputService.InputBegan:Connect(function(input, processed)
		if processed then return end
		if inputBlocked then return end
		if input.KeyCode == Enum.KeyCode.F then
			captured = not captured
			clear()
			updateMouse()
		elseif input.KeyCode == Enum.KeyCode.R then
			respawn()
		elseif InputController.IsCaptured() then
			keys[input.KeyCode] = true
		end
	end)
	UserInputService.InputEnded:Connect(function(input) keys[input.KeyCode] = nil end)
	UserInputService.InputChanged:Connect(function(input, processed)
		if not processed and InputController.IsCaptured() and input.UserInputType == Enum.UserInputType.MouseMovement then
			mouse += Vector2.new(input.Delta.X, input.Delta.Y)
		end
	end)
	UserInputService.WindowFocusReleased:Connect(function() focused = false; clear(); updateMouse() end)
	UserInputService.WindowFocused:Connect(function() focused = true; clear(); updateMouse() end)
	GuiService.MenuOpened:Connect(function() menuOpen = true; clear(); updateMouse() end)
	GuiService.MenuClosed:Connect(function() menuOpen = false; clear(); updateMouse() end)
	UserInputService.TextBoxFocused:Connect(function() clear(); updateMouse() end)
	UserInputService.TextBoxFocusReleased:Connect(function() clear(); updateMouse() end)
	updateMouse()
end

return InputController
