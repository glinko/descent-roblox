using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal void StartIrisPreview()=>stage=31;
        internal bool IrisFinished=>stage>31;
        int inValve;
        void FlyIris(int width,int height)
        {
            var s=session;
            void Input(Frame f)=>s.Update(f,width,height);
            int n=framesInStage;
            if(n<=11)
            {
                if(n==1)
                {
                    Input(new Frame{Click=true,Cursor=new Vector2(s.Width-103,s.Height-116)*s.Scale});
                    if(s.Choice!=Activity.Prism)throw new InvalidOperationException("Iris selection");
                    Capture("iris-bay");
                }
                if(n==3)Input(new Frame{Chart=true});
                if(n==4)Input(new Frame{Tab=true});
                if(n==5)
                {
                    if(!s.Briefing || s.Game.Choir!=1 || s.Chart.Meters<700)throw new InvalidOperationException("Iris route briefing");
                    Capture("iris-map");
                }
                if(n==7)Input(new Frame{Tab=true});
                if(n==8)Input(new Frame{Chart=true});
                if(n==11)
                {
                    Input(new Frame{Action=true});
                    if(!s.Cockpit)Input(new Frame{Camera=true});
                }
                return;
            }
            if(s.Mode==ScreenMode.Report)
            {
                if(!s.Profile.IrisCleared || s.Game.State!=Phase.Won || s.Game.Kills!=6)
                    throw new InvalidOperationException("Iris failed");
                if(++reportFrames==3)Capture("iris-won");
                if(reportFrames==9)
                {
                    Log?.Invoke($"DEATHSEND IRIS kills={s.Game.Kills} waves={s.Game.WaveCount} ticks={s.Game.Ticks} armor={s.Game.P.Armor} shield={s.Game.P.Shield}");
                    Input(new Frame{Action=true});Next();
                }
                return;
            }
            var g=s.Game;
            if(n>1510)throw new InvalidOperationException($"Iris stalled {s.Mode} {g.P.Pos} {g.Goal}");
            if(g.Throne && g.P.Pos.Z>148 && inValve<7)
            {
                if(++inValve==1)Input(new Frame{Chart=true});
                if(inValve==3)Capture("iris-heart-map");
                if(inValve==7)Input(new Frame{Chart=true});
                return;
            }
            if(!s.InFlight)throw new InvalidOperationException("Iris flight interrupted");
            if(n==52 || n==58)Input(new Frame{Dim=true});
            if(n==64)Input(new Frame{Camera=true});
            for(int i=0;i<6 && s.InFlight;i++)Input(SteerIris(g));
            if(n==45)Capture("iris-cockpit");
            if(n==55)Capture("iris-dim");
            if(n==96)Capture("iris-cruise");
            if(!g.Throne && g.P.Pos.Z> -76 && g.P.Pos.Z< -50)Capture("iris-crossing");
            if(g.Guardian?.Alive==true && g.Warning && g.Wind>.25f)
                Capture(g.Choir==0?"iris-reaper":"iris-weaver");
            if(g.Ramming && g.AttackClock>g.Windup+15)Capture("iris-dash");
            if(g.Guardian?.Type==Actor.Weaver && g.Shots.Count>0 && g.Shots[0].Age>.12f)Capture("iris-net");
            if(g.Throne && g.P.Pos.Z>160 && g.P.Pos.Z<205)Capture("iris-aorta");
            if(g.HeartSilent)
            {
                if(g.BreakTicks>74)Capture("iris-break");
                if(!s.Cockpit && g.BreakTicks>175)Input(new Frame{Camera=true});
            }
            else if(g.Regent!=null)
            {
                if(g.Reflectors==3 && g.AttackClock>=-63)Capture("iris-regent");
                if(g.Reflectors==2 && g.Warning)Capture("iris-mirrors");
                if(g.HeartPhase==2 && !g.Warning && g.Beam>0)Capture("iris-eye");
                if(g.Frenzy && g.Warning && g.Wind>.51f)Capture("iris-rage");
                if(g.Frenzy && g.Shots.Count>9 && g.Shots[0].Age>.36f)Capture("iris-salvo");
            }
        }

        // Feed the normal flight controls, never set poses, health or mission flags here.
        internal static Frame SteerIris(Sortie g)
        {
            var p=g.P;
            var q=Quaternion.Inverse(p.Rotation);
            bool engaged=g.InCombat;
            var goal=engaged?g.Priority.Pos:g.Hint;
            var offset=goal-p.Pos;
            var aim=q.Apply(Unit(offset));
            var turn=new Vector2(Atan2(aim.X,aim.Z),-Asin(Math.Clamp(aim.Y,-1,1)))*.071f;
            var move=Limit(offset/12,1);
            bool fire=false;
            if(g.HeartSilent)move=Vector3.Zero;
            if(engaged)
            {
                bool boss=g.Regent!=null;
                var center=boss?Level.Sanctum-Z*36:Level.Choirs[g.Choir]-Z*17;
                bool evade=g.Warning || g.Ramming || g.AttackClock>0;
                if(evade)
                {
                    float side=g.Mark.Y>center.Y?-1:1;
                    center+=Y*side*(boss?28:18);
                }
                move=Limit((center-p.Pos)/17,1);
                if(!g.Map.Visible(p.Pos,goal))move=Limit((g.Hint-p.Pos)/12,1);
                fire=aim.Z>.998f && g.Lock!=null && offset.Length()<76 &&
                    (!boss || g.Reflectors>0 || g.AttackClock<0 || g.Frenzy);
            }
            return new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,
                Controls=new Command{Move=q.Apply(move),Fire=fire}};
        }
    }
}
