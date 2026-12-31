using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static void CheckAtlasLayouts()
    {
        var plant=new System.Collections.Generic.List<Geometry>();
        var sector=new Sortie(Hull.All[0],Activity.Explore,new Continuity(null,190018));
        Geometry.Utilities(sector.Map,plant);
        bool acrossDoor=false;
        foreach(var section in plant)foreach(var v in section.Vertices)
        {
            var offset=v-Level.DryDock;
            if(offset.X>46 && offset.X<51 && Math.Abs(offset.Y)<10 && Math.Abs(offset.Z)<10)acrossDoor=true;
        }
        Require(plant.Count>0 && !acrossDoor,"dry dock portal approach obstructed by utilities");
        int cases=0,paths=0;
        foreach(var line in new[]{GridPower.Off,GridPower.Main,GridPower.Dock})
        for(int seed=0;seed<8;seed++)
        for(int world=0;world<3;world++)
        {
            for(int bits=0;bits<8;bits++)
            {
                var source=new Continuity(null,190000+seed);
                if(line!=GridPower.Off)source.RoutePower(line);
                for(int j=0;j<3;j++)if((bits&(1<<j))!=0)source.Atlas.Collect(3*world+j);
                var g=new Sortie(Hull.All[seed%6],Activity.Explore,source,false,(Region)world);
                foreach(var a in g.Map.Secrets)
                {
                    Require(g.Map.Trace(g.HomeDock,a.Cache)>0,"unreachable "+a.Key+" "+seed+" "+bits);
                    Require(a.Open==((bits&(1<<(a.Key%3)))!=0),"record mismatch");
                    Require(g.Map.Trace(a.Cache,a.Exit)>0,"isolated "+a.Key);
                    if(a.Open)
                    {
                        // Closing the original entrance must leave an independent route to the far junction.
                        var plug=Cell.At(a.Mouth);
                        Require(g.Map.Cells.Remove(plug),"no mouth");
                        Require(g.Map.Trace(a.Cache,a.Exit)>0,"no bypass "+a.Key+" "+seed+" "+line+" "+bits);
                        g.Map.Cells.Add(plug);g.Map.Route(g.HomeDock);
                        paths++;
                    }
                }
                foreach(var gate in g.Portals)Require(g.P.Pos==gate.At || g.Map.Trace(g.P.Pos,gate.At)>0,"no path to portal");
                Require(g.Map.Reachable==g.Map.Cells.Count-(world==0?1:0),"disconnected");
                cases++;
            }
        }
        Console.WriteLine("PASS layouts "+cases+" independent routes "+paths);
        var profile=new Continuity(null,110020);var log=profile.Atlas;
        for(int i=0;i<9;i++)log.Collect(i);
        for(int i=0;i<6;i++)
        {
            var hull=Hull.All[i];
            Sortie Start(Tool first, Tool second)
            {
                log.Fit(i,0,first);log.Fit(i,1,second);
                var g=new Sortie(hull,Activity.Explore,profile);
                g.P.Armor=1;
                g.Step(new Command{SlotA=true,SlotB=true});return g;
            }
            var a=Start(Tool.Echo,Tool.Veil);
            Require(a.EchoReach==260 && a.Working(Tool.Veil)==1200,"veil II");
            for(int n=0;n<1200;n++)a.Step(default);
            Require(!a.Hidden && !a.Scanning && a.WaitKit(1)==1440,"veil duration");
            var b=Start(Tool.Ward,Tool.Jump);
            Require(b.FieldHP==95 && Math.Abs(b.P.Pos.Z-Level.Dock.Z-42)<.02,"jump/ward II");
            for(int n=0;n<1200;n++)b.Step(default);
            Require(b.FieldHP==0 && b.WaitKit(1)==360,"ward expiry");
            var c=Start(Tool.Menders,Tool.Snare);
            Require(c.TrapRange==33 && c.Snaring,"snare II");
            for(int n=0;n<1201;n++)c.Step(default);
            Require(!c.Snaring && !c.Healing && c.P.Armor==51,"repair +50");
        }
        for(int i=1;i<=3;i++)foreach(bool hot in new[]{true,false})
        {
            var mesh=Stage.Relic(i,hot);
            Require(mesh.Indices.Count>0 && mesh.Vertices.Count<65535,"relic");
            foreach(var n in mesh.Normals)Require(n.LengthSquared()>.98f,"degenerate relic "+i);
        }
        var s=new Session(null,190001);
        int choices=0;
        for(int i=0;i<Session.Sites.Length;i++)
        for(int j=0;j<Session.Sites[i].Missions.Length;j++)
        {
            s.OpenConsole(false);s.SiteId=i;s.JobId=j;
            var pick=s.Proposed;var locked=!s.Available(pick);s.SetCourse();
            if(locked)Require(s.ConsoleOpen,"unearned mission");
            else
            {
                Require(!s.ConsoleOpen && s.Choice==pick,"course mismatch");
                s.Launch();Require(s.Game.Kind==pick,"launch mismatch");
                if(pick==Activity.Explore)Require((int)s.Game.Map.World==i,"explore region");
                if(pick==Activity.Racing)Require(s.Game.Map.World==(i==2?Region.Rift:Region.Circuit),"race");
                s.Dock();
            }
            choices++;
        }
        Console.WriteLine("PASS upgraded kits 6/6 hulls and ships 3 and route choices "+choices);
    }
}
