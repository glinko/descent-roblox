using System;
using System.Numerics;
using System.IO;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckIrisSave()
    {
        foreach(bool contact in new[]{false,true})
        {
            string dir=Path.Combine(Path.GetTempPath(),"Iris-"+Guid.NewGuid().ToString("N"));
            string f=Path.Combine(dir,"nexus.ds");
            var p=new Continuity(f,416013);
            if(contact)
            {
                Require(p.Qualify(Activity.Deathmatch,3000) && p.Begin(0),"active trip");
                Require(p.LogWell(1)&&p.LogWell(0)&&p.LogWell(2)&&p.DecodeSignal()&&p.LogWell(2),"prior contact");
            }
            var original=File.ReadAllBytes(f);
            var g=new Sortie(Hull.All[0],Activity.Prism,p);
            g.P.Pos=Level.Choirs[1];g.Step(default);
            Require(g.Guardian.Type==Actor.Weaver && !g.CanSwitchChoir,"unmarked branch");
            g.Guardian.Hp=0;
            Directory.CreateDirectory(f+".next");
            g.Step(default);
            Require(g.IrisWriteFailed && p.ChoirMask==0,"checkpoint retry");
            Directory.Delete(f+".next");
            g.Step(new Command{Repair=true});
            Require(!g.IrisWriteFailed && p.ChoirMask==2 && File.ReadAllBytes(f+".pre14").AsSpan().SequenceEqual(original),"preserved original");
            p=new Continuity(f);
            g=new Sortie(Hull.All[0],Activity.Prism,p);
            Require(!p.Fault && g.P.Pos==Level.Choirs[1] && g.Choir==0 && !g.Throne && !g.CanSwitchChoir,"restore choirs");
            Require(p.OpenChoir(0) && !p.OpenChoir(0),"one advance");
            p=new Continuity(f);
            g=new Sortie(Hull.All[0],Activity.Prism,p);
            Require(g.Throne && g.P.Pos==Level.Threshold,"gate persisted");
            g.P.Pos=Level.Sanctum-Z*47;g.Step(default);g.P.Armor=0;g.Step(default);
            Require(g.Ended && !p.IrisCleared && p.ChoirMask==3,"lost boss");
            g=new Sortie(Hull.All[0],Activity.Prism,p);
            g.P.Pos=Level.Sanctum-Z*47;g.Step(default);
            Require(g.Reflectors==3 && g.Regent.Hp==1400,"boss reset");
            g.Regent.Hp=0;
            Directory.CreateDirectory(f+".next");
            for(int i=0;i<287;i++)g.Step(default);
            Require(g.IrisWriteFailed && !g.Ended && !p.IrisCleared,"boss retry");
            Directory.Delete(f+".next");g.Step(new Command{Repair=true});
            p=new Continuity(f);
            Require(!p.Fault && p.IrisCleared && p.ChoirMask==0 && p.Active==contact && p.BoreMask==(contact?4:0) &&
                p.ContactLogged==contact && File.ReadAllBytes(f+".pre14").AsSpan().SequenceEqual(original),"archive integrity");
            var again=new Sortie(Hull.All[4],Activity.Prism,p);
            Require(!again.Throne && again.P.Pos==Level.Aperture,"new flight");
            foreach(string suffix in new[]{"",".bak",".pre13",".pre14"})File.Delete(f+suffix);
            Directory.Delete(dir);
        }
        Console.WriteLine("IRIS disk migration 3/2, 7/2, active trip, survey, retry, loss, replay passed");
    }

    static void CheckAlienAttacks()
    {
        var g=new Sortie(Hull.All[3],Activity.Prism,new Continuity(null));
        g.P.Pos=Level.Choirs[0]-Z*24;g.Step(default);
        g.Step(new Command{Activate=true});
        Require(g.Misled && g.Warning,"decoy on reaper");
        var bearing=g.StrikeAxis;
        g.P.Pos+=X*16;
        for(int i=0;i<g.Windup+107;i++)g.Step(default);
        Require(g.P.Shield==35 && g.StrikeAxis==bearing,"fixed charge can be dodged");
        foreach(int channel in new[]{0,1})
        {
            g=new Sortie(Hull.All[0],Activity.Prism,new Continuity(null));
            g.P.Pos=Level.Choirs[channel]-Z*24;
            for(int i=0;i<186;i++)g.Step(default);
            Require(g.P.Shield==(channel==0?4:22) && g.WaveCount==1,"stationary hit "+channel+" "+g.P.Shield);
        }
        var p=new Continuity(null);
        p.OpenChoir(0);p.OpenChoir(1);
        g=new Sortie(Hull.All[0],Activity.Prism,p);
        g.P.Pos=Level.Sanctum-Z*45;
        for(int i=0;i<105;i++)g.Step(new Command{Fire=true,Activate=i==6});
        Require(g.Regent.Hp==g.Regent.MaxHp && g.Lock!=g.Regent && g.EchoCount==4,"prisms block core and appear on radar");
        g.Shots.Add(new Projectile{Pos=g.Regent.Pos,Lock=g.Regent,Velocity=Z*60});
        g.Step(default);
        Require(g.Regent.Hp==1400,"missile blocked");
        g.P.Pos=g.Regent.Pos-Z*17;
        g.Step(default);
        g.P.Pos=g.Regent.Pos+Z*7;
        g.Step(default);
        Require(g.P.Pos.Z<g.Regent.Pos.Z-15.99f,"movement cannot tunnel through the heart");
        g.P.Pos=Level.Threshold;
        for(int i=0;i<210;i++)g.Step(default);
        Require(g.AttackClock<=0 && g.WaveCount==0,"out of range");
        var s=new Session(null,416013);
        void Send(Frame f)=>s.Update(f,1280,720);
        Send(new Frame{Prism=true});Send(new Frame{Chart=true});Send(new Frame{Tab=true});
        Send(new Frame{Chart=true});Send(new Frame{Action=true});
        Require(s.Game.Choir==1,"map choice applied");
        Send(new Frame{Dim=true,Dt=.1f});
        int time=s.Game.Ticks;
        Send(new Frame{Chart=true});Send(new Frame{Tab=true,Dt=.1f});
        Require(s.DimIris && s.Game.Choir==0 && time==s.Game.Ticks && s.Chart.Meters==680,"static mode and paused chart");
        Console.WriteLine("IRIS both attacks, dodge, decoy, boss shield, range, chart and dim mode passed");
    }
    static void CheckIris()
    {
        CheckIrisSave();CheckAlienAttacks();
        foreach(bool open in new[]{false,true})
        {
            var map=new Level(Region.Iris,17,open);
            map.Route(Level.Aperture);
            Require(map.Reachable==map.Cells.Count && map.IrisOpen==open,"Iris topology");
            Require(map.Trace(Level.Aperture,Level.Crossing)==420,"unbroken lumen");
            foreach(var mesh in Geometry.Build(map))
                Require(mesh.Vertices.Count<65536 && mesh.Indices.Count>0,"Iris batches");
            Require(map.Visible(Level.Crossing,Level.Sanctum)==open,"physical iris valve");
            Console.WriteLine($"IRIS open={open} cells={map.Reachable} lower={map.Trace(Level.Aperture,Level.Choirs[0])} upper={map.Trace(Level.Aperture,Level.Choirs[1])}");
        }
        foreach(var hull in Hull.All)
        foreach(bool reverse in new[]{false,true})
        {
            var s=new Session(null,416013);
            s.Index=Array.IndexOf(Hull.All,hull);
            void Input(Frame f)=>s.Update(f,1280,720);
            Input(new Frame{Prism=true});Input(new Frame{Action=true});
            var g=s.Game;
            if(reverse)Input(new Frame{Tab=true});
            Require(g.Choir==(reverse?1:0),"can choose wing");
            int phases=0;
            while(!g.Ended && g.Ticks<19500)
            {
                Input(Verification.SteerIris(g));
                phases|=1<<g.HeartPhase;
                if(g.Ticks%12==0)Require(g.Map.IsClear(g.P.Pos,2.98f),"Iris hull clearance");
            }
            Console.WriteLine($"IRIS {hull.Key} reverse={reverse} {g.State} {g.Time:F2}s kills={g.Kills} armor={g.P.Armor} waves={g.WaveCount} mask={s.Profile.ChoirMask} phases={phases} {g.P.Pos} target={g.Goal} hp={g.Priority?.Hp} {g.Hint}");
            Require(g.State==Phase.Won && phases==15 && g.Kills==6 && s.Profile.IrisCleared && s.Profile.ChoirMask==0,"Iris complete");
        }
    }
}
