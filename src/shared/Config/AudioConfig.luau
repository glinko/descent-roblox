--!strict

export type Cue = { SoundId: string, Volume: number }

local cues: {[string]: Cue} = {
	LaserShot = { SoundId = "rbxassetid://79168356351508", Volume = 0.24 },
	HitConfirm = { SoundId = "rbxassetid://73462767631327", Volume = 0.35 },
	ShieldHit = { SoundId = "rbxassetid://122141914056928", Volume = 0.32 },
	HullHit = { SoundId = "rbxassetid://103995857628923", Volume = 0.32 },
}

for _, cue in cues do table.freeze(cue) end
return table.freeze(cues)
