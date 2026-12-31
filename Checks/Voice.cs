using System;
using System.IO;
using System.Numerics;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static void CheckSecondVoice()
    {
        var session=new Session(null,432175);
        var p=session.Profile;
        Require(p.SaveQuiet(2) && !p.CanFly(Activity.SecondVoice),"voice gate");
        Require(p.SaveChapter(Activity.ReturnFlight,0,true),"voice start");
        for(int i=0;i<6;i++)
        {
            var s=new Session(null,432175){Index=i};
            s.Profile.SaveQuiet(2);s.Profile.SaveChapter(Activity.ReturnFlight,0,true);
            var probe=new Verification(s,_=>{},Console.WriteLine);probe.PreviewVoice();
            var render=new DrawCheck();
            while(!probe.VoiceFinished)
            {
                probe.Tick(1280,720);
                Stage.Draw(s,render);Interface.Draw(s,render);
                if(!s.InFlight)continue;
                var g=s.Game;
                Require(g.LoanWing && g.Partner && g.Map.IsClear(g.Friend,1.77f),"temporary wing hits wall");
            }
            Require(s.Profile.Chapters==2 && s.Profile.Child==0 && s.Profile.Atlas.XP==0,"loan wing leaves no child or experience");
        }
        var flight=new Sortie(Hull.All[0],Activity.SecondVoice,p);
        flight.P.Pos=Level.DuetKey;flight.Step(new Command{Repair=true});
        Require(flight.StoryPoint==0,"no bypass");
        p.SaveChapter(Activity.SecondVoice,1);flight=new Sortie(Hull.All[0],Activity.SecondVoice,p);
        flight.P.Pos=Level.DuetKey;
        flight.Step(new Command{Repair=true});
        Require(flight.StoryPoint==1 && !flight.PoweredByWing,"key requires a second ship");
        flight.Step(new Command{Order=WingOrder.Wait});
        Require(flight.StationKeeping,"hold");
        flight.Step(new Command{Order=WingOrder.Follow});
        Require(!flight.StationKeeping && flight.Formation==WingOrder.Follow,"follow");
        var target=flight.Targets[0];
        flight.P.Rotation=Face(target.Pos-flight.P.Pos);
        flight.Step(default);flight.Step(new Command{Order=WingOrder.Attack});
        Require(flight.WingLock==target,"attack selects locked target");
        target.Hp=0;flight.Step(default);
        Require(flight.WingLock==null && flight.Formation==WingOrder.Follow,"clear destroyed target");
        for(int n=1;n<=5;n++)
        {
            Require(p.SaveChapter(Activity.SecondVoice,n),"snapshot");
            var g=new Sortie(Hull.All[0],Activity.SecondVoice,p);
            Require(g.Map.IsClear(g.P.Pos,3) && g.Map.Trace(g.P.Pos,g.Goal)>=0,"reconnect");
            Require(p.SaveChapter(Activity.ReturnFlight,2) && p.ChapterPoint==n,"older replay cannot roll back");
        }
        Console.WriteLine("PASS Voice: lock, rescue, six orders, 6 loan flights, replay protection");
    }
}
