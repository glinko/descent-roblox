--!strict
-- Install only into the running Server DataModel, not the saved place.
local player = game.Players:GetPlayers()[1]
assert(player)
local service = require(game.ServerScriptService.Services.ShipService)
local first = service.RequestRespawn(player)
local second = service.RequestRespawn(player)
assert(first and not second, "Respawn rate limit failed")
local ship = workspace.Ships:GetChildren()[1] :: Model
local root = ship.PrimaryPart :: BasePart
assert(#workspace.Ships:GetChildren() == 1, "Duplicate runtime ships")
assert(root:GetNetworkOwner() == player and player.ReplicationFocus == root, "Ownership/focus mismatch")
assert(player.Character == nil and not ship:FindFirstChildWhichIsA("Humanoid", true))
assert(root.PrimaryMuzzle:IsA("Attachment") and root.SecondaryMuzzle:IsA("Attachment"))
local result = Instance.new("StringValue")
result.Name = "M1ServerResult"
result.Value = game:GetService("HttpService"):JSONEncode({status="passed",firstResetAccepted=first,
	secondResetRejected=not second,ownerMatches=true,replicationFocusMatches=true,ships=1,noHumanoid=true,muzzleMarkers=true})
result.Parent = workspace.Runtime
print("[M1 acceptance] server reset/ownership passed")
