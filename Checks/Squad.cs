using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static Sortie Battle()=>new Sortie(Hull.All[0],Activity.Deathmatch,null);

    static void CheckSquad()
    {
        var s=Battle();
        var lead=s.Targets[0];var wing=s.Targets[2];
        int radio=0,sent=0,hidden=0,seen=0,shot=0;
        s.Audio=c=>{if(c==Cue.Radio)radio++;};
        for(int i=0;i<620 && shot==0;i++)
        {
            s.Step(new Command{Move=Limit((Level.Hub-s.P.Pos)/17,1)});
            var a=wing.Guard;
            if(sent==0 && s.RadioFlash)
            {
                sent=s.Ticks;
                Console.WriteLine($"SQUAD signal {sent} from {s.LastReport.Point}, wing {s.Wing?.Guard.Role} {a.State} via {a.Assigned.Exit} hiding {a.Assigned.Hide}");
                Require(s.Scout==lead && s.Wing==wing && a.Cutting,"wing chosen by course");
                Require(!s.Map.Visible(s.P.Pos,wing.Pos),"radio before visual");
                Require(s.LastReport.Velocity.Z>20 && s.LastReport.Tick==sent,"missing velocity report");
            }
            if(a.State==Posture.Ambush)
            {
                if(hidden==0)hidden=s.Ticks;
                Require(a.Fired==0 && !a.Engaged && s.Map.IsClear(wing.Pos,wing.Radius-.01f),"unsafe ambush");
            }
            if(s.Crossfire && seen==0)
            {
                seen=s.Ticks;
                Require(lead.Guard.Engaged && s.Map.Visible(wing.Pos,s.P.Pos),"no visual pincer");
            }
            if(a.Fired>0)shot=s.Ticks;
        }
        Console.WriteLine($"SQUAD covered {hidden}, ambush {seen}, fire {shot}, calls={radio}, ambushes={s.Ambushes}");
        Require(sent>=30 && hidden>sent && seen>hidden+14 && shot>=seen+62 && radio==1 && s.Ambushes==1,"paired pincer with reaction time");
        CheckFeint();
        CheckOrders();
        CheckChoke();
        CheckCampaignSquad();
        CheckReinforcement();
        CheckPockets();
    }

    static void CheckFeint()
    {
        var a=Battle();var b=Battle();
        var wa=a.Targets[2];var wb=b.Targets[2];
        for(int i=0;i<215;i++){a.Step(default);b.Step(default);}
        Require(a.Wing==wa && wa.Guard.Cutting && b.Wing==wb,$"no alert to fool {a.Calls} {a.Wing?.Guard.Role} {wa.Guard.State} {a.Targets[0].Pos}");
        // After the scout is down, two hidden pilots choose different routes. The
        // receiver must make exactly the same turn, even when the target doubles back.
        a.Targets[0].Hp=b.Targets[0].Hp=0;
        var location=wa.Guard.Assigned.Hide;
        bool held=false,returned=false;
        for(int i=0;i<1200;i++)
        {
            a.Step(new Command{Move=Limit((Level.Dock-X*84-a.P.Pos)/10,1)});
            b.Step(new Command{Move=Limit((Level.Dock-Z*86-b.P.Pos)/10,1)});
            if(i<560)
            {
                Require(!a.Map.Visible(a.P.Pos,wa.Pos) && !b.Map.Visible(b.P.Pos,wb.Pos),"feint lost cover");
                Require(a.Goal!=wa.Pos && b.Goal!=wb.Pos,"chart gave away a hidden ambush");
                Require(wa.Pos==wb.Pos && wa.Guard.State==wb.Guard.State,"unseen course leaked");
            }
            if(wa.Guard.State==Posture.Ambush && Distance(wa.Pos,location)<4)held=true;
            if(wa.Guard.State==Posture.Return)returned=true;
        }
        Require(held && returned && a.Wing==null && wa.Guard.State==Posture.Patrol && wa.Guard.Fired==0 &&
            a.Calls==1 && a.Ambushes==0 && b.Calls==1,"ambush did not expire");
        Console.WriteLine("SQUAD false trail: both hidden turns produced the same ambush, no blind fire, returned");
    }

    static void CheckOrders()
    {
        var solo=GuardRoom(0,out var scout);
        for(int i=0;i<205;i++)solo.Step(default);
        Require(solo.Calls==0 && !solo.RadioFlash,"ghost backup");
        var failed=Battle();
        failed.Targets[0].Hp=0;
        for(int i=0;i<215;i++)failed.Step(default);
        Require(failed.Calls==0,"dead sender");

        var s=Battle();
        s.P.Pos=Level.At(0,0,-3);
        s.Targets[2].Hp=0;
        s.Targets[3].Pos=Level.At(-11,-4,11);
        for(int i=0;i<100;i++)s.Step(default);
        var tower=s.Targets[1];
        Require(s.Wing==tower && tower.Guard.State==Posture.Cover && tower.Pos==tower.Home &&
            tower.Guard.Fired==0 && !tower.Guard.Aiming,"turret response");
        Require(s.Targets[3].Guard.State==Posture.Patrol,"alert crossed radio limit");
        tower.Hp=0;
        Require(s.Wing==null,"dead recipient remained active");
        var reset=Battle();
        for(int i=0;i<215;i++)reset.Step(default);
        Require(reset.Wing!=null,"missing order");
        reset.ResetFlight();
        Require(reset.Wing==null && reset.Scout==null && !reset.RadioFlash && !reset.Crossfire,"radio after reset");
        var last=Battle();
        for(int i=0;i<205;i++)last.Step(default);
        var guard=last.Wing;
        foreach(var t in last.Targets)if(t!=guard)t.Hp=0;
        Require(last.Goal==guard.Guard.Assigned.Exit && last.Goal!=guard.Pos,"last ambusher marked through wall");
        Console.WriteLine("SQUAD dead and isolated guards, turret holds its post, no echo after reset");
    }

    static void CheckChoke()
    {
        // Keep an extra reserve free, even when a second scout sees the same ship.
        var s=Battle();
        var scout=s.Targets[0];var wing=s.Targets[2];
        var end=Level.At(0,0,6);
        s.P.Pos=Level.At(0,-4,6);
        scout.Pos=end-Y*18;
        wing.Pos=end-Z*31;
        s.Targets[1].Pos=end-Z*68;
        s.Targets[3].Pos=end-Z*83;
        int hold=0;
        for(int i=0;i<390;i++)
        {
            s.Step(new Command{Move=Limit((end-s.P.Pos)/15,1)});
            int tasks=0;
            foreach(var t in s.Targets)if(t.Guard.OnDuty)tasks++;
            Require(tasks<=1,"duplicate orders");
            if(wing.Guard.State==Posture.Ambush)hold++;
        }
        Console.WriteLine($"SQUAD shaft exit {wing.Guard.Assigned.Exit}, wait {hold} ticks, attacks {s.Ambushes}, calls {s.Calls}");
        Require(hold>10 && s.Calls==1 && s.Ambushes==1 && wing.Guard.Assigned.Exit==end,"shaft ambush");
    }

    static void CheckCampaignSquad()
    {
        var p=new Continuity(null,416013);
        Require(p.Qualify(Activity.Deathmatch,9000) && p.Begin(0) && p.Collect(1) &&
            p.Deliver(1) && p.Berth(1,100) && p.Begin(0),"campaign setup");
        var s=new Sortie(Hull.All[0],Activity.Campaign,p);
        for(int i=0;i<140;i++)s.Step(new Command{Move=Z});
        Require(s.Calls==1 && s.Targets[0].Guard.Cutting &&
            s.Targets[1].Guard.Role==GuardRole.Warden,"freight turret should call an interceptor");
        s.Targets[1].Hp=0;
        Require(s.Suspend(),"squad snapshot");
        var resume=new Sortie(Hull.All[0],Activity.Campaign,p);
        Require(resume.Targets[0].Alive && !resume.Targets[1].Alive && !resume.RadioFlash &&
            resume.Wing==null && resume.Calls==0,"restored alarm or dead ally");
        Console.WriteLine("SQUAD Nexus freight alarm, no restored order or resurrected turret");
    }

    static void CheckReinforcement()
    {
        var s=Battle();
        s.P.Pos=Level.At(0,0,-2);
        s.Targets[2].Pos=Level.At(4,0,0);
        var ally=s.Targets[2];
        for(int i=0;i<62;i++)s.Step(default);
        Require(s.Wing==ally && ally.Guard.State==Posture.Assist,"late interception should become a search");
        var start=Distance(ally.Pos,s.LastReport.Point);
        for(int i=0;i<60;i++)s.Step(default);
        Require(Distance(ally.Pos,s.LastReport.Point)<start-6 && ally.Guard.Fired==0,"no response to the report");

        s=Battle();
        for(int i=0;i<60;i++)s.Step(new Command{Move=Z});
        s.Targets[0].Hp=0;
        for(int i=0;i<50;i++)s.Step(default);
        Require(s.Calls==0,"report from a destroyed scout");

        var m=new Sortie(Hull.All[0],false);
        for(int i=0;i<180;i++)m.Step(new Command{Move=Z});
        Require(m.Calls==1 && m.RadioFlash,"meltdown signal did not reach a teammate");
        Console.WriteLine("SQUAD missed intercept becomes investigation, early kill cancels call, Meltdown alert");
    }

    static void CheckPockets()
    {
        var planner=new Intercept();
        void Inspect(Level map,Vector3 origin,Vector3 heading,Vector3 exit)
        {
            planner.Predict(map,new Sighting(origin,heading*48,origin,1));
            Require(planner.Count>0,"no ambush at "+origin);
            for(int i=0;i<planner.Count;i++)
            {
                var slot=planner[i];
                Require(slot.Exit==exit && !map.Visible(origin,slot.Hide) && map.ClearLine(slot.Exit,slot.Hide)
                    && map.IsClear(slot.Hide,3.2f),"invalid exit "+slot.Exit+" from "+origin);
            }
        }
        Inspect(new Level(),Level.Dock,Z,Level.Hub-Z*20);
        Inspect(new Level(),Level.At(0,-4,6),Y,Level.At(0,0,6));
        Inspect(new Level(Region.Nexus),Level.Origin,Z,Level.At(0,0,-4));
        Inspect(new Level(Region.Hollow),Level.Origin,Z,Level.At(0,0,-5));
        planner.Predict(new Level(Region.Nexus),new Sighting(Level.Freight,Z*52,Level.Origin,4));
        Require(planner.Count==0,"closed drive");
        Console.WriteLine("SQUAD pocket geometry in Sector, Nexus and Hollow, including shaft and closed door");
    }
}
