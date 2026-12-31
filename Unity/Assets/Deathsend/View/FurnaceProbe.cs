using System;
using static Deathsend.V;
namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal void PreviewFurnace(bool cold)=>stage=cold?38:37;
        internal bool FurnaceFinished(bool cold)=>stage>(cold?38:37);
        void FlyFurnace(int w,int h)
        {
            int n=framesInStage;
            bool cold=stage==38;
            var s=session;
            void Input(Frame f)=>s.Update(f,w,h);
            if(n==1)Input(new Frame{Stories=true});
            if(n==2)for(int i=0;s.Page!=2 && i<Session.Pages.Length;i++)Input(new Frame{Next=true});
            if(n==4)Input(new Frame{Action=true});
            if(n==6)Input(new Frame{Chart=true});
            if(n==7 && cold!=s.Game.ColdCourse)Input(new Frame{Tab=true});
            if(n==8)Capture(cold?"forge-plan-cold":"forge-plan-hot");
            if(n==10)Input(new Frame{Chart=true});
            if(n==12)
            {
                Input(new Frame{Action=true});
                if(s.Cockpit)Input(new Frame{Camera=true});
                if(!s.Game.Smelting || s.Game.ColdCourse!=cold)throw new InvalidOperationException("Furnace route mismatch");
            }
            if(n<=12)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || s.Profile.Chapters<3 || cold!=g.RadiatorOn)
                    throw new InvalidOperationException($"Forge failed {g.P.Pos} {g.StoryPoint} heat={g.HullHeat} ch={s.Profile.Chapters}");
                if(++reportFrames==2)Capture("forge-finished");
                if(reportFrames==7)
                {
                    Log?.Invoke($"DEATHSEND FURNACE cold={cold} ticks={g.Ticks} kills={g.Kills} heat={g.PeakTemperature:F2} stops={g.Stops} repairs={g.ForgeRepairs}");
                    Input(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>=2600 || !s.InFlight)throw new InvalidOperationException($"Forge stalled {g.StoryPoint} {g.P.Pos} -> {g.Hint} {g.Goal} {g.Lock?.Type}");
            for(int i=0;i<8 && s.InFlight;i++)Input(FlyStory(g));
            if(cold && g.P.Pos.Y>134)Capture("forge-cold");
            if(cold && Distance(g.P.Pos,Level.ColdTap)<36)Capture("forge-sink");
            if(g.Molten && g.P.Pos.Z>85 && g.P.Pos.Z<142)Capture("forge-hot");
            if(g.ClosestPress>=0 && Distance(g.P.Pos,Level.Presses[g.ClosestPress])<38)Capture("forge-press");
            if(g.Flares>0)Capture("forge-stoker");
            if(g.FlameWall)Capture("forge-wall");
            if(g.StoryPoint==3 && Distance(g.P.Pos,Level.ForgeDoor)<75)Capture("forge-gate");
            if(g.StoryPoint==3 && !s.Cockpit && Distance(g.P.Pos,Level.ForgeDoor)<45)Input(new Frame{Camera=true});
        }
    }
}
