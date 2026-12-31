using System;
using N=System.Numerics;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        int chartSteps,holdSteps,bank;
        bool deferred;
        void EscortTrial(int width,int height)
        {
            var s=session;
            void Press(Frame f)=>s.Update(f,width,height);
            bool direct=stage==23;
            int n=framesInStage;
            if(n==1)
            {
                bank=s.Profile.Bugs;
                deferred=false;chartSteps=holdSteps=0;
                Press(new Frame{Escort=true});
                if(s.Choice!=Activity.Escort || direct!=s.Profile.EscortAvailable)
                    throw new InvalidOperationException("Genesis briefing");
                Capture(direct?"escort-bay":"escort-replay");
                return;
            }
            if(n==4)
            {
                Press(new Frame{Action=true});
                if(s.Cockpit)Press(new Frame{Camera=true});
                return;
            }
            if(n<5)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || g.Run.UsedLift!=direct || g.Run.Alert!=direct || direct!=(holdSteps>0) ||
                   !s.Profile.EscortPaid || s.Profile.Bugs!=bank+(direct?Continuity.EscortFee:0) ||
                   !g.PairReady || g.CourierHP<1 || g.Practice==direct || s.Profile.Completed!=4 || (direct && !deferred))
                    throw new InvalidOperationException($"Escort settlement {stage} {g.State} route={g.Run.UsedLift} holds={holdSteps} hp={g.CourierHP}");
                if(++reportFrames==2)Capture(direct?"escort-delivery":"escort-quiet");
                if(reportFrames==6)
                {
                    Log?.Invoke($"DEATHSEND ESCORT partner={g.Callsign} leg={g.Leg} lift={g.Run.UsedLift} hold={holdSteps} deferred={deferred} armor={g.CourierHP} ticks={g.Ticks} reward={g.Payout} paired={g.PairReady}");
                    Press(new Frame{Action=true});
                    Next();
                }
                return;
            }
            if(n<22)
            {
                Press(new Frame{Dt=4*Sortie.StepSeconds});
                if(n==19)
                {
                    if(!g.Holding || g.HasQuartz)throw new InvalidOperationException("Courier starts without orders");
                    Capture("escort-dock");
                }
                return;
            }
            if(g.LoadedRun && chartSteps<8)
            {
                chartSteps++;
                if(chartSteps==1)Press(new Frame{Chart=true});
                if(chartSteps==2 && direct)Press(new Frame{Tab=true});
                if(chartSteps==4)
                {
                    if(s.Mode!=ScreenMode.Map || g.Run.Bypass==direct)throw new InvalidOperationException("Courier map");
                    Capture(direct?"escort-route":"escort-bypass");
                }
                if(chartSteps==8)Press(new Frame{Chart=true});
                return;
            }
            if(g.Order==WingOrder.Sensor && direct && !deferred)
            {
                if(++holdSteps<4){Capture("escort-sensor");return;}
                var at=g.Courier;
                Press(new Frame{Back=true});Press(new Frame{Tab=true});
                if(!s.Bay || !s.Profile.Escort.Loaded || s.Profile.Escort.Order!=WingOrder.Sensor)
                    throw new InvalidOperationException("No deferred escort");
                Press(new Frame{Escort=true});Press(new Frame{Action=true});
                if(V.Distance(at,s.Game.Courier)>.01f || !s.Game.HasQuartz || s.Game.Order!=WingOrder.Sensor)
                    throw new InvalidOperationException("Courier lost after resume");
                deferred=true;
                return;
            }
            for(int j=0;j<10 && s.InFlight;j++)
            {
                var p=g.P;
                var q=N.Quaternion.Inverse(p.Rotation);
                var target=g.Hint-p.Pos;
                var local=V.Apply(q,V.Unit(target));
                var turn=new N.Vector2(MathF.Atan2(local.X,local.Z),-MathF.Asin(Math.Clamp(local.Y,-1,1)))*.056f;
                WingOrder order=j==0 && (n==22 || n==59)?WingOrder.Follow:
                    j==0 && n==48?WingOrder.Wait:g.Order==WingOrder.Sensor && g.Run.Alert?WingOrder.Follow:WingOrder.None;
                Press(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,
                    Camera=!direct && !s.Cockpit && g.Leg==EscortLeg.Deliver,
                    Controls=new Command{Move=V.Apply(q,V.Limit(target/13,1)),Order=order}});
                if(g.Order==WingOrder.Sensor && !deferred)break;
            }
            if(n==54 && g.Order!=WingOrder.Wait)throw new InvalidOperationException("Ignored wait");
            if(g.Leg==EscortLeg.Mine && V.Distance(g.Goal,g.P.Pos)<68)Capture("escort-vein");
            if(g.Leg==EscortLeg.Return && g.Run.Alert && V.Distance(g.P.Pos,Level.Spindle)<66)Capture("escort-patrol");
            if(g.Leg==EscortLeg.Deliver && V.Distance(g.P.Pos,Level.Portal)<30 && !s.Cockpit)Capture("escort-quartz");
            if(g.Leg==EscortLeg.Deliver && V.Distance(g.P.Pos,g.Goal)<54)Capture("escort-genesis");
            if(n>1850)throw new InvalidOperationException($"Escort stalled {g.Leg} {g.Order} at {g.P.Pos} and {g.Courier}");
        }
    }
}
