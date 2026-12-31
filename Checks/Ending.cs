using System;
using System.IO;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static void CheckEndings()
    {
        var dir=Path.Combine(Path.GetTempPath(),"End-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            foreach(var e in new[]{Ending.Union,Ending.Freedom,Ending.Legacy})
            {
                string path=Path.Combine(dir,e.ToString(),"pilot.cfg");
                var s=new Session(path,744337);
                Require(s.Profile.SaveQuiet(2),"ending setup");
                for(int i=0;i<7;i++)Require(s.Profile.SaveChapter((Activity)((int)Activity.ReturnFlight+i),0,true),"seed ending");
                var v=new Verification(s,_=>{},Console.WriteLine){Preferred=e};
                v.PreviewChapter(7);
                while(!v.FinishedChapter(7))v.Tick(1280,720);
                s=new Session(path);
                var p=s.Profile;
                Require(p.Future==e && !p.Fault && p.Chapters==8 && !p.ConfirmWorld(Ending.Union),"permanent "+e);
                foreach(var region in new[]{Region.Sector,Region.Nexus,Region.Hollow})
                {
                    var g=new Sortie(s.Hull,Activity.Explore,p,false,region);
                    Require(g.Map.Trace(g.P.Pos,g.Map.Rebuilt)>0 && g.Map.Rebuilt.Y==(e==Ending.Union?120:e==Ending.Freedom?-160:180),"new branch");
                    Require(g.HasHostiles==(e==Ending.Freedom),"allegiance");
                    g.P.Pos=g.Map.Rebuilt;
                    g.P.Armor=19;g.P.Missiles=0;g.Step(default);
                    if(e==Ending.Union)Require(g.P.Armor==s.Hull.Armor,"repairs");
                    if(e==Ending.Legacy)Require(g.P.Missiles==12,"legacy dock");
                }
                var other=e==Ending.Union?Ending.Legacy:Ending.Union;
                v=new Verification(s,_=>{},Console.WriteLine){Preferred=other};
                v.PreviewChapter(7);
                while(!v.FinishedChapter(7))v.Tick(1280,720);
                Require(new Session(path).Profile.Future==e,"safe replay");
            }
            for(int i=0;i<6;i++)VerifyChapter(i,7);
        }
        finally{Directory.Delete(dir,true);}
    }
}
