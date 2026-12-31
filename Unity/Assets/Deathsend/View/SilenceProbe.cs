using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;
namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal void StartQuietPreview()=>stage=32;
        internal bool QuietFinished=>stage>33;
        int listeningMap;
        void FlyQuiet(int width,int height)
        {
            var s=session;
            bool under=stage==33;
            int n=framesInStage;
            void Input(Frame f)=>s.Update(f,width,height);
            if(n<=10)
            {
                if(n==1)
                {
                    Input(under?new Frame{Silence=true}:new Frame{Click=true,Cursor=new Vector2(s.Width-280,s.Height-116)*s.Scale});
                    if(s.Choice!=Activity.Silence)throw new InvalidOperationException("Silence selection");
                    Capture("hush-bay");
                }
                if(n==2)Input(new Frame{Chart=true});
                if(n==3 && under!=s.Game.Below)Input(new Frame{Tab=true});
                if(n==5 && under)Capture("hush-map");
                if(n==7)Input(new Frame{Chart=true});
                if(n==10)
                {
                    Input(new Frame{Action=true});
                    if(s.Cockpit!=under)Input(new Frame{Camera=true});
                    if(s.Game.Below!=under)throw new InvalidOperationException("Silence briefing");
                }
                return;
            }
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(!s.Profile.HasParcel || g.State!=Phase.Won || g.Kills!=(under?0:1))
                    throw new InvalidOperationException($"Silence failed {g.State} {g.Kills}");
                if(++reportFrames==3)Capture("hush-won");
                if(reportFrames==9)
                {
                    Log?.Invoke($"DEATHSEND SILENCE under={under} kills={g.Kills} pulses={g.Pulses} ticks={g.Ticks} guardShots={g.WatchShots} code={s.Profile.Code}");
                    Input(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>1350)throw new InvalidOperationException($"Silence stalled {s.Mode} {g.P.Pos} hint={g.Hint} goal={g.Goal}");
            if(under && g.P.Pos.Y< -48 && listeningMap<6)
            {
                if(++listeningMap==1)Input(new Frame{Chart=true});
                if(listeningMap==3)Capture("hush-local");
                if(listeningMap==6)Input(new Frame{Chart=true});
                return;
            }
            if(!s.InFlight)throw new InvalidOperationException("Silence flight interrupted");
            for(int i=0;i<6 && s.InFlight;i++)Input(SteerQuiet(g));
            if(!under && n==14)Capture("hush-dark");
            if(g.Pulses==1 && g.PingAge>.32f)Capture(under?"hush-cockpit":"hush-wave");
            if(g.Pulses==1 && g.PingAge>1.2f)Capture(under?"hush-tunnel":"hush-cruise");
            if(g.WatchCharging && g.WatchCharge>.42f)Capture("hush-charge");
            if(g.Tracking && g.P.Pos.Y> -5 && !under)Capture("hush-bridge");
            if(under && g.P.Pos.Y< -41)Capture("hush-shaft");
            if(under && g.P.Pos.X>85 && g.P.Pos.Z>60)Capture("hush-under");
            if(g.AtGlass && g.P.Pos.Z>372)Capture(under?"hush-room":"hush-glass");
            if(g.CopyVisible && !g.BreakingAway && g.Coupled>.48f)Capture(under?"hush-echo":"hush-copy");
            if(g.CopyVisible && !g.BreakingAway && g.Coupled>.85f)Capture(under?"hush-echo-roll":"hush-roll");
            if(g.BreakAge>1.7f)Capture(under?"hush-depart":"hush-turn");
            if(g.ParcelReady && g.P.Pos.Z>=407)Capture(under?"hush-code":"hush-parcel");
        }

        internal static Frame SteerQuiet(Sortie g)
        {
            var p=g.P;
            var q=Quaternion.Inverse(p.Rotation);
            bool engage=!g.Below && g.Watch?.Alive==true && p.Pos.Z> -20 && p.Pos.Z<200;
            Vector3 dest=g.AtGlass?(g.ParcelReady?Level.CasePoint:Level.Lookout):g.Hint;
            Vector3 move=Limit((dest-p.Pos)/14,1);
            Vector3 direction=g.AtGlass?Z:Unit(dest-p.Pos);
            bool fire=false;
            if(engage)
            {
                direction=Unit(g.Watch.Pos-p.Pos);
                float range=Distance(p.Pos,g.Watch.Pos);
                move=Z*Math.Clamp((range-44)/18,0,1);
                fire=range<70 && Vector3.Dot(p.Forward,direction)>.998f && g.Lock!=null;
            }
            var d=q.Apply(direction);
            var turn=new Vector2(Atan2(d.X,d.Z),-Asin(Math.Clamp(d.Y,-1,1)))*.071f;
            bool ping=g.Ticks>=36 && !g.AtGlass && (g.Pulses==0 || g.PingAge>4.3f && p.Pos.Z< -120 ||
                g.PingWait<=0 && g.Buoy.Z< -45 && p.Pos.Z> -34 || g.PingAge>4.3f && (p.Pos.Y< -36 || p.Pos.Z>50));
            return new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command{
                Move=q.Apply(g.Ticks<60?Vector3.Zero:move),Fire=fire,Repair=ping || g.NearCase,
                Roll=g.AtGlass && g.Ticks-g.GlassTick<245 && g.InCircle?.48f:0}};
        }
    }
}
