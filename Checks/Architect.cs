using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static Session VerifyChapter(int ship,int index)
    {
        var s=StoryStart(ship,index);
        var probe=new Verification(s,_=>{},Console.WriteLine);
        var draw=new DrawCheck();
        probe.PreviewChapter(index);
        while(!probe.FinishedChapter(index))
        {
            probe.Tick(1280,720);
            if(!s.InFlight)continue;
            Require(s.Game.Map.IsClear(s.Game.P.Pos,2.85f),"chapter clearance "+index);
            Stage.Draw(s,draw);Interface.Draw(s,draw);
        }
        Require(s.Profile.Chapters==index+1,"story not saved");
        return s;
    }
    static void CheckArchitect()
    {
        var s=StoryStart(0,3);
        var g=new Sortie(s.Hull,Activity.Architect,s.Profile);
        Require(g.Map.Trace(Level.Origin,Level.MatrixSeat)<0 && g.Insulated(g.Targets[0]),"sealed die");
        g.Manipulator(0,out var a,out var b,out var c);g.P.Pos=b;
        g.Step(default);Require(g.MachineHits==1 && g.P.Shield<35,"arm contact");
        for(int phase=1;phase<=2;phase++)
        {
            Require(s.Profile.SaveChapter(g.Kind,phase),"phase checkpoint");
            g=new Sortie(s.Hull,g.Kind,s.Profile);
            Require(g.Map.Revision==phase && g.Map.Trace(Level.Origin,Level.Bearings[0])>340,"retract arms");
            Require((g.Map.Trace(Level.Origin,Level.MatrixSeat)>810)==(phase==2),"main shaft");
            foreach(var m in Geometry.Build(g.Map))Require(m.Vertices.Count<65536,"maker budget");
        }
        foreach(var t in g.Targets)t.Hp=0;
        g.Step(default);Require(g.Collapsing,"collapse");
        for(int i=0;i<=48*120;i++)g.Step(default);
        Require(g.State==Phase.Lost && s.Profile.ChapterPoint==2,"collapse timeout");
        for(int ship=0;ship<6;ship++)VerifyChapter(ship,3);
    }
}
