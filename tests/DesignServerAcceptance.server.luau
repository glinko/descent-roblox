--!strict
-- Use ExecuteMultiplayerTestAsync(2, {kind="DesignAcceptance"}) with temporary timers.
local RunService = game:GetService("RunService")
if not RunService:IsStudio() then return end
local StudioTestService = game:GetService("StudioTestService")
local args = StudioTestService:GetTestArgs()
if typeof(args) ~= "table" or args.kind ~= "DesignAcceptance" then return end
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local remote = Instance.new("RemoteEvent"); remote.Name = "DesignTestReport"; remote.Parent = ReplicatedStorage
local reports: {[number]: any} = {}
remote.OnServerEvent:Connect(function(player, report) reports[player.UserId] = report end)
local done = false
task.delay(165, function() if not done then done = true; StudioTestService:EndTest({ok = false, reason = "Design test timeout"}) end end)
local function waitFor(predicate: () -> boolean, timeout: number, reason: string)
	local deadline = os.clock() + timeout
	while not predicate() and os.clock() < deadline do task.wait(0.05) end
	assert(predicate(), reason)
end
local observations: {[string]: any} = {}
local ok, err = xpcall(function()
	waitFor(function() return #Players:GetPlayers() == 2 end, 75, "two clients did not join")
	waitFor(function() local roster = Players:GetPlayers(); return reports[roster[1].UserId] ~= nil and reports[roster[2].UserId] ~= nil end, 30, "client controllers were not ready")
	table.clear(reports)
	waitFor(function() return workspace:GetAttribute("MatchPhase") == "Active" end, 15, "match did not start")
	local roster = Players:GetPlayers(); local a = roster[1]; local b = roster[2]
	a:SetAttribute("DesignTestRole", "Pilot"); b:SetAttribute("DesignTestRole", "Observer")
	assert(#workspace.Ships:GetChildren() == 2, "duplicate ships after startup")
	local services = game.ServerScriptService.Services
	local Ship = require(services.ShipService); local Match = require(services.MatchService); local Score = require(services.ScoreService)
	local Geometry = require(ReplicatedStorage.Shared.Math.ArenaGeometry)
	local arena = workspace.Arena.PvPArena
	local interior = Geometry.BuildInterior(arena)
	observations.connectedCells = interior.count; assert(interior.count == 925, "flight hull topology changed")
	local ra = Ship.GetShip(a).PrimaryPart; local rb = Ship.GetShip(b).PrimaryPart
	local distance = (ra.Position - rb.Position).Magnitude
	local params = RaycastParams.new(); params.FilterType = Enum.RaycastFilterType.Include; params.FilterDescendantsInstances = {arena.HullWalls}
	observations.spawn = {distance = distance, indices = {a:GetAttribute("SelectedSpawnIndex"), b:GetAttribute("SelectedSpawnIndex")}, occluded = workspace:Raycast(ra.Position, rb.Position - ra.Position, params) ~= nil}
	assert(distance >= 24 and observations.spawn.occluded, "spawns are too close or share sightline")
	local indexBefore = b:GetAttribute("SelectedSpawnIndex"); local life = b:GetAttribute("ShipLife")
	Ship.Eliminate(b); Score.RecordEnvironmentalDeath(b)
	waitFor(function() return b:GetAttribute("Alive") == true and b:GetAttribute("ShipLife") ~= life end, 5, "respawn failed")
	assert(b:GetAttribute("SelectedSpawnIndex") ~= indexBefore, "repeated unsafe spawn")
	local count = #game:GetService("CollectionService"):GetTagged("ActivePickup")
	observations.activePickups = count; assert(count == 3, "inactive reserve pickups spawned")
	workspace:SetAttribute("DesignTestPilot", a.UserId)
	for _, spec in {
		{marker = "PickupSpawn_RapidFire", offset = Vector3.new(0, 30, 0), attribute = "RapidFireExpiresAt"},
		{marker = "PickupSpawn_LaserUpgrade", offset = Vector3.new(0, 0, 26), attribute = "LaserUpgradeExpiresAt"},
		{marker = "PickupSpawn_Shield", offset = Vector3.new(0, 0, -26), attribute = "Shield"},
	} do
		local target = arena.Markers.PickupSpawns[spec.marker].Position + Vector3.new(0, 5, 0)
		local root = Ship.GetShip(a).PrimaryPart
		Ship.GetShip(a):PivotTo(CFrame.lookAt(target, target + Vector3.zAxis * -1))
		root.AssemblyLinearVelocity = Vector3.zero; root.AssemblyAngularVelocity = Vector3.zero
		workspace:SetAttribute("DesignTestGoal", target)
		workspace:SetAttribute("DesignTestPickupIndex", arena.Markers.PickupSpawns[spec.marker]:GetAttribute("PickupIndex"))
		workspace:SetAttribute("DesignTestStage", "Pickup")
		local collected, failure = pcall(function()
			waitFor(function() return (a:GetAttribute(spec.attribute) or 0) > 0 end, 5, "server-authoritative pickup intent failed: " .. spec.marker)
		end)
		if not collected then
			observations.pickupFailure = {position = tostring(Ship.GetShip(a).PrimaryPart.Position), phase = workspace:GetAttribute("MatchPhase"),
				attributes = a:GetAttributes(), client = reports[a.UserId], marker = spec.marker}
			error(failure)
		end
		workspace:SetAttribute("DesignTestStage", "Idle")
	end
	observations.pickupIntentsAccepted = true
	a:SetAttribute("LaserUpgradeExpiresAt", 0); a:SetAttribute("RapidFireExpiresAt", 0)
	local sa = Ship.GetShip(a); local sb = Ship.GetShip(b)
	sa:PivotTo(CFrame.lookAt(Vector3.new(502, 160, 512), Vector3.new(522, 160, 512)))
	sb:PivotTo(CFrame.lookAt(Vector3.new(522, 160, 512), Vector3.new(502, 160, 512)))
	sa.PrimaryPart.AssemblyLinearVelocity = Vector3.zero; sb.PrimaryPart.AssemblyLinearVelocity = Vector3.zero
	waitFor(function() return b:GetAttribute("SpawnProtected") ~= true end, 3, "target spawn protection did not expire")
	task.wait(0.4)
	workspace:SetAttribute("DesignTestStage", "Shot")
	waitFor(function() return (b:GetAttribute("Health") or 100) < 100 end, 3, "fire intent did not damage second client")
	observations.laserDamage = 100 - b:GetAttribute("Health"); assert(observations.laserDamage == 35, "laser damage changed")
	workspace:SetAttribute("DesignTestStage", "Idle")
	waitFor(function() return workspace:GetAttribute("MatchPhase") == "Escape" end, 30, "escape phase did not open")
	local gate = arena.Landmarks.MeltdownExit.EscapeTrigger
	Ship.GetShip(a):PivotTo(gate.CFrame); task.wait(0.15)
	if a:GetAttribute("Escaped") ~= true then assert(Match.TryEscape(a), "first checkpoint rejected") end
	Ship.Eliminate(a); Score.RecordEnvironmentalDeath(a)
	waitFor(function() return a:GetAttribute("Alive") == true end, 5, "post-escape respawn failed")
	assert(a:GetAttribute("EscapeSurvivalEligible") == false, "respawn incorrectly keeps survival bonus")
	Ship.GetShip(b):PivotTo(gate.CFrame); task.wait(0.15)
	if b:GetAttribute("Escaped") ~= true then assert(Match.TryEscape(b), "second checkpoint rejected") end
	a:SetAttribute("Kills", 20); task.wait(0.1)
	assert(workspace:GetAttribute("MatchPhase") == "Escape", "kill target truncated escape")
	workspace:SetAttribute("DesignTestStage", "Report")
	waitFor(function() return reports[a.UserId] ~= nil and reports[b.UserId] ~= nil
		and typeof(reports[a.UserId].fov) == "number" and typeof(reports[b.UserId].fov) == "number" end, 3, "client settings reports missing")
	for _, report in reports do assert(math.abs(report.fov - 90) < 0.1 and report.sensitivity == 1.2 and report.uiScale == 1.05 and report.reducedFlashes == 1, "client settings did not apply") end
	observations.clients = reports
	waitFor(function() return workspace:GetAttribute("MatchPhase") == "Results" end, 15, "meltdown did not finish")
	observations.escapeScores = {a = a:GetAttribute("Score"), b = b:GetAttribute("Score")}
	assert(a:GetAttribute("Score") == 500, "dead first escaper got survival points")
	assert(b:GetAttribute("Score") == 400, "living second escaper missing survival points")
	observations.meltdownSurvival = true
end, debug.traceback)
if not done then done = true; StudioTestService:EndTest({ok = ok, error = if ok then nil else err, observations = observations}) end
