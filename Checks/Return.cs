using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckReturn()
    {
        var s=new Session(null,641774);
        s.Choose(Activity.ReturnFlight);
        Require(s.Choice!=Activity.ReturnFlight,"no duplicate parcel");
        s.Update(new Frame{Stories=true},1280,720);
        s.Update(new Frame{Action=true},1280,720);
        Require(s.Choice==Activity.Silence,"journal guides to missing parcel");
        string dir=Path.Combine(Path.GetTempPath(),"Transit-"+Guid.NewGuid().ToString("N"));
        string file=Path.Combine(dir,"nexus.ds");
        try
        {
            var p=new Continuity(file,641774);
            Require(p.Qualify(Activity.Racing,300) && p.Begin(0) && p.SaveQuiet(2),"special cargo with open ticket");
            byte[] original=File.ReadAllBytes(file);
            var g=new Sortie(Hull.All[0],Activity.ReturnFlight,p);
            Require(g.Map.Trace(Level.Origin,Level.Reader427)>3200,"connected service route");
            var batches=Geometry.Build(g.Map);
            foreach(var batch in batches)Require(batch.Vertices.Count<65536 && batch.Indices.Count>0,"service mesh size");
            foreach(var a in Level.EchoRoute)Require(g.Map.IsClear(a,3),"echo route");
            g.P.Pos=Level.Transfer;
            Directory.CreateDirectory(file+".next");
            g.Step(new Command{Repair=true});
            Require(g.StoryWriteFailed && !p.DeliveredParcel && p.HasParcel && !g.Ended,"delivery rollback");
            Directory.Delete(file+".next");
            g.Step(new Command{Repair=true});
            Require(g.StoryPoint==1 && p.DeliveredParcel && File.ReadAllBytes(file+".pre17").AsSpan().SequenceEqual(original),"chapter checkpoint");
            g.P.Armor=0;g.Step(default);p=new Continuity(file);
            Require(g.State==Phase.Lost && p.Active && p.ChapterPoint==1 && p.Code=="DS-641774","lost run preserves ticket");
            g=new Sortie(Hull.All[0],Activity.ReturnFlight,p);
            Require(g.P.Pos==Level.Transfer && !g.Partner,"resume");
            g.P.Pos=Level.Clutch-Y*47.99f;g.P.Velocity=-80*Y;g.Step(default);
            Require(g.P.Pos.Y>=-48,"locked shaft");
            g.P.Pos=Level.At(0,0,11)-Z*.01f;g.P.Velocity=80*Z;g.Step(default);
            Require(g.P.Pos.Z<220 && g.BounceCount==1 && g.P.Shield<35,"closed iris damages and blocks");
            foreach(var rotor in Sortie.Plant427)
            {
                Require(g.Map.IsClear(rotor.Center,3),"mechanism is in a tunnel");
                if(rotor.Kind==Mechanism.Rotor)Require(!rotor.Danger(Vector3.Zero,0) &&
                    rotor.Danger(Rot(Z,rotor.Angle(0)).Apply(X*6),0),"moving vane");
                else
                {
                    bool pass=false,stop=false;
                    for(int i=0;i<840;i++)if(rotor.Danger(Vector3.Zero,i/120f))stop=true;else pass=true;
                    Require(pass && stop,"permeable timed doors");
                }
            }
            Require(p.SaveChapter(Activity.ReturnFlight,7),"advance to record");
            g=new Sortie(Hull.All[0],Activity.ReturnFlight,new Continuity(file));
            g.P.Pos=Level.Reader427;
            Directory.CreateDirectory(file+".next");
            for(int i=0;i<4800;i++)g.Step(new Command{Repair=true});
            Require(!g.Ended && g.StoryWriteFailed && g.Profile.Chapters==0,"keep archive scene on failed save");
            Directory.Delete(file+".next");
            g.Step(new Command{Repair=true});p=new Continuity(file);
            Require(g.State==Phase.Won && p.Chapters==1 && p.ChapterPoint==0 && p.HasParcel && p.Active && !p.Fault,"finish saved alongside active freight");
            Require(p.SaveChapter(Activity.ReturnFlight,2) && p.ChapterPoint==0 && p.Chapters==1,"replay protected");
        }
        finally { if(Directory.Exists(dir))Directory.Delete(dir,true); }
        for(int ship=0;ship<6;ship++)
        {
            var pilot=new Session(null,641774){Index=ship};
            pilot.Profile.SaveQuiet(2);
            var path=new Verification(pilot,_=>{},Console.WriteLine);
            path.PreviewReturn();
            var draw=new DrawCheck();
            while(!path.ReturnFinished)
            {
                if(ship%2==1 && pilot.Game?.CanSwap==true && pilot.Game.UpperFirst && pilot.InFlight)
                    pilot.Update(new Frame{Tab=true},1280,720);
                path.Tick(1280,720);
                if(pilot.Game?.ReturningHome==true && pilot.InFlight)
                {
                    var g=pilot.Game;
                    Require(g.Map.IsClear(g.P.Pos,2.91f) && g.Map.IsClear(g.DoubleAt,2.8f),"hull or echo collision");
                }
                Stage.Draw(pilot,draw);Interface.Draw(pilot,draw);
            }
            Require(pilot.Profile.Chapters==1 && pilot.Bay,"complete return");
        }
        Console.WriteLine("PASS Return, 6 hulls, both feed orders, v9 migration, v10 rollback and recovery");
    }
}
