using System;
using static Deathsend.V;
namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal void PreviewChapter(int index)=>stage=36+index;
        internal bool FinishedChapter(int index)=>stage>36+index;
        void FlyChapter(int w,int h)
        {
            int n=framesInStage,index=stage-36;
            var s=session;
            void Input(Frame f)=>s.Update(f,w,h);
            if(n==1)Input(new Frame{Stories=true});
            if(n==2)for(int i=0;s.Page!=index && i<Session.Pages.Length;i++)Input(new Frame{Next=true});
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
                if(++reportFrames==2)Capture(g.Maker?"maker-finished":"story-finished-"+index);
                if(reportFrames==7)
                {
                    Log?.Invoke($"DEATHSEND STORY {g.Kind} ticks={g.Ticks} kills={g.Kills} armor={g.P.Armor} hits={g.MachineHits}");
                    Input(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>=3200 || !s.InFlight)throw new InvalidOperationException($"{g.Kind} stalled {g.StoryPoint} {g.P.Pos} -> {g.Hint} {g.Goal} {g.Lock?.Type} t={g.Time}");
            for(int i=0;i<8 && s.InFlight;i++)Input(FlyStory(g));
            if(g.Maker)
            {
                if(g.StoryPoint==0 && g.P.Pos.Z> -60)Capture("maker-approach");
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
