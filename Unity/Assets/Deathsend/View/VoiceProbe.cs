using System;
using System.Numerics;
using static Deathsend.V;
namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal void PreviewVoice()=>stage=36;
        internal bool VoiceFinished=>stage>36;
        void FlyVoice(int w,int h)
        {
            var s=session;
            void Input(Frame f)=>s.Update(f,w,h);
            int n=framesInStage;
            if(n==1)Input(new Frame{Stories=true});
            if(n==2)for(int i=0;s.Page!=1 && i<Session.Pages.Length;i++)Input(new Frame{Next=true});
            if(n==4)Capture("voice-journal");
            if(n==5)Input(new Frame{Action=true});
            if(n==6)Input(new Frame{Chart=true});
            if(n==8)Capture("voice-map");
            if(n==10)Input(new Frame{Chart=true});
            if(n==12)
            {
                if(s.Choice!=Activity.SecondVoice)throw new InvalidOperationException("Missing Second Voice");
                Input(new Frame{Action=true});
                if(s.Cockpit)Input(new Frame{Camera=true});
            }
            if(n<=12)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || !g.DeviceFired || !g.WingRebelled || s.Profile.Chapters<2)
                    throw new InvalidOperationException($"Second Voice failed {g.StoryPoint} {g.P.Pos}");
                if(++reportFrames==2)Capture("voice-won");
                if(reportFrames==6)
                {
                    Log?.Invoke($"DEATHSEND VOICE {g.Ticks} ticks loan={g.LoanWing} {g.WingId} rescue={g.RecoveryTicks} attacks={g.WingStrikes}");
                    Input(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>=2400 || !s.InFlight)throw new InvalidOperationException($"Voice stalled {s.Mode} {g.StoryPoint} {g.P.Pos} -> {g.Hint} {g.Formation} {g.Friend} {g.DataTicks}");
            for(int i=0;i<8 && s.InFlight;i++)Input(FlyStory(g));
            if(g.StoryPoint==0 && g.Formation==WingOrder.Scout)Capture("voice-scout");
            if(g.StoryPoint==1 && g.PoweredByWing && Distance(g.P.Pos,g.Goal)<55)Capture("voice-drive");
            if(g.DataTicks>480 && g.StoryPoint==2)Capture("voice-cover");
            if(g.StoryPoint==4 && g.PrisonAge>1)Capture("voice-cage");
            if(g.StoryPoint==4 && g.SavingPilot && Distance(g.P.Pos,g.Friend)<29)Capture("voice-rescue");
            if(g.StoryPoint==5 && !s.Cockpit)Input(new Frame{Camera=true});
            if(g.StoryPoint==5 && g.Speaking && g.StoryRadio.Contains("помню"))Capture("voice-recall");
        }
    }
}
