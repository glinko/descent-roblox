# Client controllers

InputController reads local controls. FlightController sends bounded input and renders/reconciles an anchored local visual prediction; it never changes the server-owned physical assembly. CameraController follows the predicted copy. WeaponController sends primary-fire intent and draws speculative local tracers; CombatFXController draws server-derived remote tracers, impact flashes, and death effects. Damage, collisions, pickups, and match results remain server-authoritative. M0's empty baseline is preserved in the m0-foundation tag.
