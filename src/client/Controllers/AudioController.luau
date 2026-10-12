--!strict

local ContentProvider = game:GetService("ContentProvider")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local SoundService = game:GetService("SoundService")
local Config = require(ReplicatedStorage.Shared.Config.AudioConfig)

local AudioController = {}
local started = false

function AudioController.Start(combatFX: RemoteEvent)
	assert(not started, "AudioController already started")
	started = true
	local folder = Instance.new("Folder")
	folder.Name = "ProjectDescentAudio"
	folder.Parent = SoundService
	local sounds: {[string]: Sound} = {}
	local preload: {Instance} = {}
	for name, cue in Config do
		local sound = Instance.new("Sound")
		sound.Name = name
		sound.SoundId = cue.SoundId
		sound.Volume = cue.Volume
		sound.Looped = false
		sound.Parent = folder
		sounds[name] = sound
		table.insert(preload, sound)
	end

	-- These personal cues use four reusable, non-positional sounds. They are
	-- driven by accepted shots and damage confirmed by the server.
	combatFX.OnClientEvent:Connect(function(kind: string)
		local sound = sounds[kind]
		if not sound then return end
		sound:Stop()
		sound.TimePosition = 0
		sound:Play()
	end)

	-- Asset loading must not block flight, HUD, or controller startup.
	task.spawn(function()
		local ok, err = pcall(function()
			ContentProvider:PreloadAsync(preload, function(contentId, status)
				if status ~= Enum.AssetFetchStatus.Success then
					warn(("[Project Descent] Audio asset unavailable: %s (%s)"):format(contentId, status.Name))
				end
			end)
		end)
		if not ok then warn("[Project Descent] Audio preload failed: " .. tostring(err)) end
	end)
end

return AudioController
