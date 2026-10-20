--!strict
local Players=game:GetService("Players")
local RS=game:GetService("ReplicatedStorage")
local Config=require(RS.Shared.Config.CombatConfig)
local remote=Instance.new("RemoteEvent"); remote.Name="HeatFixReport"; remote.Parent=RS
local clientReport: any=nil
remote.OnServerEvent:Connect(function(_, report) clientReport=report end)
local observations: any={}
local function waitFor(predicate: () -> boolean, seconds: number, why: string)
 local deadline=os.clock()+seconds
 repeat if predicate() then return end task.wait(0.02) until os.clock()>deadline
 error(why)
end
local ok,err=xpcall(function()
 waitFor(function()return #Players:GetPlayers()==1 and clientReport~=nil and workspace:GetAttribute("MatchPhase")=="Active" end,120,"pilot did not become ready")
 local p=Players:GetPlayers()[1]
 local function mode()return p:GetAttribute("PrimaryWeaponState")end
 local function shots(): number return (p:GetAttribute("M2AcceptedShots") or 0) :: number end
 local function held(value: boolean)workspace:SetAttribute("HeatFixHeld",value)end
 held(true)
 waitFor(function()return mode()=="Firing"end,2,"first burst missing")
 local firstAt=p:GetAttribute("PrimaryStateStartedAt") :: number
 task.wait(1.3)
 held(false)
 waitFor(function()return mode()=="Cooling"end,2,"release did not cool")
 local heat=p:GetAttribute("PrimaryHeat") :: number
 local cooling=p:GetAttribute("PrimaryStateDuration") :: number
 assert(heat>0.35 and heat<0.85,"unexpected partial heat")
 assert(math.abs(cooling-heat*Config.PrimaryCoolingSeconds)<0.001,"cooling not proportional")
 task.wait(0.15)
 local before=shots()
 local resumeRequestedAt=workspace:GetServerTimeNow()
 held(true)
 waitFor(function()return mode()=="Firing"and shots()>before end,0.7,"early re-press waited for complete cooling")
 local carried=p:GetAttribute("PrimaryHeat") :: number
 local startedAt=p:GetAttribute("PrimaryStateStartedAt") :: number
 local duration=p:GetAttribute("PrimaryStateDuration") :: number
 assert(carried>0.25 and carried<heat,"heat was reset or did not cool")
 assert(math.abs(duration-(1-carried)*Config.PrimaryOverheatSeconds)<0.001,"remaining heat duration incorrect")
 observations.resume={delay=workspace:GetServerTimeNow()-resumeRequestedAt,heatBefore=heat,heatAfter=carried,coolingSeconds=cooling,remainingFireSeconds=duration}
 waitFor(function()return mode()=="Overheated"end,4,"resumed heat did not reach overheat")
 local lockAt=p:GetAttribute("PrimaryStateStartedAt") :: number
 assert(math.abs(lockAt-(startedAt+duration))<0.001,"overheat deadline incorrect")
 observations.initialFireSeconds=startedAt-firstAt
 local lockDuration=p:GetAttribute("PrimaryStateDuration") :: number
 assert(lockDuration==Config.PrimaryOverheatLockSeconds,"lock length changed")
 held(false); task.wait(0.15); held(true)
 local lockedShots=shots();task.wait(0.5)
 assert(mode()=="Overheated" and shots()==lockedShots,"trigger taps bypassed overheat")
 waitFor(function()return mode()=="Firing" and shots()>lockedShots end,7,"held trigger did not restart after lock")
 local resumedAt=p:GetAttribute("PrimaryStateStartedAt") :: number
 assert(math.abs(resumedAt-(lockAt+lockDuration))<0.001,"lock recovery deadline incorrect")
 observations.overheat={lockSeconds=lockDuration,restartedAfter=resumedAt-lockAt,noShotsDuringLock=true}
 held(false);waitFor(function()return mode()~="Firing"end,2,"stop after lock missing")
 waitFor(function()return mode()=="Ready"end,4,"cooling to ready missing")
 local tapStart=workspace:GetServerTimeNow();local tapShots=shots()
 for _=1,10 do held(true);task.wait(0.04);held(false);task.wait(0.04) end
 task.wait(0.1)
 local elapsed=workspace:GetServerTimeNow()-tapStart
 local accepted=shots()-tapShots
 assert(accepted<=math.ceil(elapsed/Config.PrimaryCooldown)+1,"tap spam exceeded fire cadence")
 observations.taps={seconds=elapsed,shots=accepted,maxShots=math.ceil(elapsed/Config.PrimaryCooldown)+1}
 observations.damage=Config.PrimaryDamage
 assert(Config.PrimaryDamage==35,"damage changed")
 assert(clientReport.centerClear==true,"ship obstructs center ray")
 assert(clientReport.weaponAtSide==true,"heat panel still central")
end,debug.traceback)
workspace:SetAttribute("HeatFixHeld",false)
workspace:SetAttribute("HeatFixResult",game:GetService("HttpService"):JSONEncode({ok=ok,error=if ok then nil else err,observations=observations,client=clientReport}))
print("[Laser resume acceptance]",ok,err or "passed")
