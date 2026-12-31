using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckShift()
    {
        int wins=0,drills=0,slow=0,fast=0;
        for(int variant=0;variant<4;variant++)
        {
            var room=Level.Evacuation(variant,false);
            Require(room.CanEvacuate(Level.Bore) && !room.IsClear(Level.Fracture,Pilot.Radius) &&
                !room.Visible(Level.Spindle,Level.Bore),"collapsed bore");
            foreach(var line in room.Tunnels)Require(room.Visible(line.A,line.B),"map through fallen stone");
            var v=Y*60;var pos=Level.Bore;
            for(int j=0;j<160;j++)room.Move(ref pos,ref v,3,Sortie.StepSeconds);
            Require(pos.Y<-92.9f && v.Y<.001f,"solid wall");
            room.Cells.Remove(Cell.At(Sortie.EastVent));
            Require(!room.CanEvacuate(Level.Bore),"cannot start with a broken gallery");
            foreach(var hull in Hull.All)
            {
                var a=new Continuity(null,416013+variant);
                foreach(bool recorder in new[]{false,true})
                {
                    var g=new Sortie(hull,Activity.Shift,a);
                    Require(!g.Rupture && g.Map.Visible(Level.Spindle,Level.Bore),"open approach");
                    for(int j=0;j<3600 && !g.Rupture;j++)
                        g.Step(new Command{Move=Limit((g.Hint-g.P.Pos)/13,1)});
                    Require(g.Rupture && Math.Abs(g.Remaining-Sortie.EscapeSeconds)<.001f,$"collapse trigger {g.Rupture} {g.Remaining} {g.P.Pos} {g.Toast}");
                    if(recorder)g.ToggleRoute();
                    Fly(g);
                    Require(g.State==Phase.Won && g.Carrying==recorder && a.RecorderSaved==recorder &&
                        a.ShiftCleared && g.CalderaPassed!=recorder && !a.Unlocked,
                        $"route {hull.Key} {variant} {recorder}: {g.State} {g.P.Pos} {g.Hint} record={g.Carrying}");
                    int ticks=(int)MathF.Round(g.QuakeAge*120);
                    if(recorder)slow=Math.Max(slow,ticks);else fast=Math.Max(fast,ticks);
                    wins++;
                }
                var trial=new Sortie(hull,Activity.Evacuation,a);
                Fly(trial);
                Require(trial.State==Phase.Won && trial.Gate==11 && a.BestEvacuation==trial.Ticks &&
                    !a.Unlocked && a.BestRace==0 && !trial.SystemsEnabled,"drill independent");
                drills++;
            }
        }
        Console.WriteLine($"SHIFT {wins}/48 escapes, {drills}/24 timed courses, slowest caldera={fast/120f:F2}s recorder={slow/120f:F2}s");
        var session=new Session(null,416013);
        void Send(Frame frame)=>session.Update(frame,1280,720);
        Send(new Frame{Shift=true});Send(new Frame{Location=true});
        Require(session.Choice==Activity.Shift,"sprint is locked");
        Send(new Frame{Action=true});
        var run=session.Game;
        run.P.Pos=Level.Bore;run.Step(default);
        Send(new Frame{Chart=true});Send(new Frame{Tab=true,Dt=.1f});
        Require(run.Salvage && Math.Abs(run.Remaining-Sortie.EscapeSeconds)<.001f && session.Mode==ScreenMode.Map,"pause to plan");
        Send(new Frame{Chart=true});
        run.P.Pos=Level.Lens;run.Step(default);
        Require(run.Carrying && !session.Profile.RecorderSaved,"no credit before exit");
        while(!run.Ended && run.Ticks<8000)run.Step(default);
        Require(run.TimedOut && !session.Profile.ShiftCleared && !session.Profile.RecorderSaved,"recorder lost at timeout");
        var test=new Sortie(Hull.All[0],Activity.Shift,null);
        test.P.Pos=Level.Bore;test.Step(default);
        test.P.Pos=Sortie.EastVent;
        for(int i=0;i<480;i++)test.Step(default);
        Require(test.VentHits==1 && test.P.Shield==15 && test.P.Armor==100,"one vent, one impact");
        // The long arm, blink and hull plates must respect the same walls and vent clock.
        Sortie Start(int hull)
        {
            var s=new Sortie(Hull.All[hull],Activity.Shift,null);
            s.P.Pos=Level.Bore;s.Step(default);
            return s;
        }
        var activate=new Command{Activate=true};
        var reach=Start(1);
        reach.P.Pos=Level.Lens-Z*23;
        reach.Step(default);
        Require(!reach.Carrying,"no remote pickup without claws");
        reach.Step(activate);
        Require(reach.Carrying && !reach.CanDivert,"visible recorder in claw range");
        var blink=Start(4);
        blink.P.Pos=Level.Lens-Z*13;
        blink.P.Rotation=Face(Z);
        blink.Step(activate);
        Require(blink.Carrying && Distance(blink.P.Pos,Level.Lens)>7,"recorder swept during jump");
        var block=Start(4);
        block.P.Pos=Level.Bore+Y*20;
        block.P.Rotation=Face(Y);
        block.Step(activate);
        Require(block.P.Pos.Y<-92.9f && block.Map.IsClear(block.P.Pos,Pilot.Radius),"cannot jump through cave-in");
        var plates=Start(5);
        plates.P.Pos=Sortie.EastVent;
        plates.Step(activate);
        for(int i=1;i<480;i++)plates.Step(default);
        Require(plates.VentHits==1 && plates.P.Shield==30,"plates absorb 15 points");
        var late=Start(0);
        while(late.Remaining>Sortie.StepSeconds+.0001f)late.Step(default);
        late.P.Pos=Level.Origin;late.Step(default);
        Require(late.TimedOut,"shutter already closed on deadline");
        var dir=Path.Combine(Path.GetTempPath(),"ds-fault-"+Guid.NewGuid().ToString("N"));
        var path=Path.Combine(dir,"nexus.ds");
        var p=new Continuity(path,416013);
        string old=File.ReadAllText(path);
        Require(p.EscapeFault(false) && new Continuity(path).ShiftCleared && File.ReadAllText(path+".pre11")==old,"profile v3");
        Require(p.EscapeFault(true) && p.RecordEvacuation(4100) && p.RecordEvacuation(4200),"best preserved");
        p=new Continuity(path);
        Require(p.BestEvacuation==4100 && p.RecorderSaved && !p.Fault,"saved course");
        Require(p.Qualify(Activity.Racing,7000),"qualify");
        for(int i=1;i<=3;i++)
            Require(p.Begin(0) && (i<3||p.Cross(i)) && p.Collect(i) && (i<3||p.Cross(i)) && p.Deliver(i) && p.Berth(i,100),"prior "+i);
        var escort=new Sortie(Hull.All[2],Activity.Escort,p);
        escort.Step(new Command{Order=WingOrder.Follow});
        Require(escort.Suspend() && p.Begin(0) && p.Cross(4) && p.Collect(4),"parallel missions");
        p=new Continuity(path);
        Require(!p.Fault && p.Escort.Active && p.Escort.Model==2 && p.RecorderSaved && p.BestEvacuation==4100 &&
            p.Cargo>0 && p.Away && p.Completed==3,"progress isolation");
        Require(p.ClosePair(false) && new Continuity(path).BestEvacuation==4100,"drop escort extension");
        foreach(string ext in new[]{"",".bak",".pre11"})File.Delete(path+ext);
        // Upgrade an existing 0.10 profile without changing its parked courier.
        p=new Continuity(path,416013);
        Require(p.Qualify(Activity.Racing,7000),"legacy qualification");
        for(int i=1;i<=3;i++)
            Require(p.Begin(0) && (i<3||p.Cross(i)) && p.Collect(i) && (i<3||p.Cross(i)) && p.Deliver(i) && p.Berth(i,100),"legacy cargo "+i);
        escort=new Sortie(Hull.All[1],Activity.Escort,p);
        escort.Step(new Command{Order=WingOrder.Follow});
        Require(escort.Suspend(),"park 0.10 courier");
        old=File.ReadAllText(path);
        Require(old.StartsWith("DEATHSEND/4/2"),"pre-shift profile format");
        p=new Continuity(path);
        Directory.CreateDirectory(path+".next");
        Require(!p.EscapeFault(true) && !p.ShiftCleared && !p.RecorderSaved && p.Escort.Active &&
            File.ReadAllText(path)==old,"recorder write failure rolls back");
        Directory.Delete(path+".next");
        Require(p.EscapeFault(true) && File.ReadAllText(path+".pre11")==old,"0.10 backup on successful retry");
        p=new Continuity(path);
        Require(p.RecorderSaved && p.Escort.Active && p.Escort.Model==1 && !p.Fault,"v4 to v5 with escort");
        foreach(string ext in new[]{"",".bak",".pre10",".pre11"})File.Delete(path+ext);
        Directory.Delete(dir);
        Console.WriteLine("SHIFT claws, blink, plates, deadline, v4 migration and write retry verified");
        Console.WriteLine("SHIFT verified sealed collision, map pause, timeout, vent damage, campaign and escort isolation");
    }
}
