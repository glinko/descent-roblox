using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckListener()
    {
        var pilot=new Continuity(null,7714);
        Require(pilot.LogWell(0) && pilot.LogWell(1) && pilot.LogWell(2),"new contact");
        var battle=new Sortie(Hull.All[3],Activity.Resonance,pilot);
        for(int j=0;j<Sortie.MarkAt;j++)battle.Step(new Command{Activate=j==90});
        Require(battle.Misled && battle.Charging && Distance(battle.DecoyPoint,battle.P.Pos)>16,"decoy tracked");
        Require(Vector3.Dot(battle.Bearing,Unit(battle.DecoyPoint-battle.Listener.Pos))>.9999f,"locked decoy");
        var ray=battle.Bearing;
        for(int j=0;j<12;j++)battle.Step(default);
        Require(ray==battle.Bearing,"volley cannot retarget after warning");
        battle.P.Pos=Level.Origin;
        for(int j=0;j<180;j++)battle.Step(default);
        Require(battle.BehindStone && battle.Beat==0 && battle.Shots.Count==0 && battle.VolleyCount==0,"cover interrupts lock");
        var session=new Session(null,416013){Quiet=true};
        int calls=0;session.Play=_=>calls++;
        void Press(Frame f)=>session.Update(f,1280,720);
        Press(new Frame{Signal=true});Press(new Frame{Chart=true});Press(new Frame{Tab=true});
        Press(new Frame{Chart=true});Press(new Frame{Action=true});
        Require(session.Game.Channel==1,"briefing dial copied");
        Press(new Frame{Dt=.1f});
        Require(calls==0 && session.Game.PingPulse>0,"silent pulse");
        Press(new Frame{Chart=true});
        int previous=session.Game.Ticks;
        Press(new Frame{Dt=.09f,Tab=true});Press(new Frame{Dt=.09f});
        Require(session.Game.Ticks==previous && session.Game.Channel==2 && session.Chart.Meters>0,"live map pause, switch");
        for(int j=0;j<3;j++)
        {
            var glyph=Stage.Glyph(j);
            Require(glyph.Glow && glyph.Indices.Count>0 && glyph.Tint.TrueForAll(c=>c==0xffffff),"untinted signal rings");
        }
        Console.WriteLine("ECHO decoy, frozen bearings, cover, map pause, mute and glyphs passed");
    }

    static void CheckSignal()
    {
        CheckListener();
        int runs=0,worst=0;
        var map=new Level(Region.Seam);
        map.Route(Level.Origin);
        Require(map.Reachable==map.Cells.Count,"all seam cells reachable");
        foreach(var mesh in Geometry.Build(map))
            Require(mesh.Vertices.Count<65536 && mesh.Indices.Count>0,"seam geometry");
        for(int i=0;i<3;i++)
        {
            var a=Level.Wells[i];
            Require(map.Trace(a,Level.Mouth(i))==60 && map.Trace(a,Level.Origin)>200,"mouths connected");
            Console.WriteLine($"ECHO {Level.WellNames[i]} route {map.Trace(Level.Origin,a)}m");
        }
        foreach(var hull in Hull.All)
        foreach(var order in new[]{"012","021","102","120","201","210"})
        {
            var profile=new Continuity(null,416013);
            var g=new Sortie(hull,Activity.Resonance,profile);
            int signals=0;
            g.Audio=cue=>{if(cue>=Cue.Fork && cue<=Cue.Spiral)signals|=1<<((int)cue-(int)Cue.Fork);};
            for(int i=0;i<3;i++)
            {
                int channel=order[i]-'0';
                for(int j=0;g.Channel!=channel && j<3;j++)g.ToggleRoute();
                Require(g.Channel==channel && (i!=2 || g.Pinpointed && g.Goal==Level.Wells[channel]),"triangulation");
                int stop=g.Ticks+120*42;
                while(g.Readings==i && g.Ticks<stop)
                {
                    var local=Quaternion.Inverse(g.P.Rotation);
                    g.Step(new Command{Move=local.Apply(Limit((g.Hint-g.P.Pos)/13,1)),Brake=g.WithinBand});
                    Require(map.IsClear(g.P.Pos,2.98f),"route collision");
                }
                Require(g.Readings==i+1 && g.Logged(channel),$"navigation {order} {hull.Key} {g.P.Pos} -> {g.Goal} via {g.Hint}");
            }
            Require(signals==7 && g.FoundSignal && g.Scanned==7,"three bands");
            var foe=g.Listener;
            while(g.Ticks<120*135 && !g.Ended)
            {
                var p=g.P;
                var q=Quaternion.Inverse(p.Rotation);
                var a=q.Apply(Unit(foe.Pos-p.Pos));
                var look=new Vector2(MathF.Atan2(a.X,a.Z),MathF.Asin(Math.Clamp(a.Y,-1,1)));
                var move=g.FragmentReady?Limit((g.Well-p.Pos)/13,1):
                    g.Charging?Vector3.Cross(g.Bearing,g.FanAxis):Limit((g.Well-p.Pos)/16,.6f);
                g.Step(new Command{Move=q.Apply(move),Look=look*.056f,Fire=g.CoreOpen && a.Z>.991f,
                    Repair=g.FragmentReady && g.WithinBand});
                Require(map.IsClear(foe.Pos,foe.Radius-.01f),"listener in rock");
            }
            Require(g.State==Phase.Won && g.VolleyCount>=2 && g.Kills==1 && profile.ContactLogged && profile.BoreMask==0 &&
                !profile.Unlocked && profile.Bugs==0,$"contact {order} {hull.Key} {g.P.Pos} {g.State} {foe.Hp}");
            worst=Math.Max(worst,g.Ticks);runs++;
        }
        Console.WriteLine($"ECHO {runs}/36 all hulls and orders, slowest {worst/120f:F2}s");
        var dir=Path.Combine(Path.GetTempPath(),"ds-echo-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path=Path.Combine(dir,"nexus.ds");
        foreach(bool jobs in new[]{false,true})
        {
            var p=new Continuity(path,416013);
            if(jobs)
            {
                Require(p.Qualify(Activity.Deathmatch,7000),"entry");
                for(int i=1;i<=3;i++)
                    Require(p.Begin(0) && (i<3 || p.Cross(i)) && p.Collect(i) && (i<3 || p.Cross(i)) &&
                        p.Deliver(i) && p.Berth(i,100),"delivery");
                var wing=new Sortie(Hull.All[2],Activity.Escort,p);
                wing.Step(default);
                Require(wing.Suspend() && p.Begin(5) && p.Cross(4) && p.Collect(4),"suspended jobs");
                Require(p.EscapeFault(true) && p.RecordEvacuation(4007) && p.RoutePower(GridPower.Main),"grid");
            }
            var source=File.ReadAllText(path);
            var s=new Sortie(Hull.All[0],Activity.Resonance,p);
            s.P.Pos=Level.Wells[2];s.Step(default);
            Require(s.Channel==2 && !s.Logged(2),"discover off channel");
            s.P.Pos=Level.Origin;s.Step(default);
            Require(s.SampleTicks==0,"unfinished scan interrupted");
            s.P.Pos=Level.Wells[2];
            Directory.CreateDirectory(path+".next");
            for(int i=0;i<Sortie.SyncTicks;i++)s.Step(default);
            Require(s.EchoWriteFailed && p.BoreMask==0 && s.Scanned==0,"save failure");
            Directory.Delete(path+".next");
            s.Step(new Command{Repair=true});
            Require(s.Scanned==4 && File.ReadAllText(path+".pre13")==source,"upgrade retained");
            p=new Continuity(path);
            Require(!p.Fault && p.BoreMask==4 && !p.LogWell(2) && p.LogWell(0),"resume first");
            p=new Continuity(path);
            s=new Sortie(Hull.All[3],Activity.Resonance,p);
            Require(!p.Fault && s.Readings==2 && s.Channel==1 && !s.CanTune && s.P.Pos==Level.Wells[0],"resume two");
            s.P.Pos=Level.Wells[1];
            for(int i=0;i<Sortie.SyncTicks;i++)s.Step(default);
            s.P.Armor=0;s.Step(default);
            Require(s.State==Phase.Lost && !p.ContactLogged,"contact not credited before collection");
            p=new Continuity(path);
            s=new Sortie(Hull.All[0],Activity.Resonance,p);
            Require(s.Listener.Alive && s.Channel==1 && !s.FragmentReady,"resume battle");
            for(int i=0;i<Sortie.MarkAt;i++)s.Step(new Command{Fire=true,Activate=i==0});
            Require(s.Listener.Hp==s.Listener.MaxHp && s.Charging && s.EchoCount==1,"closed shell and radar");
            for(int i=0;i<200;i++)s.Step(default);
            Require(s.P.Shield<35 && s.VolleyCount==1 && s.CoreOpen,"stationary pilot hit");
            s.Listener.Hp=0;s.Step(default);
            Directory.CreateDirectory(path+".next");
            s.Step(new Command{Repair=true});
            Require(!s.Ended && s.EchoWriteFailed && !p.ContactLogged && p.BoreMask==7,"retry contact");
            Directory.Delete(path+".next");
            s.Step(new Command{Repair=true});
            p=new Continuity(path);
            Require(s.State==Phase.Won && p.ContactLogged && !p.Fault && p.BoreMask==0 && p.Escort.Active==jobs &&
                p.Active==jobs && p.Cargo==(jobs?4:0) && p.BestEvacuation==(jobs?4007:0) && p.Power==(jobs?GridPower.Main:GridPower.Off),"unrelated saves preserved");
            Require(p.LogWell(2) && new Continuity(path).ContactLogged,"replay remembers story");
            foreach(var suffix in new[]{"",".bak",".pre12",".pre13",".pre10",".pre11"})File.Delete(path+suffix);
        }
        Directory.Delete(dir);
        Console.WriteLine("ECHO disk resume 1/2/3, v3 and v6 migration, rollback, repeat, cargo and escort passed");
    }
}
