using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void Genesis(Continuity p)
    {
        Require(p.Qualify(Activity.Deathmatch,300),"qualify for Genesis");
        for(int j=1;j<=3;j++)
        {
            Require(p.Begin(0) && (j<3||p.Cross(j)) && p.Collect(j) && (j<3||p.Cross(j)) &&
                p.Deliver(j) && p.Berth(j,100),"reach Genesis "+j);
        }
    }
    static void CheckFrontier()
    {
        var holdSession=new Session(null,401006);
        var streak=holdSession.Profile;streak.Qualify(Activity.Deathmatch,351);
        streak.Atlas.Fit(0,0,Tool.Ward);holdSession.Choose(Activity.Campaign);holdSession.Launch();
        holdSession.Update(new Frame{Controls=new Command{SlotA=true},Dt=.018f},1280,720);
        int spent=holdSession.Game.WaitKit(0);holdSession.Dock();holdSession.Launch();
        Require(spent>0 && holdSession.Game.WaitKit(0)==spent && holdSession.Game.FieldHP==0,"no kit reset on contract reload");
        var dir=Path.Combine(Path.GetTempPath(),"ds-atlas-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string f=Path.Combine(dir,"nexus.ds");
            var p=new Continuity(f,421234);Genesis(p);
            var a=p.Atlas;
            a.Fit(0,0,Tool.Echo);a.Fit(0,1,Tool.Ward);a.Fit(0,1,Tool.Echo);
            Require(a.Slot(0,0)==Tool.Ward && a.Slot(1,1)==Tool.None && a.Slot(0,1)==Tool.Echo,"two per hull, swap duplicates");
            var game=new Sortie(Hull.All[0],Activity.Explore,p);
            game.Step(new Command{SlotA=true,SlotB=true});
            Require(game.Partner && game.Scanning && game.FieldHP==60 && game.Mapped(game.Map.Secrets[0].Cache),"ship kit + Genesis");
            game.Shots.Add(new Projectile{Pos=game.P.Pos,Velocity=X,Damage=75});game.Step(default);
            Require(game.P.Shield==20 && game.FieldHP==0,"absorb 60, let 15 through");
            game.Step(new Command{SlotA=true});Require(game.FieldHP==0,"cooldown");
            a.Fit(0,0,Tool.Jump);a.Fit(0,1,Tool.Menders);
            game=new Sortie(Hull.All[0],Activity.Explore,p);
            game.P.Armor=33;
            game.Step(new Command{SlotA=true,SlotB=true});
            Require(MathF.Abs(game.P.Pos.Z-Level.Dock.Z-28)<.001f,"blink first corridor");
            for(int k=0;k<800;k++)game.Step(default);
            Require(game.P.Armor==63 && !game.Healing,"drones exact heal");
            game=new Sortie(Hull.All[0],Activity.Explore,p);
            game.P.Pos=Level.Dock+Y*27;game.P.Rotation=Face(Y);
            game.Step(new Command{SlotA=true});
            Require(game.WaitKit(0)==0 && game.Map.IsClear(game.P.Pos,Pilot.Radius),"no cost teleport through a wall");
            a.Fit(0,0,Tool.Veil);a.Fit(0,1,Tool.Snare);
            game=new Sortie(Hull.All[0],Activity.Meltdown,p);
            game.P.Pos=-Z*31;
            game.Step(new Command{SlotA=true,SlotB=true});
            for(int k=0;k<120;k++)game.Step(default);
            Require(game.Hidden && game.Gravity(Vector3.Zero)<.3f && game.Shots.Count==0,"stealth + slow zone");
            game.Step(new Command{Fire=true});
            Require(!game.Hidden && game.Gravity(Level.Dock)==1,"firing breaks cloak");
            game=new Sortie(Hull.All[0],Activity.Racing,p);
            game.Step(new Command{SlotA=true,SlotB=true});
            Require(!game.Partner && !game.Hidden && !game.Snaring,"no equipment advantage in races");
            game=new Sortie(Hull.All[0],Activity.Meltdown,p,true);
            Require(!game.Partner && game.Device(0)==Tool.None,"paired exclusion");
            game=new Sortie(Hull.All[0],Activity.Explore,p);
            game.Step(new Command{Order=WingOrder.Wait});
            var wait=game.Friend;
            var vault=game.Map.Secrets[0];
            game.P.Pos=vault.Cache;
            game.Step(new Command{Repair=true});
            Require(game.Map.Revision==1 && vault.Open && a.Upgrade(Tool.Echo),"physical shortcut and schematic");
            game.Step(new Command{Repair=true});
            Require(!game.Ferry && wait==game.Friend,"cannot load at a distance");
            game.Step(new Command{Order=WingOrder.Follow});
            for(int k=0;k<520;k++)game.Step(default);
            Require(Distance(game.Friend,vault.Cache)<17,"reach vault");
            game.Step(new Command{Repair=true});
            Require(game.Ferry && game.Goal==game.HomeDock && a.Delivered==0,"friend cargo on board");
            a.Visit(game.Map.World,Level.Dock);a.Flush();
            var re=new Continuity(f);
            Require(re.Child==p.Child && re.Atlas.Cargo==1 && re.Atlas.Kept(0) && re.Atlas.Saw(Region.Sector,0),"account reload");
            var replay=new Sortie(Hull.All[0],Activity.Explore,re);
            replay.Step(default);
            Require(replay.Ferry && re.Atlas.Delivered==0 && Distance(replay.P.Pos,vault.Cache)<1,"reload does not auto-bank sample");
            game.P.Pos=Level.Hub;
            for(int k=0;k<1000;k++)
            {
                game.Step(default);
                Require(game.Map.IsClear(game.Friend,1.77f),"companion stays inside");
            }
            Require(Distance(game.P.Pos,game.Friend)<15 && game.Ferry,"follow through elbow");
            game.P.Pos=game.HomeDock;
            game.Step(default);Require(a.Delivered==0,"actual arrival required");
            for(int k=0;k<620;k++)game.Step(default);
            Require(!game.CarryingSample && a.Delivered==1 && a.XP>=16,"physical delivery");
            int score=a.XP;
            game=new Sortie(Hull.All[0],Activity.Meltdown,p);
            game.P.Pos=Level.Hub-Z*28;
            for(int k=0;k<720;k++)game.Step(default);
            Require(game.WingStrikes>0 && a.XP>score,"Genesis attacks visible hostiles");
            for(int i=0;i<3;i++)
            {
                game=new Sortie(Hull.All[0],Activity.Explore,p,false,(Region)i);
                foreach(var bay in game.Map.Secrets)
                {
                    Require(game.Map.IsClear(bay.Cache,3) && game.Map.IsClear(bay.Exit,2),"vault and exit are navigable");
                    game.P.Pos=bay.Cache;game.Step(new Command{Repair=!bay.Open});
                    Require(bay.Open && a.Kept(bay.Key),"collect "+bay.Key);
                    game.Map.Route(bay.Exit);
                    Require(game.Map.Reachable==game.Map.Cells.Count-(i==0?1:0),"no disconnected pockets "+bay.Key);
                }
                var revisit=new Sortie(Hull.All[0],Activity.Explore,p,false,(Region)i);
                Require(revisit.Map.Revision==3,"all exits persisted");
                foreach(var geo in Geometry.Build(revisit.Map))Require(geo.Vertices.Count<65536,"mesh budget");
            }
            game=new Sortie(Hull.All[0],Activity.Explore,p);
            foreach(var region in new[]{Region.Nexus,Region.Hollow,Region.Nexus,Region.Sector})
            {
                var gate=Array.Find(game.Portals,t=>t.To==region);game.P.Pos=gate.At;
                game.Step(new Command{Repair=true});
                Require(game.Map.World==region && game.Map.IsClear(game.P.Pos,Pilot.Radius) && game.Partner &&
                    game.Map.Trace(game.P.Pos,game.Goal)>=0 && game.Map.Secrets.Length==3,"portal "+region);
            }
            var locked=new Sortie(Hull.All[0],Activity.Explore,new Continuity(null,115511));
            locked.P.Pos=locked.Portals[0].At;locked.Step(new Command{Repair=true});
            Require(locked.Map.World==Region.Sector,"closed gate");
            a.NextBody();a.Learn(60);a.Flush();
            re=new Continuity(f);
            Require(re.Atlas.Body==1 && re.Atlas.Recovered==511 && re.Atlas.Tier==3 && re.Atlas.Delivered==1,"all rewards persist");
            File.WriteAllText(f+".atlas","invalid");
            Require(new Continuity(f).Atlas.Recovered==511,"recover last good atlas");
            File.WriteAllText(f+".atlas.bak","invalid");
            var lost=new Continuity(f);lost.Atlas.Fit(1,0,Tool.Jump);
            Require(lost.Atlas.WriteError && lost.Child==p.Child && File.ReadAllText(f+".atlas")=="invalid","preserve damaged companion save");
            foreach(var size in new[]{(1280,720),(1024,768),(2560,1080)})
            {
                var s=new Session(null,516001);var route=new Verification(s,_=>{},_=>{});
                route.PreviewAtlas();while(!route.AtlasFinished)route.Tick(size.Item1,size.Item2);
                Require(s.Profile.Atlas.Delivered==1,"Windows expedition route");
            }
            Console.WriteLine("PASS • Frontier / nine vaults, two slots, six devices, Genesis cargo, combat, backup");
        }
        finally{Directory.Delete(dir,true);}
    }
}
