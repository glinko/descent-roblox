using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckCooling()
    {
        int count=0,max=0;
        foreach(var ship in Hull.All)
        {
            var pilot=new Continuity(null,416013);
            int normal=0;
            foreach(var line in new[]{GridPower.Main,GridPower.Dock})
            {
                var game=new Sortie(ship,Activity.Cooling,pilot);
                var map=game.Map;
                int meters=map.Trace(Level.DryDock,Level.Leak);
                if(count%2==0)normal=meters;
                if(count<2)
                {
                    foreach(var mesh in Geometry.Build(map))Require(mesh.Vertices.Count<65536 && mesh.Indices.Count>0,"utility batches");
                    foreach(var (c,n) in Station.Fans)
                        Require(map.Cells.Contains(Cell.At(c)) && !map.Cells.Contains(Cell.At(c-n*2)),"fan backing "+c);
                    Console.WriteLine($"COOL line={map.MainOnline} approach={meters}m");
                }
                if(count%2==0)Require(!map.Visible(Level.DryDock,Level.Leak),"main closed");
                else Require(normal>meters && map.Visible(Level.DryDock,Level.Leak),"cold route opens");
                Require(map.Reachable==map.Cells.Count-1 && map.MainOnline==(line==GridPower.Dock),"reachable");
                if(game.Feed!=line)game.ToggleRoute();
                Fly(game);
                Require(game.State==Phase.Won && game.Kills==3 && game.PowerReady && pilot.Power==line && !pilot.Unlocked,
                    $"cool {ship.Key} {line} {game.State} {game.Kills} {game.Time} {game.P.Pos} {game.Hint}");
                max=Math.Max(max,game.Ticks);count++;
                var free=new Sortie(ship,Activity.Explore,pilot);
                Require(free.Map.MainOnline==(line==GridPower.Main) && free.Map.DockOnline==(line==GridPower.Dock),"opened in free flight");
                var duel=new Sortie(ship,Activity.Deathmatch,pilot,true);
                Require(!duel.Map.MainOnline && !duel.Map.DockOnline,"no network changes");
            }
            var melt=new Sortie(ship,Activity.Meltdown,pilot);
            melt.P.Pos=Level.DryDock;
            melt.P.Armor-=25;melt.Step(default);melt.Step(default);
            Require(melt.P.Armor==ship.Armor-5 && melt.DockRepair==20,"one repair in dry dock");
        }
        var a=new Continuity(null,113301);
        var test=new Sortie(Hull.All[0],Activity.Cooling,a);
        test.P.Pos=Level.Leak;test.Step(default);
        test.Targets.Clear();
        test.P.Pos=Sortie.Jet(0);
        for(int i=0;i<290;i++)test.Step(default);
        Require(test.Scalds==1 && test.P.Shield==23 && test.P.Armor==100,"steam hazard");
        test.P.Pos=Level.Pump;
        while(!test.Ended && test.Ticks<11500)test.Step(new Command{Repair=true});
        Require(test.Burnout && !test.PowerReady && test.Ticks==10801 && a.Power==GridPower.Off,"timeout and drones");
        var dir=Path.Combine(Path.GetTempPath(),"ds-grid-"+Guid.NewGuid().ToString("N"));
        var path=Path.Combine(dir,"nexus.ds");
        var p=new Continuity(path,416013);
        var old=File.ReadAllText(path);
        Require(p.RoutePower(GridPower.Dock) && File.ReadAllText(path+".pre12")==old,"v3 intact");
        p=new Continuity(path);
        Require(!p.Fault && p.Power==GridPower.Dock && !p.ShiftCleared && p.Qualify(Activity.Racing,7000),"v6 solo");
        for(int i=1;i<=2;i++)
            Require(p.Begin(0) && p.Collect(i) && p.Deliver(i) && p.Berth(i,70) && p.Integrity(0)==90,"service while berthing");
        Require(p.Bugs==56 && p.Begin(5) && p.Cross(3) && p.Collect(3) && p.Cross(3),"cargo");
        var carried=new Sortie(Hull.All[5],Activity.Campaign,p);
        Require(!carried.FullThrust && carried.Thrust<1,"cargo penalty");
        Require(p.EscapeFault(true) && p.RecordEvacuation(5041) && p.RoutePower(GridPower.Main),"change supply");
        p=new Continuity(path);
        var express=new Sortie(Hull.All[5],Activity.Campaign,p);
        Require(p.Cargo==4 && express.FullThrust && express.Thrust==1 && p.BestEvacuation==5041,"express");
        Fly(express);
        Require(p.Generation==1 && express.DockRepair==0 && express.State==Phase.Won,"express delivery");
        var escort=new Sortie(Hull.All[3],Activity.Escort,p);escort.Step(default);
        Require(escort.Suspend() && p.Begin(0) && p.Cross(4) && p.Collect(4),"park");
        Directory.CreateDirectory(path+".next");
        Require(!p.RoutePower(GridPower.Dock) && p.Power==GridPower.Main && p.Escort.Active && p.RecorderSaved,"failed write rolls back");
        Directory.Delete(path+".next");
        Require(p.RoutePower(GridPower.Dock),"retry");
        p=new Continuity(path);
        Require(!p.Fault && p.Power==GridPower.Dock && p.Cargo>0 && p.Escort.Active && p.BestEvacuation==5041 && p.Away,"parallel");
        foreach(var suffix in new[]{"",".bak",".pre12"})File.Delete(path+suffix);
        // Exercise upgrades from real v4 and v5 snapshots with both jobs suspended.
        foreach(bool rescue in new[]{false,true})
        {
            var saved=new Continuity(path,416013);
            Require(saved.Qualify(Activity.Deathmatch,7000),"legacy unlock");
            for(int i=1;i<=3;i++)
                Require(saved.Begin(0) && (i<3 || saved.Cross(i)) && saved.Collect(i) && (i<3 || saved.Cross(i)) &&
                    saved.Deliver(i) && saved.Berth(i,100),"legacy delivery");
            var previous=new Sortie(Hull.All[2],Activity.Escort,saved);
            previous.Step(new Command{Order=WingOrder.Follow});
            Require(previous.Suspend() && saved.Begin(5) && saved.Cross(4) && saved.Collect(4),"park legacy jobs");
            if(rescue)Require(saved.EscapeFault(true) && saved.RecordEvacuation(3990),"v5 course");
            string snapshot=File.ReadAllText(path);
            Require(snapshot.StartsWith(rescue?"DEATHSEND/5/2":"DEATHSEND/4/2"),"legacy format");
            saved=new Continuity(path);
            var phase=new Sortie(Hull.All[0],Activity.Cooling,saved);
            phase.P.Pos=Level.Leak;phase.Step(default);
            phase.Targets.Clear();phase.Kills=3;
            phase.P.Pos=Level.Pump;
            var activate=new Command{Repair=true};
            for(int i=0;i<Sortie.PrimeTicks-1;i++)phase.Step(activate);
            phase.P.Pos-=X*13;phase.Step(activate);
            Require(!phase.PowerReady && phase.Charge==0 && saved.Power==GridPower.Off,"abort and retry pump");
            phase.P.Pos=Level.Pump;
            for(int i=0;i<Sortie.PrimeTicks;i++)phase.Step(activate);
            Require(phase.PowerReady && !phase.Ended,"no premature confirmation");
            for(int i=0;i<Sortie.CoolingSeconds*120;i++)phase.Step(default);
            phase.P.Pos-=X*15;phase.Step(activate);
            Require(!phase.Ended && !phase.Burnout && saved.Power==GridPower.Off,"wait after reset or leave socket");
            phase.P.Pos=Level.Pump;
            Directory.CreateDirectory(path+".next");
            phase.Step(activate);
            Require(!phase.Ended && saved.Power==GridPower.Off && File.ReadAllText(path)==snapshot,"failed grid write");
            Directory.Delete(path+".next");
            phase.Step(activate);
            saved=new Continuity(path);
            Require(phase.State==Phase.Won && saved.Power==GridPower.Main && saved.Escort.Active && saved.Escort.Model==2 &&
                saved.BestEvacuation==(rescue?3990:0) && saved.RecorderSaved==rescue && saved.Away && saved.Cargo==4 &&
                File.ReadAllText(path+".pre12")==snapshot,"v4 or v5 to v6 with unseen wing");
            foreach(string suffix in new[]{"",".bak",".pre10",".pre11",".pre12"})File.Delete(path+suffix);
        }
        Directory.Delete(dir);
        Console.WriteLine("COOL v4 and v5 migrated with active escort and 4 cargo slots, interruption, late F, retry verified");
        Console.WriteLine($"COOL {count}/12 flights, slowest {max/120f:F2}s, steam, timeout, service, shortcut, cargo and saves passed");
    }
}
