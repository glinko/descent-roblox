using System;
using System.IO;
using System.Numerics;
using Deathsend;

partial class Run
{
    static void CheckChronicle()
    {
        var root=Path.Combine(Path.GetTempPath(),"ds-story-"+Guid.NewGuid().ToString("N"));
        var file=Path.Combine(root,"pilot.ini");
        try
        {
            var s=new Session(file,416013);
            var draw=new DrawCheck();
            void Key(Frame f){s.Update(f,1280,720);Interface.Draw(s,draw);}
            void Enter()=>Key(new Frame{Action=true});
            void Click(int x,int y)=>Key(new Frame{Click=true,Cursor=new Vector2(x,y)});
            void Restart(Passage expected)
            {
                s.Save();s=new Session(file);
                Key(new Frame{Chronicle=true});
                Require(s.Reading==expected && s.Mode==ScreenMode.Chronicle && !s.Profile.Fault &&
                    s.Profile.Identity==416013,"resume "+expected+" got "+s.Reading);
            }
            Click(640,120);
            Require(s.Reading==Passage.License && s.Mode==ScreenMode.Chronicle,"open campaign");
            Key(new Frame{Next=true});
            Require(s.CurrentPage && s.Options==3,"no skips");
            Key(new Frame{Tab=true});Enter();
            Require(s.Game.Map.World==Region.Rift,"optional course");
            Key(new Frame{Back=true});Key(new Frame{Tab=true});Key(new Frame{Chronicle=true});
            Key(new Frame{Tab=true});Key(new Frame{Tab=true});Enter();
            Require(s.Game.Kind==Activity.Deathmatch && s.Guided,"combat license");
            Key(new Frame{Back=true});Key(new Frame{Tab=true});
            Restart(Passage.License);
            Directory.CreateDirectory(file+".next");
            Key(new Frame{Camera=true});
            Require(!s.SecondWorld && !s.SettingsSaved && s.Profile.Identity==416013,"failed save blocks switch");
            Directory.Delete(file+".next");
            Key(new Frame{Camera=true});
            int other=s.Profile.Identity;
            Require(s.SecondWorld && s.Reading==Passage.License && s.Profile.Qualify(Activity.Deathmatch,170),"world two");
            s=new Session(file);s.OpenChronicle();
            Require(s.Profile.Identity==other && s.SecondWorld && s.Reading==Passage.Drive,"world two restart");
            Click(932,76);
            Require(!s.SecondWorld && s.Reading==Passage.License,"world one intact");
            for(int i=0;i<CampaignRoute.Length;i++)
            {
                var part=(Passage)i;
                Require(s.CurrentPage && s.Reading==part && s.Mode==ScreenMode.Chronicle,"sequence "+part+" got "+s.Reading);
                if(i>0)
                {
                    Key(new Frame{Previous=true});
                    Require(!s.CurrentPage && s.Reading==part-1,"rewind briefing "+part);
                    Enter();Require(s.CurrentPage && s.Mode==ScreenMode.Chronicle,"return to current "+part);
                }
                void Fly(Activity expected,bool practice)
                {
                    if(i%2==0)Click(1020,632);else Enter();
                    var g=s.Game;
                    Require(s.Guided && s.InFlight && g.Kind==expected,"launch "+part);
                    if(part==Passage.Drive)
                    {
                        // Paid is not docked. Exercise suspension and a real process reload.
                        for(int j=0;s.Profile.Returning==0 && s.InFlight && j<17000;j++)s.Update(Verification.StoryControl(g),1280,720);
                        Require(s.Profile.Returning>0 && s.NextPassage==part,"hold until dock");
                        Key(new Frame{Back=true});Key(new Frame{Tab=true});Restart(part);
                        Require(s.OnReturn && s.FixedHull && s.Checkpoint,"resume berth");
                        int ship=s.JournalHull;Key(new Frame{Right=true});
                        Require(ship==s.JournalHull,"pinned hull");Enter();g=s.Game;
                    }
                    if(part==Passage.Shift || part==Passage.Escort || part==Passage.Cooling)
                        Require(practice || !g.Practice,"real flight");
                    for(int j=0;s.InFlight && j<29000;j++)s.Update(Verification.StoryControl(g),1280,720);
                    Require(s.Mode==ScreenMode.Report && g.State==Phase.Won && s.Guided && s.TurnPage,
                        $"campaign {part} {expected} {g.State} {g.StoryPoint} {g.Ticks} {g.P.Pos} -> {g.Goal} hint {g.Hint} armor {g.P.Armor} gate {g.Gate}");
                    Interface.Draw(s,draw);
                    Console.WriteLine($"FLIGHT {(int)part+1} {part} {expected} won {g.Ticks} inputs");
                    if(i%2!=0)Click(628,325);else Enter();
                    Require(s.Mode==ScreenMode.Chronicle && s.Game==null && s.CurrentPage &&
                        s.Reading==(practice?part:part+1),"after "+part+" got "+s.Reading);
                }
                if(part==Passage.Quartz || part==Passage.Cooling)
                {
                    Key(new Frame{Tab=true});
                    Require(s.Optional,"optional route "+part);
                    Fly(part==Passage.Quartz?Activity.Haul:Activity.Evacuation,true);
                }
                Fly(CampaignRoute.Flight(part),false);
                Restart(part+1);
            }
            Require(s.Profile.Future==Ending.Union && s.Profile.Atlas.SunstoneSaved && s.Profile.EscortPaid &&
                s.Profile.RecorderSaved && s.Profile.BestEvacuation>0 && s.Record>0,"route outcome");
            var pilot=s.Profile;
            Key(new Frame{Previous=true});Enter();
            Require(s.Reading==Passage.Epilogue && s.CurrentPage,"read archive after ending");
            Click(932,76);Require(s.SecondWorld && s.Reading==Passage.Drive && s.Record==0,"separate records");
            Click(932,76);Require(s.Profile.Future==pilot.Future && s.Reading==Passage.Epilogue,"saved ending");
            Enter();
            Require(s.Free && s.InFlight && !s.Guided && s.Game.Map.Rebuilt!=Vector3.Zero,"epilogue enters changed sector");
            Console.WriteLine("PASS campaign • 22 guided flights plus both drills, two worlds, reloads, permanent ending and free flight");
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
