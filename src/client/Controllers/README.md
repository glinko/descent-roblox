# Client controllers

M3 uses InputController to read local controls; FlightController sends rate-limited input snapshots but never writes gameplay physics; CameraController follows the server-simulated ship; HUDController renders speed, replicated hull health and the live score table; WeaponController sends primary-fire intent; CombatFXController renders server-confirmed impact and death effects. Audio and match controllers remain later milestone work. M0's empty baseline is preserved in the m0-foundation tag.
