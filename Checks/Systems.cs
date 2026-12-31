using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckSystems()
    {
        var key=new Command{Activate=true};
        for(int i=0;i<6;i++)
        {
            var hull=Hull.All[i];
            Require((int)hull.System==i,"hull mapping");
            var s=new Sortie(hull,true);
            s.Step(key);
            Require(s.Using(hull.System) && s.ActiveLeft==s.Spec.Duration && s.Cooldown==s.Spec.Cooldown,"start "+i);
            for(int j=1;j<s.Spec.Cooldown;j++)s.Step(key);
            Require(s.ActiveLeft==0 && s.Cooldown==1,"cooldown bound "+i);
            s.Step(key);
            Require(s.Cooldown==s.Spec.Cooldown,"re-arm "+i);
            var race=new Sortie(hull,Activity.Racing,null);
            var pair=new Sortie(hull,Activity.Deathmatch,null,true);
            race.Step(key);pair.Step(key);
            Require(!race.SystemsEnabled && !pair.SystemsEnabled && race.Cooldown+pair.Cooldown==0,"competitive fairness");
        }
        var view=new Session(null,416013);
        view.Choose(Activity.Explore);view.Launch();
        void Push(Frame f)=>view.Update(f,1280,720);
        Push(new Frame{Controls=key});
        Push(new Frame{Back=true});
        Push(new Frame{Back=true});
        Push(new Frame{Dt=Sortie.StepSeconds});
        Require(view.InFlight && view.Game.Cooldown==0,"pause clears queued activation");
        Push(new Frame{Controls=key});
        Push(new Frame{Dt=Sortie.StepSeconds});
        Require(view.Game.ActiveLeft>0,"high refresh input retained");

        var radar=new Sortie(Hull.All[0],Activity.Deathmatch,null);
        radar.Step(key);
        Require(radar.EchoCount>0 && radar.EchoAt(0).At==radar.Targets[0].Home,"first echo");
        for(int j=1;j<radar.EchoCount;j++)
            Require(Distance(radar.Emission,radar.EchoAt(j-1).At)<=Distance(radar.Emission,radar.EchoAt(j).At),"near echoes first");
        var snap=radar.EchoAt(0).At;
        for(int i=0;i<100;i++)radar.Step(default);
        Require(radar.EchoAt(0).At==snap && radar.Targets[0].Pos!=snap,"snapshot not tracking");
        for(int i=0;i<260;i++)radar.Step(default);
        Require(radar.EchoCount==0,"echo fades");
        var claw=new Sortie(Hull.All[1],true);
        claw.Supplies.Add(new Supply(claw.P.Pos+Z*24){Salvage=true});
        claw.Step(default);
        Require(claw.P.Shield==35,"passive scrap");
        claw.Step(key);
        Require(claw.P.Shield==53 && claw.Supplies[0].Used,"salvage");
        claw.Step(default);
        Require(claw.P.Shield==53,"salvage once");
        var boost=new Sortie(Hull.All[2],true);
        var baseShip=new Sortie(Hull.All[2],true);
        for(int i=0;i<105;i++)
        {
            boost.Step(new Command{Activate=i==0,Move=Z});
            baseShip.Step(new Command{Move=Z});
        }
        Require(boost.P.Velocity.Z>baseShip.P.Velocity.Z*1.3f,"surge");
        var decoy=new Sortie(Hull.All[3],Activity.Deathmatch,null);
        var hunter=decoy.Targets[0];
        hunter.Pos=Level.Dock+Z*72;
        for(int i=0;i<16;i++)decoy.Step(default);
        decoy.Step(key);
        Require(!decoy.Misled,"visible pilot");
        decoy.P.Pos=Level.Dock-X*50;
        Require(decoy.Map.IsClear(decoy.P.Pos,Pilot.Radius) && !decoy.Map.Visible(hunter.Pos,decoy.P.Pos),"corner setup");
        for(int i=0;i<30;i++)decoy.Step(default);
        Require(decoy.Misled && !hunter.Guard.Engaged && decoy.Shots.Count==0 && decoy.DecoyPoint.Z>Level.Dock.Z,"detached lure");
        decoy.P.Pos=Level.Dock+Z*35;
        for(int i=0;i<65;i++)decoy.Step(default);
        Require(hunter.Guard.Engaged,"reacquisition");
        var jump=new Sortie(Hull.All[4],true);
        jump.P.Pos=-Z*60+X*6;jump.P.Rotation=Face(X);
        jump.Step(key);
        Require(jump.Cooldown==0 && jump.Map.IsClear(jump.P.Pos,Pilot.Radius),"blocked jump free");
        jump.P.Rotation=Face(Z);
        var from=jump.P.Pos;
        jump.Step(key);
        Require(Math.Abs(Distance(from,jump.P.Pos)-26)<.01f,"clear jump");
        var heavy=new Sortie(Hull.All[5],true);
        void Hit()=>heavy.Shots.Add(new Projectile{Pos=heavy.P.Pos,Velocity=Z,Damage=20});
        Hit();heavy.Step(key);
        Require(heavy.P.Shield==30,"plates");
        for(int i=0;i<359;i++)heavy.Step(default);
        Hit();heavy.Step(default);
        Require(heavy.P.Shield==10,"plates expired");
        Console.WriteLine("SYSTEMS 6/6, input, timing, snapshot, salvage, surge, lure, sweep, plates, competitive lockout");

        foreach(var fit in new[]{(1,"mandible"),(2,"sweep"),(5,"shield-leaf")})
        {
            var cam=new Session(null,416013);
            cam.Choose(Activity.Explore);cam.Cycle(fit.Item1);cam.Launch();
            cam.Update(new Frame{Dt=.08f,Controls=key},1280,720);
            var exterior=new FleetCheck();Stage.Draw(cam,exterior);
            cam.Update(new Frame{Camera=true},1280,720);
            var inside=new FleetCheck();Stage.Draw(cam,inside);
            Require(exterior.Items.ContainsKey(fit.Item2) && !inside.Items.ContainsKey(fit.Item2),"cockpit clipping "+fit.Item2);
        }
        var chart=new Session(null,416013);
        chart.Choose(Activity.Haul);chart.Launch();
        chart.Update(new Frame{Chart=true},1280,720);
        chart.Update(new Frame{Held=true,Delta=new Vector2(97,58)},1280,720);
        var before=chart.Chart;
        chart.Update(new Frame{Tab=true},1280,720);
        Require(before.Yaw!= -30 && chart.Chart.Yaw==before.Yaw && chart.Chart.Pitch==before.Pitch &&
            chart.Chart.Meters==before.OtherMeters && chart.Chart.OtherMeters==before.Meters && chart.Game.Sleeping,"hold map angle and swap routes");
        var noise=new Sortie(Hull.All[0],Activity.Haul,null);
        noise.P.Pos=Level.Sill+Z*15;noise.Step(key);
        Require(noise.Run.Alert && !noise.Run.UsedLift,"radar wakes sentries outside detector");
        foreach(int mass in new[]{1,4})
        {
            int quiet=0;
            foreach(bool bypass in new[]{true,false})
            {
                var profile=new Continuity(null,416013);
                var g=new Sortie(Hull.All[5],Activity.Haul,profile,cargo:mass);
                g.SetBypass(!bypass);g.SetBypass(bypass);
                Require(g.Sleeping && g.QuietLength>g.LiftLength && g.Hold==mass,"no alert on planning");
                while(!g.Ended && g.Ticks<120*130)
                    g.Step(new Command{Move=Quaternion.Inverse(g.P.Rotation).Apply(Limit((g.Hint-g.P.Pos)/13,1))});
                var result=$"HAUL {mass} {(bypass?"quiet":"lift")} {g.State} ticks={g.Run.Ticks} damage={g.Run.Damage} alarm={g.Run.Alert} shaft={g.Run.UsedLift}";
                Console.WriteLine(result);
                Require(g.State==Phase.Won && g.Run.Alert!=bypass && g.Run.UsedLift!=bypass && g.Run.Ticks==g.Ticks &&
                    !profile.Active && !profile.Unlocked && profile.Completed==0,result+" at "+g.P.Pos+" to "+g.Hint);
                if(bypass){quiet=g.Ticks;Require(g.Run.Damage==0,"undetected");}
                else Require(g.Ticks<quiet,"lift shortcut");
            }
        }
        // A-17 varies by Seed & 3. Exercise every hull at capacity on each gallery layout.
        for(int variant=0;variant<4;variant++)
        foreach(var hull in Hull.All)
        foreach(bool quiet in new[]{true,false})
        {
            var g=new Sortie(hull,Activity.Haul,new Continuity(null,416013+variant));
            g.SetBypass(quiet);
            while(!g.Ended && g.Ticks<120*55)
                g.Step(new Command{Move=Quaternion.Inverse(g.P.Rotation).Apply(Limit((g.Hint-g.P.Pos)/13,1))});
            Require(g.State==Phase.Won && g.Hold==hull.Hold && g.Run.Alert!=quiet && g.Run.UsedLift!=quiet &&
                (!quiet || g.Run.Damage==0),$"variant {g.Map.Seed} {hull.Key} quiet={quiet} {g.State} at {g.P.Pos}");
        }
        Console.WriteLine("HAUL 48/48 at capacity, four layouts, both paths, six hulls");
        string dir=Path.Combine(Path.GetTempPath(),"ds-systems-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"nexus.ds");
        var a=new Continuity(path,416013);
        Require(a.Qualify(Activity.Racing,8000),"campaign");
        for(int i=1;i<=4;i++)
            Require(a.Begin(0) && (i<3||a.Cross(i)) && a.Collect(i) && (i<3||a.Cross(i)) && a.Deliver(i) && a.Berth(i,100),"prior "+i);
        Require(a.Lift && a.Begin(4) && a.Cross(5) && a.Collect(5),"unlocked shaft");
        var flight=new Sortie(Hull.All[4],Activity.Campaign,a);
        flight.P.Pos=Level.Sill+Z*12;flight.P.Rotation=Face(-Z);
        flight.Step(key);
        Require(flight.Run.UsedLift && flight.Run.Alert && flight.P.Pos.Z<Level.Sill.Z-7 && flight.Suspend(),"jump crosses detector");
        var saved=new Continuity(path);
        var resumed=new Sortie(Hull.All[4],Activity.Campaign,saved);
        Require(!saved.Fault && resumed.Run.Alert && resumed.Run.UsedLift && resumed.Run.Ticks==1 &&
            resumed.Cooldown==flight.Cooldown && resumed.ActiveLeft==0 && resumed.Hold==flight.Hold && resumed.Hold==2,"campaign resume");
        File.Delete(path);File.Delete(path+".bak");Directory.Delete(dir);
        Console.WriteLine("HAUL campaign detector sweep and cooldown restored");

        // Last released format, four paid deliveries and an Aether carrying two units.
        const string old="DEATHSEND/2/2\n416013,2,132,8000,4,0,1,548762,4,4,0,2,2,4,5,0,0,1,100,130,80,75,95,165,35,6,0,0,11000,4\n1A76AAF6";
        Directory.CreateDirectory(dir);
        File.WriteAllText(path,old);
        var legacy=new Continuity(path);
        Require(!legacy.Fault && legacy.Lift && legacy.Completed==4 && legacy.Cargo==2 &&
            legacy.BestRift==11000 && legacy.SystemWait==0 && !legacy.Run.Alert,"load 0.8 save");
        var last=new Sortie(Hull.All[4],Activity.Campaign,legacy);
        last.SetBypass(true);
        Require(last.Suspend() && File.ReadAllText(path+".pre09")==old,"0.8 rollback");
        Fly(last);
        var docked=new Continuity(path);
        Require(!docked.Fault && last.State==Phase.Won && !docked.Active && docked.Completed==5 &&
            docked.Bugs>132 && !docked.Deliver(5) && File.ReadAllText(path+".pre09")==old,"complete after upgrade");
        File.Delete(path);File.Delete(path+".bak");File.Delete(path+".pre09");Directory.Delete(dir);
        Console.WriteLine("HAUL v2/2 to v3/2, rollback file, fifth trip, no double pay");
    }
}
