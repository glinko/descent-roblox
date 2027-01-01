using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static int checks;
    static void Require(bool value,string error)
    {
        checks++;
        if(!value) throw new Exception(error);
    }
    static void Main(string[] args)
    {
        if(Array.IndexOf(args,"--path")>=0){CheckFullRoute();return;}
        if(Array.IndexOf(args,"--arena")>=0){CheckArena();return;}
        CheckChronicle();
        if(Array.IndexOf(args,"--chronicle")>=0)return;
        CheckWind();
        if(Array.IndexOf(args,"--wind")>=0)return;
        CheckEndings();
        if(Array.IndexOf(args,"--end")>=0)return;
        CheckOrbit();
        if(Array.IndexOf(args,"--orbit")>=0)return;
        CheckSplit();
        if(Array.IndexOf(args,"--split")>=0)return;
        CheckReflection();
        if(Array.IndexOf(args,"--mirror")>=0)return;
        CheckArchitect();
        if(Array.IndexOf(args,"--maker")>=0)return;
        CheckFurnace();
        if(Array.IndexOf(args,"--forge")>=0)return;
        CheckSecondVoice();
        if(Array.IndexOf(args,"--voice")>=0)return;
        CheckReturn();
        if(Array.IndexOf(args,"--return")>=0)return;
        CheckFrontier();
        CheckAtlasLayouts();
        CheckFreightFlights();
        if(Array.IndexOf(args,"--atlas")>=0)return;
        CheckSilence();
        if(Array.IndexOf(args,"--silence")>=0)return;
        CheckIris();
        CheckSignal();
        CheckCooling();
        CheckShift();
        CheckEscort();
        CheckSystems();
        CheckFleet();
        CheckSquad();
        CheckGuards();
        CheckLocations();
        CheckResources();
        CheckArena();
        var laser=new Laser();
        int count=0;
        for(int i=0;i<360;i++) if(laser.Step(true)) count++;
        Require(count==30 && laser.LockTicks==720,"continuous");
        for(int i=0;i<720;i++) Require(!laser.Step(i%3==0),"recovery lock");
        Require(laser.Step(true),"auto resume");
        laser=new Laser();
        for(int i=0;i<180;i++) laser.Step(true);
        for(int i=0;i<90;i++) laser.Step(false);
        Require(laser.Heat==.25f && laser.Step(true),"partial heat");
        var level=new Level();
        level.Route(Level.Exit);
        foreach(var g in Geometry.Build(level))
            Require(g.Indices.Count>0 && g.Vertices.Count<65536,"world mesh");
        foreach(var hull in Hull.All)
            Require(Geometry.Read("Unity/Assets/StreamingAssets/Deathsend",hull.Key).Count==1,"mesh");
        Require(Geometry.Read("Unity/Assets/StreamingAssets/Deathsend","Reactor").Count==6,"reactor materials");
        Console.WriteLine($"Level: {level.Cells.Count} cells, reachable {level.Reachable}");
        Require(level.Reachable==level.Cells.Count-1,"islands"); // core cell excluded
        foreach(var ship in Hull.All)
        {
            var sim=new Sortie(ship,true);
            for(int i=0;i<480;i++) sim.Step(new Command{Move=Z+X+Y});
            Require(sim.P.Velocity.Length()<ship.Speed+.05f && level.IsClear(sim.P.Pos,2.99f),"wall");
            sim.ResetFlight();
            for(int i=0;i<120;i++) sim.Step(new Command{Roll=1});
            Require(Vector3.Dot(sim.P.Up,Y)<0,"roll");
            for(int i=0;i<120;i++) sim.Step(new Command{Look=new Vector2(.014f,.004f)});
            Require(Vector3.Dot(Z,sim.P.Forward)<.5f,"mouse");
            sim=new Sortie(ship,true);
            foreach(var goal in new[]{Level.RelayA,Level.RelayB,Level.Core-Z*15,Level.Exit})
            {
                int i;
                for(i=0;i<45*120 && Distance(goal,sim.P.Pos)>6;i++)
                {
                    var dir=level.Guide(sim.P.Pos,goal)-sim.P.Pos;
                    sim.Step(new Command{Move=Limit(dir/12,1)});
                    Require(level.IsClear(sim.P.Pos,2.98f),"collision");
                }
                Require(i<45*120,$"route {goal} stalled at {sim.P.Pos} -> {level.Guide(sim.P.Pos,goal)}");
                Console.WriteLine($"{ship.Key} -> {goal}: {i/120f:F1}s");
            }
        }
        VerifyDeathsend();
        CheckObjective();
        CheckSession();
        foreach(var hull in Hull.All) CompleteMission(hull);
        CompleteMission(Hull.All[0],true);
        Console.WriteLine($"PASS: {checks} checks");
    }
    static void CheckSession()
    {
        var s=new Session(null);
        s.Update(new Frame{Right=true},1280,720);
        Require(s.Index==1,"cycle");
        s.Update(new Frame{Cursor=new Vector2(86,660),Click=true},1280,720);
        Require(s.Free,"mode click");
        s.Update(new Frame{Cursor=new Vector2(615,657),Click=true},1280,720);
        Require(s.InFlight && s.Game.Free,"launch click");
        s.Update(new Frame{Dt=.05f,Controls=new Command{Move=Z}},1280,720);
        Require(s.Game.P.Velocity.Length()>0 && s.Game.P.Ship==Hull.All[1],"ship launch");
        s.Update(new Frame{Back=true},1280,720);
        int ticks=s.Game.Ticks;
        s.Update(new Frame{Dt=.1f},1280,720);
        Require(s.Mode==ScreenMode.Pause && s.Game.Ticks==ticks,"pause");
        s.Update(new Frame{Tab=true},1280,720);
        Require(s.Bay && s.Game==null,"return");
    }
    // End-to-end using controls only. No position, orientation, HP or phase overrides.
    static void CompleteMission(Hull hull,bool detour=false)
    {
        var s=new Sortie(hull,false);
        int limit=120*150;
        while(!s.Ended && s.Ticks<limit)
        {
            var p=s.P;
            if(detour && s.State==Phase.Escape && !s.Carrying && !s.Salvage)s.ToggleRoute();
            var goal=s.Goal;
            bool escape=s.State==Phase.Escape;
            var target=s.State==Phase.Reactor ? s.Reactor : (goal==Level.RelayA?s.A:s.B);
            var dir=Unit(s.Hint-p.Pos);
            bool attack=!escape && Distance(p.Pos,target.Pos)<46 && s.Map.Visible(p.Pos,target.Pos,target!=s.Reactor);
            var aim=attack ? Unit(target.Pos-p.Pos) : dir;
            var local=Quaternion.Inverse(p.Rotation).Apply(aim);
            var look=new Vector2(MathF.Atan2(local.X,local.Z),MathF.Asin(Math.Clamp(local.Y,-1,1)));
            var move=attack ? Vector3.Zero : Limit((s.Hint-p.Pos)/15,1);
            s.Step(new Command{Move=Quaternion.Inverse(p.Rotation).Apply(move),Look=look*.06f,
                Fire=attack && local.Z>.991f,Brake=attack});
            Require(s.Map.IsClear(s.P.Pos,2.98f),"mission collision");
        }
        Console.WriteLine($"Sortie {hull.Key}: {s.State}, t={s.Time:F1}, armor={s.P.Armor} pos={s.P.Pos} goal={s.Goal}");
        Require(s.State==Phase.Won && (!detour || s.Carrying),"complete mission");
    }

    static void CheckObjective()
    {
        var s=new Sortie(Hull.All[0],false);
        void Fire(Vector3 target,int ticks)
        {
            s.P.Pos=target-Z*16; s.P.Rotation=Quaternion.Identity;
            for(int i=0;i<ticks;i++) s.Step(new Command{Fire=true});
        }
        Fire(Level.Core,13);
        Require(s.Reactor.Hp==420,"lock");
        Fire(Level.RelayB,52); Fire(Level.RelayA,52);
        Require(s.State==Phase.Reactor,"relays");
        Fire(Level.Core,160);
        Require(s.State==Phase.Escape && s.Remaining>44,"meltdown");
        s.P.Pos=Level.Exit; s.Step(default);
        Require(s.State==Phase.Won,"win");
        s=new Sortie(Hull.All[1],false);
        s.P.Pos=Level.RelayA-Z*18;
        s.Step(new Command{Salvo=true});
        Require(s.Shots.Count==3 && s.P.Missiles==3,"salvo");
        for(int i=0;i<60;i++) s.Step(default);
        Require(s.A.Hp==95,"homing");
        s.P.Pos=Level.Hub;
        s.P.Armor=1; s.P.Shield=0;
        s.Shots.Add(new Projectile{Pos=Level.Hub,Velocity=Z});
        s.Step(default);
        Require(s.State==Phase.Lost,"loss");
        s=new Sortie(Hull.All[0],false);
        Fire(Level.RelayA,52); Fire(Level.RelayB,52); Fire(Level.Core,140);
        Require(s.State==Phase.Escape,"timer start");
        s.P.Pos=Level.Dock;
        for(int i=0;i<46*120;i++)s.Step(default);
        Require(s.State==Phase.Lost && s.Remaining==0 && s.P.Armor>0,"timeout");
    }
}
