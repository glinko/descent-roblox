using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        bool drifted;
        internal static Frame WakeInput(Sortie g,bool testEdge=false)
        {
            var p=g.P;
            if(g.BlastScene)return new Frame{Dt=Sortie.StepSeconds};
            var q=Quaternion.Inverse(p.Rotation);
            var dest=g.Hint;
            if(!g.InRadiation && g.Map.ClearLine(p.Pos,g.Goal))dest=g.Goal;
            Vector3 move=Limit((dest-p.Pos)/14,1);
            Target enemy=null;
            float range=126;
            foreach(var b in g.Batteries)
            {
                var gun=b.Gun;
                float d=Distance(p.Pos,gun.Pos);
                if(gun.Alive && d<range && g.Map.Visible(p.Pos,gun.Pos))
                {range=d;enemy=gun;}
            }
            if(testEdge && p.Pos.Z>=320 && !g.Stolen)move=Y;
            var look=Unit((enemy==null?dest:enemy.Pos)-p.Pos);
            var local=q.Apply(look);
            var turn=new Vector2(Atan2(local.X,local.Z),-Asin(Math.Clamp(local.Y,-1,1)))*.065f;
            return new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command{
                Move=q.Apply(move),Brake=enemy!=null || g.AtStone,Fire=enemy!=null && local.Z>.9992f,
                Repair=g.AtStone && p.Velocity.Length()<2 && g.Ticks%126==0}};
        }
        void FlyWake(int w,int h)
        {
            var s=session;int n=framesInStage;
            void Input(Frame f)=>s.Update(f,w,h);
            if(n==1)Input(new Frame{Wind=true});
            if(n==2)Capture("wind-bay");
            if(n==4)Input(new Frame{Chart=true});
            if(n==6)Capture("wind-plan");
            if(n==8)Input(new Frame{Chart=true});
            if(n==10)
            {
                Input(new Frame{Action=true});
                if(s.Cockpit)Input(new Frame{Camera=true});
            }
            if(n<=10)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(!g.Raid || g.State!=Phase.Won || !g.InRefuge || !s.Profile.Atlas.SunstoneSaved || s.Profile.Future!=Preferred)
                    throw new InvalidOperationException($"Wake failed {g.P.Pos} {g.StoryPoint} {g.Dose} {g.Kills} {g.Remaining}");
                if(++reportFrames==2)Capture("wind-safe");
                if(reportFrames==7)
                {
                    Log?.Invoke($"DEATHSEND WAKE ticks={g.Ticks} turrets={g.Kills} hull={g.P.Armor} safe={g.InRefuge}");
                    Input(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>=1900 || !s.InFlight)throw new InvalidOperationException($"Wake stalled {g.StoryPoint} {g.P.Pos} -> {g.Hint} {g.Goal} {g.Time}");
            for(int i=0;i<8 && s.InFlight;i++)
            {
                if(g.Dose>=43)drifted=true;
                Input(WakeInput(g,!drifted));
            }
            if(g.StoryPoint==1 && g.P.Pos.Z>245)Capture("wind-drift");
            if(g.InRadiation && g.Dose>=32)Capture("wind-edge");
            if(g.StoryPoint==1 && g.P.Pos.Z>567)Capture("wind-defence");
            if(g.PortOpen && !g.Stolen && g.P.Pos.Z>630)Capture("wind-port");
            if(g.AtStone)Capture("wind-stone");
            if(g.Stolen && g.P.Pos.Z<581 && !g.BlastScene)Capture("wind-return");
            if(g.Stolen && g.P.Pos.Z<311 && !g.BlastScene)Capture("wind-home");
            if(g.BlastScene && g.BlastAge>1.54f)
            {
                Capture("wind-blast");
                if(!s.Cockpit)Input(new Frame{Camera=true});
            }
        }
    }
}
