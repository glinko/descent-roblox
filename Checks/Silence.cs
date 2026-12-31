using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckQuietRecord()
    {
        foreach(bool prior in new[]{false,true})
        {
            string dir=Path.Combine(Path.GetTempPath(),"Silence-"+Guid.NewGuid().ToString("N"));
            string f=Path.Combine(dir,"nexus.ds");
            var p=new Continuity(f,416013);
            if(prior)
            {
                Require(p.Qualify(Activity.Deathmatch,3000) && p.Begin(0),"active run");
                Require(p.LogWell(2) && p.OpenChoir(0) && p.OpenChoir(1) && p.QuietHeart(),"migrating an Iris pilot");
            }
            var original=File.ReadAllBytes(f);
            var code=p.Code;
            var g=new Sortie(Hull.All[0],Activity.Silence,p);
            g.P.Pos=Level.Lookout;
            g.Step(default);
            Require(!g.AtGlass && !p.HasParcel,"no accidental jump without first scan");
            Directory.CreateDirectory(f+".next");
            g.Step(new Command{Repair=true});
            Require(g.AtGlass && g.QuietWriteFailed && p.QuietRecord==0 && !g.Ended,"glass write rolled back");
            Directory.Delete(f+".next");
            g.Step(new Command{Repair=true});
            p=new Continuity(f);
            Require(!p.Fault && p.QuietRecord==1 && p.Code==code && p.Active==prior && p.IrisCleared==prior,"glass checkpoint");
            g=new Sortie(Hull.All[0],Activity.Silence,p);
            Require(g.Watch==null && g.AtGlass && !g.ParcelReady && !g.CanSelectShaft,"resume in observation room");
            g.P.Pos=Level.Lookout;g.P.Rotation=Rot(Y,180);
            for(int i=0;i<500;i++)g.Step(default);
            Require(!g.BreakingAway && !g.AtRest,"no release while facing away");
            g.P.Rotation=Quaternion.Identity;
            for(int i=0;i<400;i++)g.Step(default);
            g.Step(new Command{Roll=1});
            g.P.Pos=Level.Lookout-X*16;g.Step(default);
            Require(g.Coupled==0 && !g.BreakingAway,"interrupt synchronization");
            g.P.Pos=Level.Lookout;g.P.Angular=Vector3.Zero;
            for(int i=0;i<900;i++)g.Step(default);
            Require(g.ParcelReady && !g.Ended && !p.HasParcel && !g.CopyVisible,"parcel needs explicit pickup");
            g.P.Pos=Level.CasePoint;
            Directory.CreateDirectory(f+".next");
            g.Step(new Command{Repair=true});
            Require(g.QuietWriteFailed && p.QuietRecord==1 && !g.Ended,"parcel write rolled back");
            Directory.Delete(f+".next");
            g.Step(new Command{Repair=true});
            p=new Continuity(f);
            Require(g.State==Phase.Won && !p.Fault && p.HasParcel && p.Code==code && p.Active==prior &&
                p.IrisCleared==prior && p.BoreMask==(prior?4:0) && File.ReadAllBytes(f+".pre15").AsSpan().SequenceEqual(original),"v9 preserves older records");
            g=new Sortie(Hull.All[1],Activity.Silence,p);
            Require(!g.AtGlass && g.Watch!=null && p.HasParcel,"replay from entrance");
            var pilot=g.P;
            pilot.Armor=0;g.Step(default);
            Require(g.State==Phase.Lost && p.HasParcel,"replay preserves parcel");
            Directory.Delete(dir,true);
        }
    }
    static void CheckSound()
    {
        var g=new Sortie(Hull.All[0],Activity.Silence,new Continuity(null,416013));
        g.P.Pos=Vector3.Zero;g.Step(new Command{Repair=true});
        Require(g.InSound(Vector3.Zero) && !g.InSound(Z*10) && !g.Tracking,"ping travels");
        for(int i=0;i<121;i++)g.Step(new Command{Repair=true});
        Require(g.Pulses==1 && g.InSound(Z*96) && !g.Tracking,"ping cooldown and arrival");
        g.P.Pos=-Y*78;
        for(int i=0;i<105;i++)g.Step(default);
        Require(g.Tracking && g.LastSound==Vector3.Zero && g.WatchShots==0,"source held in space");
        for(int i=0;i<400;i++)g.Step(default);
        Require(!g.InSound(g.Buoy) && !g.InSound(Z*222) && !g.ShowCourse && g.WatchShots==0 && g.Watch.Pos.Z<40,"decoy and fade");
        var r=new Sortie(Hull.All[0],Activity.Silence,g.Profile);
        r.P.Pos=Vector3.Zero;r.Step(new Command{Activate=true});
        Require(r.Tracking && r.EchoCount==1 && r.Pulses==0,"Striker active radar is audible");
        var d=new Sortie(Hull.All[3],Activity.Silence,g.Profile);
        d.P.Pos=80*Z;d.Step(new Command{Activate=true});
        Require(d.Misled && d.WatchCharging,"Venom false signature");
        var ray=d.WatchRay;
        d.P.Pos+=X*5;d.Step(default);
        Require(ray==d.WatchRay,"watcher locks its aim");
    }
    static void CheckSilence()
    {
        CheckQuietRecord();
        CheckSound();
        var map=new Level(Region.Silence);
        map.Route(Level.QuietDock);
        foreach(var mesh in Geometry.Build(map))Require(mesh.Vertices.Count<65536 && mesh.Indices.Count>0,"Silence batches");
        Require(map.Cells.Count==map.Reachable && map.Trace(Level.QuietDock,Level.Lookout)==640,"connected gallery");
        Require(!map.Visible(Level.Lookout,Sortie.FarGate) && !map.IsClear(Level.CasePoint+Z*9,2.98f),"solid glass");
        foreach(var hull in Hull.All)
        foreach(bool under in new[]{false,true})
        {
            var s=new Session(null,416013);
            s.Index=Array.IndexOf(Hull.All,hull);
            void Send(Frame f)=>s.Update(f,1280,720);
            Send(new Frame{Silence=true});Send(new Frame{Chart=true});
            if(under)Send(new Frame{Tab=true});
            Require(s.Game.Below==under && s.Chart.Meters==(under?1040:640),"preflight chart");
            Send(new Frame{Chart=true});Send(new Frame{Action=true});
            var g=s.Game;
            bool heard=false,copy=false,passed=false;
            var poses=new Sortie.Reflection[Sortie.EchoDelay];
            int played=0;
            while(!g.Ended && g.Ticks<6600)
            {
                if(g.Ticks==100 || g.Ticks-g.GlassTick==401 && g.AtGlass)
                {
                    int tick=g.Ticks;
                    Send(new Frame{Chart=true});Send(new Frame{Dt=.1f});
                    Require(s.Chart.Meters==0 && g.Ticks==tick,"chart pauses simulation");
                    Send(new Frame{Chart=true});
                }
                Send(Verification.SteerQuiet(g));
                heard|=g.Tracking;
                passed|=g.P.Pos.Y< -90 && g.P.Pos.X>80;
                if(g.CopyVisible && !g.BreakingAway)
                {
                    var old=poses[played%poses.Length];
                    Require(g.ReflectionPose.Pos==old.Pos && g.ReflectionPose.Attitude==old.Attitude,"precise echo");
                    copy=true;
                }
                poses[played++%poses.Length]=new Sortie.Reflection(g.P);
                if(g.Ticks%12==0)Require(g.Map.IsClear(g.P.Pos,2.97f),"gallery clearance");
            }
            Console.WriteLine($"SILENCE {hull.Key} under={under} {g.State} {g.Time:F2}s kills={g.Kills} shots={g.WatchShots} armor={g.P.Armor} ping={g.Pulses} heard={heard} shaft={passed} {g.P.Pos} hint={g.Hint} copy={copy}");
            Require(g.State==Phase.Won && s.Profile.HasParcel && g.Kills==(under?0:1) && passed==under && heard && copy && (!under || g.WatchShots==0),"Silence complete");
        }
    }
}
