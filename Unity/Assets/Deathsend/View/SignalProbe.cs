using System;
using N=System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        int archiveFrames,answerFrames;
        void SurveyTrial(int width,int height)
        {
            var s=session;
            void Push(Frame f)=>s.Update(f,width,height);
            int n=framesInStage;
            if(n==1)
            {
                Push(new Frame{Click=true,Cursor=new N.Vector2(305,s.Height-116)*s.Scale});
                if(!s.Bay || s.Choice!=Activity.Resonance)throw new InvalidOperationException("Survey selection");
                Capture("echo-bay");
            }
            if(n==3)Push(new Frame{Chart=true});
            if(n==4)Push(new Frame{Tab=true});
            if(n==6)
            {
                if(!s.Briefing || s.Game.Channel!=1 || s.Game.Ticks!=0)throw new InvalidOperationException("Survey planning");
                Capture("echo-chart");
            }
            if(n==8)Push(new Frame{Chart=true});
            if(n==10)
            {
                Push(new Frame{Action=true});
                if(!s.Game.Listening || s.Game.Channel!=1)throw new InvalidOperationException("Tune before launch");
                Push(new Frame{Tab=true});Push(new Frame{Tab=true});
                if(s.Cockpit)Push(new Frame{Camera=true});
            }
            if(n<11)return;
            if(s.Profile.BoreMask==3 && ++archiveFrames<=11)
            {
                if(archiveFrames==1)Push(new Frame{Chart=true});
                if(archiveFrames==2)Push(new Frame{Tab=true});
                if(archiveFrames==3)
                {
                    if(s.Mode!=ScreenMode.Map || s.Game.Channel!=2 || !s.Game.Pinpointed)throw new InvalidOperationException("Final coordinates");
                    Capture("echo-triangle");
                }
                if(archiveFrames==5)Push(new Frame{Back=true});
                if(archiveFrames==6)Push(new Frame{Tab=true});
                if(archiveFrames==7)Push(new Frame{Signal=true});
                if(archiveFrames==8)Capture("echo-resume");
                if(archiveFrames==10)
                {
                    Push(new Frame{Action=true});
                    if(!s.Game.Listening || s.Game.Readings!=2 || s.Game.P.Pos!=Level.Wells[1])
                        throw new InvalidOperationException("Restore two heads");
                }
                return;
            }
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(!s.Profile.ContactLogged || s.Profile.Power!=GridPower.Dock || s.Profile.Completed!=4 ||
                    g.State!=Phase.Won || g.VolleyCount<2 || g.Kills!=1)
                    throw new InvalidOperationException($"Signal report {g.State} hits {g.Kills} bursts {g.VolleyCount}");
                if(++reportFrames==3)Capture("echo-complete");
                if(reportFrames==8)
                {
                    Log?.Invoke($"DEATHSEND ECHO scanned={g.Scanned} resume=2 shots={g.VolleyCount} armor={g.P.Armor} shield={g.P.Shield} ticksAfterResume={g.Ticks}");
                    Push(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>1450 || !s.InFlight)throw new InvalidOperationException($"Signal stalled at {g.P.Pos} {g.Goal} {g.Channel} {g.Readings} {s.Mode}");
            for(int j=0;j<8 && s.InFlight;j++)
            {
                var p=g.P;
                var q=N.Quaternion.Inverse(p.Rotation);
                bool battle=g.FoundSignal && !g.FragmentReady;
                var offset=battle?g.Listener.Pos-p.Pos:g.Hint-p.Pos;
                var aim=V.Apply(q,Unit(offset));
                var turn=new N.Vector2(MathF.Atan2(aim.X,aim.Z),-MathF.Asin(Math.Clamp(aim.Y,-1,1)))*.056f;
                var move=!battle?Limit(offset/13,1):g.Charging?N.Vector3.Cross(g.Bearing,g.FanAxis):Limit((g.Well-p.Pos)/16,.6f);
                bool listen=g.FragmentReady && g.WithinBand;
                Push(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,
                    Controls=new Command{Move=V.Apply(q,move),Brake=!battle && g.WithinBand,
                        Fire=battle && g.CoreOpen && aim.Z>.991f,Repair=listen && ++answerFrames==80}});
                if(g.Scanned==3 && archiveFrames==0 || g.FoundSignal && g.Beat==1)break;
            }
            if(n==17)Capture("echo-mouth");
            if(!g.FoundSignal)
            {
                if(g.WellDistance<50 && g.WellDistance>14 && g.Map.Visible(g.P.Pos,g.Well) &&
                    N.Vector3.Dot(Unit(g.Well-g.P.Pos),g.P.Forward)>.86f)
                    Capture(g.Channel==0?"echo-fork":g.Channel==1?"echo-crown":"echo-helix");
                if(g.SampleTicks>54)Capture("echo-sync-"+g.Channel);
            }
            else if(g.FragmentReady)
            {
                if(answerFrames>=24 && !g.Ended)Capture("echo-answer");
            }
            else if(g.Charging && g.Beat>Sortie.MarkAt+26)Capture("echo-charge");
            else if(g.CoreOpen && g.Beam>0 && g.Beat>Sortie.ReleaseAt+21)Capture("echo-open");
            else if(g.Beat>84 && g.Beat<Sortie.MarkAt)Capture("echo-contact");
            if(g.FoundSignal && !g.Ended && g.FragmentReady && answerFrames>48 && !s.Cockpit)Push(new Frame{Camera=true});
        }
    }
}
