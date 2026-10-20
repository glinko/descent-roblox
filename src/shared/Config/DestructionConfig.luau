--!strict
-- Visual budgets only. Damage, score and match rules remain server gameplay settings.
return table.freeze({
	Lifetime=3.6, FadeAt=2.4, MaxExplosions=4, MaxCollidingFragments=2,
	MaxImpacts=20, MaxDistance=220, FragmentSpeed=17, AngularSpeed=8,
	ShipCollisionGroup="DescentShips", DebrisCollisionGroup="LocalWreckage",
	Styles=table.freeze({
		Mechanical={Effect="Striker_MechanicalBurst",Color=Color3.fromRGB(255,155,70)},
		Organic={Effect="BroodTalon_OrganicBurst",Color=Color3.fromRGB(255,96,73)},
		Ion={Effect="TideborneHunter_IonBurst",Color=Color3.fromRGB(70,225,255)},
		Corrosive={Effect="VenomCrest_CorrosiveBurst",Color=Color3.fromRGB(140,245,75)},
		Energy={Effect="AetherSphere_CoreCollapse",Color=Color3.fromRGB(142,135,255)},
	}),
})
