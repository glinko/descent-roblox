using System;
using System.IO;
using System.Linq;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckLocations()
    {
        foreach(var id in new[]{Region.Sector,Region.Nexus,Region.Hollow,Region.Rift})
        {
            int min=int.MaxValue,max=0;
            for(int seed=0;seed<8;seed++)
            {
                var m=new Level(id,seed);
                var pos=id==Region.Sector?Level.Dock:Level.Origin;
                m.Route(pos);
                Require(m.Reachable==m.Cells.Count-(id==Region.Sector?1:0),$"{id} disconnected #{seed}");
                if(id==Region.Hollow)
                {
                    var cut=new Level(id,seed,true);
                    Require(!m.Lift && cut.Lift && cut.Trace(pos,Level.Mine)<m.Trace(pos,Level.Mine) && m.Trace(pos,Level.Lens)>0,"lift changes trip");
                    Require(!m.Visible(Level.At(0,5,-3),Level.Mine) && cut.Visible(Level.At(0,5,-3),Level.Mine),"solid plug and open shaft");
                }
                if(seed==1)foreach(var g in Geometry.Build(m))Require(g.Vertices.Count>0 && g.Vertices.Count<65536,"batch "+id);
                min=Math.Min(min,m.Cells.Count);max=Math.Max(max,m.Cells.Count);
            }
            Console.WriteLine($"WORLD {id} • {min}–{max} cells");
        }
        var s=new Session(null,416013);
        s.Choose(Activity.Explore);
        foreach(var id in new[]{Region.Sector,Region.Hollow,Region.Nexus})
        {
            s.Launch();var g=s.Game;
            Require(g.Free && g.Map.World==id && g.Targets.Count==0 && s.HasMap,"explore "+id);
            for(int i=0;i<4;i++)
            {
                var pt=g.Goal;
                Require(new FlightChart(g).Meters>=0 && g.Map.IsClear(pt,Pilot.Radius),"sight "+g.Objective);
                g.ToggleRoute();Require(g.Goal!=pt,"waypoint");
            }
            s.Dock();s.Update(new Frame{Location=true},1280,720);
        }
        Require(!s.Profile.Unlocked && !s.Profile.Lift && !s.Profile.Active,"free isolation");
        foreach(var h in Hull.All)
        {
            var p=new Continuity(null,451007);
            var race=new Sortie(h,Activity.Racing,p,false,Region.Rift);
            Fly(race);
            Console.WriteLine($"RIFT {h.Key} {race.Gate} gates {race.Time:F1}s");
            Require(race.Gate==16 && race.State==Phase.Won && p.Unlocked && p.BestRift==race.Ticks && p.BestRace==0,"rift unlock");
        }
        var path=Path.Combine(Path.GetTempPath(),"ds-lift-"+Guid.NewGuid().ToString("N"),"nexus.ds");
        var a=new Continuity(path,416013);
        Require(a.Qualify(Activity.Racing,9000,true) && a.Qualify(Activity.Racing,8100),"two bests");
        for(int i=1;i<=3;i++)
            Require(a.Begin(0) && (i<3||a.Cross(i)) && a.Collect(i) && (i<3||a.Cross(i)) && a.Deliver(i) && a.Berth(i,100),"profile "+i);
        Require(a.Begin(0) && a.Cross(4),"lens mission");
        var survey=new Sortie(Hull.All[0],Activity.Campaign,a);
        survey.P.Pos=Level.Lens;survey.Step(default);
        Require(survey.Secured && survey.Hold==0 && !survey.Map.Lift,"guarded lens");
        var sentry=survey.Targets[0];
        Require(sentry.Guard.Role==GuardRole.Flanker,"mobile prism guard");
        sentry.Pos=Level.Lens+X*42;
        Require(survey.Goal==sentry.Pos,"find a pursuing guard away from the prism");
        sentry.Hp=0;
        Require(survey.Goal==Level.Lens,"guide back to unlocked prism");
        survey.Step(default);
        Require(survey.Hold>0 && a.Cross(4) && a.Deliver(4) && !a.Deliver(4),"lift payout once");
        var b=new Continuity(path);
        var resume=new Sortie(Hull.All[0],Activity.Campaign,b);
        Require(resume.Survey && b.Lift && resume.P.Pos==Level.Foundry && b.BestRift==9000 && b.BestRace==8100,"lift persistence");
        Fly(resume);
        Require(b.Begin(0) && b.Cross(5),"repeat");
        var next=new Sortie(Hull.All[0],Activity.Campaign,b);
        Require(!next.Survey && next.Map.Lift && next.Goal==Level.Mine,"faster route");
        Fly(next);Require(next.State==Phase.Won && b.Completed==5,"ore delivery");
        File.Delete(path);File.Delete(path+".bak");Directory.Delete(Path.GetDirectoryName(path));
        Console.WriteLine("PASS • survey, independent race records, recovery, persistent lift and fifth trip");
    }
}
