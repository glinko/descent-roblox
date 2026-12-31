using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckEscort()
    {
        string dir=Path.Combine(Path.GetTempPath(),"ds-escort-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"nexus.ds");
        var a=new Continuity(path,416013);
        Require(a.Qualify(Activity.Racing,8000),"qualify");
        for(int i=1;i<=3;i++)
            Require(a.Begin(0) && (i<3||a.Cross(i)) && a.Collect(i) && (i<3||a.Cross(i)) && a.Deliver(i) && a.Berth(i,100),"Genesis "+i);
        Require(!a.Lift && a.Child!=0 && a.Begin(2) && a.Cross(4) && a.Collect(4),"separate booked mission");
        var old=File.ReadAllText(path);
        int initial=a.Bugs,child=a.Child,cargo=a.Cargo;
        var follow=new Command{Order=WingOrder.Follow};
        var wait=new Command{Order=WingOrder.Wait};
        Command Fly(Sortie g,WingOrder order=WingOrder.None)=>new Command{Order=order,
            Move=Quaternion.Inverse(g.P.Rotation).Apply(Limit((g.Hint-g.P.Pos)/13,1))};
        void Until(Sortie g,Func<bool> done,string label)
        {
            int stop=g.Ticks+120*100;
            while(!done() && !g.Ended && g.Ticks<stop)g.Step(Fly(g));
            Require(done(),$"Escort {label} {g.Leg}/{g.Order} {g.State} t={g.Ticks} pilot={g.P.Pos} wing={g.Courier} hint={g.Hint}");
        }
        Sortie Resume(Sortie g)
        {
            Require(g.Suspend(),"escrow");
            a=new Continuity(path);
            Require(!a.Fault && a.Escort.Active && a.Child==child && a.Bugs==initial && a.Cargo==cargo && a.Away,"independent resume");
            var back=new Sortie(g.P.Ship,Activity.Escort,a);
            Require(back.Leg==g.Leg && back.HasQuartz==g.HasQuartz && back.Order==g.Order && back.CourierHP==g.CourierHP &&
                Distance(g.Courier,back.Courier)<.002f && Distance(g.P.Pos,back.P.Pos)<.002f &&
                back.Run.Equals(g.Run) && back.Cooldown==g.Cooldown && back.Ticks==g.Ticks,"cargo, order, positions and clock restored");
            return back;
        }
        // A loaded, stationary courier is exposed to both weapons in the lower
        // chamber. A real laser hit should divert the warden and cancel its charge.
        Require(a.StorePair(new EscortSave{Leg=EscortLeg.Return,Order=WingOrder.Wait,Model=0,
            Armor=100,Shield=35,Ammo=6,Integrity=Sortie.CourierMax,PilotPos=Level.Spindle-Z*47,
            CourierPos=Level.Spindle+X*4,Route=new RunRecord{Alert=true}}),"encounter setup");
        var threat=new Sortie(Hull.All[0],Activity.Escort,a);
        var tower=threat.Targets[1];
        UntilCharge();
        void UntilCharge()
        {
            for(int j=0;j<300 && !tower.Guard.Aiming;j++)threat.Step(default);
            Require(tower.Guard.Aiming && tower.Guard.OnCourier,"unguarded transport targeted");
        }
        threat.P.Rotation=Face(tower.Pos-threat.P.Pos);
        threat.Step(new Command{Fire=true});
        Require(!tower.Guard.OnCourier && !tower.Guard.Aiming && tower.Hp==70,"laser diverts warden");
        for(int j=0;j<2400 && !threat.Ended;j++)threat.Step(default);
        Require(threat.CourierHP==0 && threat.State==Phase.Lost && !a.Escort.Active && a.Bugs==initial && a.Child==child &&
            new Continuity(path).Child==child && a.Cargo==cargo,"courier destroyed by patrol, mind and main ticket survive");
        var lost=new Sortie(Hull.All[0],Activity.Escort,a);
        lost.Step(follow);
        lost.Shots.Add(new Projectile{Pos=lost.P.Pos-Z*3.4f,Velocity=Z*48,Damage=500});
        lost.Step(default);
        Require(lost.State==Phase.Lost && lost.P.Armor==0 && !a.Escort.Active && a.Child==child,"pilot death keeps child");
        Console.WriteLine("ESCORT guard chose transport, pilot broke charge, both loss paths retained Genesis");
        var s=new Sortie(Hull.All[0],Activity.Escort,a);
        Until(s,()=>s.AtGate,"scout");
        Require(!s.Practice && s.Holding && s.Separation>200 && s.Leg==EscortLeg.Depart && a.Bugs==initial,"both required for departure");
        s.Step(follow);
        Until(s,()=>s.HasQuartz,"load");
        Require(!a.Lift && s.Sleeping && s.Run.Bypass && s.Leg==EscortLeg.Return,"side pass");
        s.SetBypass(false);
        Until(s,()=>s.Order==WingOrder.Sensor,"stop at detector");
        Require(!s.Run.Alert && Distance(s.Courier,Level.Sill)>15,"transport brakes before alarm");
        s=Resume(s);
        Until(s,()=>s.Run.Alert,"lure");
        s=Resume(s);
        Require(s.Holding && s.Run.UsedLift && s.CourierHP==Sortie.CourierMax,"held under cover");
        s.Step(follow);
        Until(s,()=>s.Leg==EscortLeg.Deliver,"homeward");
        s.Step(wait);
        Until(s,()=>s.AtGate,"no premature credit");
        Require(a.Bugs==initial && !s.Ended && !a.ClosePair(true) && s.Holding && s.Separation>150,"no payment for pilot alone");
        s=Resume(s);
        s.Step(follow);
        // Refuse the final credit once, then let the same two ships retry in place.
        while(s.Separation>27 && s.Ticks<120*160)s.Step(default);
        Require(s.Separation>15 && s.Separation<28 && s.AtGate,"final approach");
        string denied=path+".next";
        Directory.CreateDirectory(denied);
        for(int j=0;j<150;j++)s.Step(default);
        Require(s.PairReady && !s.Ended && a.Bugs==initial && !a.EscortPaid && a.Status.Length>0 &&
            new Continuity(path).Bugs==initial,"disk failure before payment leaves both ledgers intact");
        Directory.Delete(denied);
        Until(s,()=>s.Ended,"deliver");
        a=new Continuity(path);
        Require(s.State==Phase.Won && s.Payout==36 && a.EscortPaid && a.Bugs==initial+36 && !a.ClosePair(true) &&
            a.Completed==3 && a.Cargo==cargo && a.Child==child && !a.Lift && a.Paid==3 && File.ReadAllText(path+".pre10")==old,
            "atomic side reward, backup and campaign isolation");
        int runs=0,holds=0,lowest=Sortie.CourierMax;
        for(int i=0;i<6;i++)
        for(int variant=0;variant<4;variant++)
        foreach(bool direct in new[]{false,true})
        {
            var profile=i==0 && variant==0?a:new Continuity(null,416013+variant);
            var g=new Sortie(Hull.All[i],Activity.Escort,profile);
            Require(g.Practice,"sim or replay");
            g.Step(follow);
            Until(g,()=>g.HasQuartz,"practice pickup "+i);
            if(direct)g.SetBypass(false);
            bool released=false;
            int stop=g.Ticks+120*80;
            while(!g.Ended && g.Ticks<stop)
            {
                WingOrder order=WingOrder.None;
                if(g.Order==WingOrder.Sensor && g.Run.Alert)
                {
                    Require(!released && direct,"repeated sensor hold");
                    order=WingOrder.Follow;released=true;holds++;
                }
                g.Step(Fly(g,order));
                if(g.Ticks%12==0)Require(g.Map.IsClear(g.Courier,Sortie.CourierRadius-.01f),"courier clipped a corner");
            }
            Require(g.State==Phase.Won && g.CourierHP>0 && g.Run.Alert==direct && released==direct &&
                g.Run.UsedLift==direct && g.Payout==0 && !profile.Lift,
                $"escort {i}/{variant}/{direct} {g.Leg} {g.State} {g.Order} {g.Courier} {g.P.Pos}");
            if(!direct)Require(g.CourierHP==Sortie.CourierMax,"safe gallery "+i);
            lowest=Math.Min(lowest,g.CourierHP);runs++;
        }
        Require(new Continuity(path).Bugs==initial+36,"no farming");
        Console.WriteLine($"ESCORT {runs}/48, 6 hulls, 4 layouts, 2 routes, holds={holds}, lowest HP={lowest}, three disk resumes, write retry, credited={s.Payout}, repeated payment blocked");
        File.Delete(path);File.Delete(path+".bak");File.Delete(path+".pre10");Directory.Delete(dir);
    }
}
