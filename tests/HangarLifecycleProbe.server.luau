--!strict
-- After a real UI launch, install only in the running server. This is a solo guard
-- and lifecycle probe, not multiplayer acceptance. No production settings persist.
local Hangar=require(game.ServerScriptService.Services.HangarService)
local Ship=require(game.ServerScriptService.Services.ShipService)
local player=game.Players:GetPlayers()[1]
local Http=game:GetService("HttpService")
local result: {[string]: any}={}
local ok,problem=pcall(function()
	assert(player:GetAttribute("InHangar")==false and Ship.GetShip(player),"Launch first via UI")
	local life=player:GetAttribute("ShipLife")
	local invalid=Hangar.Request(player,{action="Return"})
	assert(not invalid); result.malformedRejected=true
	local duplicate=Hangar.Request(player,"Launch")
	assert(not duplicate and player:GetAttribute("ShipLife")==life); result.duplicateRejected=true
	task.wait(.8)
	-- Exercise the production return guard with a simulated replicated phase;
	-- no claim of an actual multiplayer match is made by this check.
	local phase=workspace:GetAttribute("MatchPhase")
	workspace:SetAttribute("MatchPhase","Active")
	local denied=Hangar.Request(player,"Return")
	workspace:SetAttribute("MatchPhase",phase)
	assert(not denied and player:GetAttribute("InHangar")==false); result.liveReturnRejected=true
	task.wait(.8)
	assert(Ship.Eliminate(player,true)); result.respawnScheduled=true
	local returned=Hangar.Request(player,"Return")
	assert(returned and player:GetAttribute("InHangar")==true and not Ship.GetShip(player))
	result.returnRemovedShip=true
	task.wait(3.4)
	assert(player:GetAttribute("Alive")==false and not Ship.GetShip(player)); result.pendingRespawnCancelled=true
end)
result.passed=ok;result.problem=if ok then nil else tostring(problem)
workspace:SetAttribute("HangarLifecycleResult",Http:JSONEncode(result))
print("[Hangar acceptance] "..Http:JSONEncode(result))
