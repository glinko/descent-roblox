--!strict

export type PickupType = "Shield" | "Energy" | "LaserUpgrade" | "MissilePack" | "RapidFire"
export type PickupDefinition = {
	DisplayName: string,
	Toast: string,
	Color: Color3,
}
export type SpawnPointDefinition = {
	Name: string,
	PickupType: PickupType,
	PickupIndex: number,
	CellOffset: Vector3,
}

local types: {[string]: PickupDefinition} = table.freeze({
	Shield = table.freeze({
		DisplayName = "SHIELD",
		Toast = "+50 SHIELD",
		Color = Color3.fromRGB(82, 205, 255),
	}),
	Energy = table.freeze({
		DisplayName = "ENERGY",
		Toast = "+25 ENERGY",
		Color = Color3.fromRGB(255, 224, 84),
	}),
	LaserUpgrade = table.freeze({
		DisplayName = "LASER +15",
		Toast = "LASER DAMAGE +15",
		Color = Color3.fromRGB(255, 103, 89),
	}),
	MissilePack = table.freeze({
		DisplayName = "MISSILES +3",
		Toast = "+3 MISSILES",
		Color = Color3.fromRGB(255, 158, 72),
	}),
	RapidFire = table.freeze({
		DisplayName = "RAPID FIRE",
		Toast = "RAPID FIRE",
		Color = Color3.fromRGB(190, 132, 255),
	}),
})

local spawnPoints: {SpawnPointDefinition} = table.freeze({
	table.freeze({Name = "PickupSpawn_Shield", PickupType = "Shield", PickupIndex = 1, CellOffset = Vector3.new(8, 0, 2)}),
	table.freeze({Name = "PickupSpawn_Energy", PickupType = "Energy", PickupIndex = 2, CellOffset = Vector3.new(0, 0, 8)}),
	table.freeze({Name = "PickupSpawn_LaserUpgrade", PickupType = "LaserUpgrade", PickupIndex = 3, CellOffset = Vector3.new(0, 4, -8)}),
	table.freeze({Name = "PickupSpawn_MissilePack", PickupType = "MissilePack", PickupIndex = 4, CellOffset = Vector3.new(8, -4, 1)}),
	table.freeze({Name = "PickupSpawn_RapidFire", PickupType = "RapidFire", PickupIndex = 5, CellOffset = Vector3.new(-8, -4, 0)}),
})

return table.freeze({
	EnabledTypes = table.freeze({Shield = true, Energy = false, LaserUpgrade = true, MissilePack = false, RapidFire = true}),
	SpawnTag = "PickupSpawn",
	ActiveTag = "ActivePickup",
	MaxShield = 100,
	ShieldGrant = 50,
	MaxEnergy = 100,
	EnergyGrant = 25,
	MaxMissileAmmo = 12,
	MissileGrant = 3,
	LaserDamageBonus = 15,
	LaserDuration = 20,
	LaserMaxDuration = 40,
	RapidFireCooldown = 1 / 20,
	RapidFireDuration = 15,
	RapidFireMaxDuration = 30,
	CollectRadius = 10,
	RequestCooldown = 0.15,
	RespawnSeconds = 25,
	MinRespawnSeconds = 1,
	MaxRespawnSeconds = 300,
	VisualHeight = 5,
	VisualDiameter = 3.4,
	Types = types,
	SpawnPoints = spawnPoints,
})
