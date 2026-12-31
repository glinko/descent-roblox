using System;
using static Deathsend.V;
namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal Ending Preferred=Ending.Legacy;
        internal void PreviewChapter(int index)=>stage=36+index;
        internal bool FinishedChapter(int index)=>stage>36+index;
        void FlyEpilogue(int w,int h)
        {
            var s=session;int n=framesInStage;
            void Input(Frame f)=>s.Update(f,w,h);
            if(n==1)
            {
                if(s.Profile.Future!=Preferred)throw new InvalidOperationException("Wrong branch");
                Input(new Frame{Tab=true});Input(new Frame{Tab=true});
                if(!s.Free)throw new InvalidOperationException("Missing free flight");
                Input(new Frame{Action=true});if(s.Cockpit)Input(new Frame{Camera=true});
            }
            if(n==2)Input(new Frame{Chart=true});
            if(n==4)Capture("epilogue-route");
            if(n==6)Input(new Frame{Chart=true});
            if(n<=6)return;
            if(n>=1400)throw new InvalidOperationException("Epilogue stalled "+s.Game.P.Pos+" -> "+s.Game.Goal);
            if(s.Game.NearOutpost)
            {
                if(++reportFrames==2)Capture("epilogue-haven");
                if(reportFrames>6)
                {
                    if(!s.Cockpit)Input(new Frame{Camera=true});
                    Input(new Frame{Back=true});Input(new Frame{Tab=true});Next();
                }
                return;
            }
            for(int i=0;i<8;i++)Input(FlyStory(s.Game));
        }
        void FlyChapter(int w,int h)
        {
            int n=framesInStage,index=stage-36;
            var s=session;
            void Input(Frame f)=>s.Update(f,w,h);
            if(n==1)
            {
                if(index==4)Input(new Frame{Notes=true});
                else Input(new Frame{Stories=true});
            }
            if(index==4 && n==2){Input(new Frame{Back=true});Input(new Frame{Stories=true});}
            if(index==4 && n==13)Capture("mirror-dock");
            if(index==4 && n>12 && n<=28)
            {
                for(int i=0;i<8;i++)Input(new Frame{Dt=Sortie.StepSeconds,Controls=new Command{Scan=true}});
                if(n==22)Capture("mirror-scan");
                if(n==28 && !s.Profile.Atlas.Knows(Finding.Shipyard))throw new InvalidOperationException("Dock scan");
                return;
            }
            if(n>28 && index==4 && s.Mode==ScreenMode.Notes)
            {
                if(++reportFrames==9)Capture("field-log");
                if(reportFrames>=12){Input(new Frame{Back=true});Next();}
                return;
            }
            if(n==2)for(int i=0;s.Page!=index && i<Session.Pages.Length;i++)Input(new Frame{Next=true});
            if(n==3 && index==7)Capture("chapter-index");
            if(n==4)Input(new Frame{Action=true});
            if(n==6)Input(new Frame{Chart=true});
            if(n==8)Capture("plan-"+index);
            if(n==10)Input(new Frame{Chart=true});
            if(n==12)
            {
                Input(new Frame{Action=true});
                if(s.Cockpit)Input(new Frame{Camera=true});
                if(s.Game.ChapterNumber!=index)throw new InvalidOperationException("Locked page "+index);
            }
            if(n<=12)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || s.Profile.Chapters<=index)
                    throw new InvalidOperationException($"{g.Kind} failed {g.P.Pos} point={g.StoryPoint} armor={g.P.Armor} t={g.Time}");
                if(g.Split && (g.Deviations<1 || g.Syncs<2))throw new InvalidOperationException("Missing echo path");
                if(++reportFrames==2)Capture(g.Maker?"maker-finished":"story-finished-"+index);
                if(reportFrames==7)
                {
                    Log?.Invoke($"DEATHSEND STORY {g.Kind} ticks={g.Ticks} kills={g.Kills} armor={g.P.Armor} hits={g.MachineHits}");
                    Input(new Frame{Action=true});
                    if(index==4)Input(new Frame{Notes=true});else Next();
                }
                return;
            }
            if(n>=3200 || !s.InFlight)throw new InvalidOperationException($"{g.Kind} stalled {g.StoryPoint} {g.P.Pos} -> {g.Hint} {g.Goal} {g.Lock?.Type} t={g.Time}");
            for(int i=0;i<8 && s.InFlight;i++)Input(FlyStory(g));
            if(g.Finale)
            {
                if(g.StoryPoint==0 && Distance(g.P.Pos,Level.ArkOne)<59)Capture("ending-ark");
                if(g.StoryPoint==2)
                {
                    if(g.ChoiceMade!=Preferred)Input(new Frame{Tab=true});
                    if(Distance(g.Goal,g.P.Pos)<56)Capture("ending-line");
                }
                if(g.Confirming && !g.FinaleScene)Capture("ending-check");
                if(g.FinaleScene && g.VisionAge>5)
                {
                    Capture("ending-vision");if(!s.Cockpit)Input(new Frame{Camera=true});
                }
            }
            if(g.Orbit)
            {
                if(g.StoryPoint==1 && g.P.Pos.Z> -174)Capture("orbit-sky");
                if(g.Diversion)Capture("orbit-sos");
                if(g.StoryPoint==2 && g.P.Pos.Z>40 && !g.Diversion)Capture("orbit-rock");
                if(g.StoryPoint==2 && Distance(g.P.Pos,Level.ReceiverDish)<58)Capture("orbit-array");
                if(g.StoryPoint==5)Capture("orbit-first");
                if(g.StoryPoint==6 && !s.Cockpit)Input(new Frame{Camera=true});
            }
            if(g.Split)
            {
                if(g.AtWindow && g.ReadingWindow>94)Capture("split-window");
                if(g.HoldProgress>.5f && !g.FirstRecorded)Capture("split-record");
                if(g.FirstRecorded && g.HasShadow && Distance(g.Shadow.Pos,g.FirstPad)<10)Capture("split-echo");
                if(g.InArchive)Capture("split-loop");
                if(g.StoryPoint==2 && g.FirstRecorded && g.P.Pos.Y<10)Capture("split-vertical");
                if(g.StoryPoint==4 && !s.Cockpit)Input(new Frame{Camera=true});
            }
            if(g.MirrorRun)
            {
                if(g.StoryPoint==0)Capture("mirror-dock");
                if(g.Wrecked && g.LensTime>1)Capture("mirror-ruins");
                if(g.StoryPoint==4 && g.Aligned)
                {
                    Capture("mirror-home");if(!s.Cockpit)Input(new Frame{Camera=true});
                }
            }
            if(g.Maker)
            {
                if(g.StoryPoint==0 && g.P.Pos.Z> -60)Capture("maker-approach");
                if(g.StoryPoint==0 && g.P.Pos.Z>3)Capture("maker-near");
                if(g.StoryPoint==1 && g.P.Pos.Z>135)Capture("maker-drive");
                if(g.StoryPoint==2 && g.P.Pos.Z>566)Capture("maker-heart");
                if(g.Collapsing && g.P.Pos.Z<435)
                {
                    Capture("maker-escape");if(!s.Cockpit)Input(new Frame{Camera=true});
                }
            }
        }
    }
}
