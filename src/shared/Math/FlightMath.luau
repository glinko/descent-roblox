--!strict
local FlightMath = {}

function FlightMath.ClampMagnitude(value: Vector3, limit: number): Vector3
	local length = value.Magnitude
	return if length > limit and length > 0 then value * (limit / length) else value
end

function FlightMath.Approach(value: Vector3, target: Vector3, maxDelta: number): Vector3
	return value + FlightMath.ClampMagnitude(target - value, maxDelta)
end

function FlightMath.IsFinite(value: Vector3): boolean
	return value.X == value.X and value.Y == value.Y and value.Z == value.Z
		and math.abs(value.X) < math.huge and math.abs(value.Y) < math.huge and math.abs(value.Z) < math.huge
end

return table.freeze(FlightMath)
