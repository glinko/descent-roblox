using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal void PreviewReturn()=>stage=35;
        internal bool ReturnFinished=>stage>35;
        void FlyReturn(int width,int height)
        {
            var s=session;int n=framesInStage;
            void Send(Frame f)=>s.Update(f,width,height);
            if(n==1)Send(new Frame{Stories=true});
            if(n==2)for(int i=0;s.Page>0 && i<Session.Pages.Length;i++)Send(new Frame{Previous=true});
            if(n==3)Capture("return-journal");
            if(n==4)Send(new Frame{Action=true});
            if(n==6)Capture("return-bay");
            if(n==7)Send(new Frame{Chart=true});
            if(n==9)Capture("return-chart");
            if(n==11)Send(new Frame{Chart=true});
            if(n==12)
            {
                if(s.Choice!=Activity.ReturnFlight)throw new InvalidOperationException("Missing manifest");
                Send(new Frame{Action=true});
                if(s.Cockpit)Send(new Frame{Camera=true});
            }
            if(n<=12)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || s.Profile.Chapters<1 || !s.Profile.DeliveredParcel || g.TrailIndex!=11)
                    throw new InvalidOperationException($"Return failed {g.State} point {g.StoryPoint} {g.Ticks} {g.P.Pos}");
                if(++reportFrames==3)Capture("return-won");
                if(reportFrames==7)
                {
                    Log?.Invoke($"DEATHSEND RETURN {g.Ticks} ticks 24 copies kills={g.Kills} barriers={g.BounceCount} {g.Profile.Code}");

                    Send(new Frame{Action=true});Next();
                }
                return;
            }
            if(n>3700 || !s.InFlight)throw new InvalidOperationException($"Return stalled {s.Mode} leg {g.StoryPoint} {g.P.Pos} -> {g.Hint} echo {g.TrailIndex}");
            for(int i=0;i<8 && s.InFlight;i++)Send(FlyStory(g));
            if(g.StoryPoint==0 && g.P.Pos.Z> -65)Capture("return-transfer");
            if(g.StoryPoint==1 && g.P.Pos.Z>160)Capture("return-doors");
            if(g.StoryPoint==5 && g.P.Pos.Y< -244 && g.P.Pos.Z>1285 && g.P.Pos.Z<1330)Capture("return-rotor");
            if(g.StoryPoint==5 && g.P.Pos.Z>1540 && g.P.Pos.Z<1595)Capture("return-curtain");
            if(g.AtReader && g.P.Pos.Z>2510 && !g.ShowingRecord)Capture("return-vault");
            if(g.SceneTime>1.2f)Capture("return-fleet");
            if(g.SceneTime>6.5f)Capture("return-code");
            if(g.SceneTime>13)Capture("return-tape");
            if(g.SceneTime>14 && !s.Cockpit)Send(new Frame{Camera=true});
        }

        // Same flight axes, angular input, cooling and F presses as a pilot.
        internal static Frame FlyStory(Sortie g)
        {
            var p=g.P;
            var q=Quaternion.Inverse(p.Rotation);
            Vector3 dest=g.Hint;
            if(g.Map.ClearLine(p.Pos,g.Goal))dest=g.Goal;
            Vector3 move=Limit((dest-p.Pos)/15,1);
            Target enemy=null;
            float range=108;
            foreach(var t in g.Targets)
            {
                float d=Distance(t.Pos,p.Pos);
                if(t.Alive && t.Hostile && (!g.Maker || !g.Insulated(t)) && d<range && g.Map.Visible(p.Pos,t.Pos))
                {enemy=t;range=d;}
            }
            var look=Unit((enemy==null?dest:enemy.Pos)-p.Pos);
            if(g.Split && g.AtWindow && Distance(p.Pos,Level.TimeWindow)<17)look=g.HasShadow?Unit(g.Projection-p.Pos):X;
            if(look.LengthSquared()<.01f)look=p.Forward;
            var dLocal=q.Apply(look);
            var turn=new Vector2(Atan2(dLocal.X,dLocal.Z),-Asin(Math.Clamp(dLocal.Y,-1,1)))*.06f;
            bool wait=false;
            if(g.ReturningHome)
            {
                foreach(var gate in Sortie.Plant427)
                {
                    var offset=gate.Center-p.Pos;
                    float z=Abs(offset.Z);
                    if(gate.Kind!=Mechanism.Rotor && Abs(offset.X)<9 && Abs(offset.Y)<9 && z>5 && z<20 &&
                        offset.Z*move.Z>0 && (gate.Opening(g.Time)<5 || gate.Opening(g.Time+.57f)<5))
                        wait=true;
                }
            }
            bool use=g.ReturningHome && g.ReadyReturn && (!g.AtReader || g.TrailIndex==11);
            WingOrder order=WingOrder.None;
            if(g.Smelting)
            {
                use=g.AtFurnace;
                if(g.ClosestPress>=0)
                {
                    var offset=Level.Presses[g.ClosestPress]-p.Pos;
                    wait=Abs(offset.Z)>4 && Abs(offset.Z)<18 && offset.Z*move.Z>0 && g.GapAtPress(g.ClosestPress)<5;
                }
            }
            if(g.Duet)
            {
                float d=Distance(p.Pos,g.Goal);
                if(g.StoryPoint==0 && d<46 && g.Formation!=WingOrder.Scout)order=WingOrder.Scout;
                if(g.StoryPoint==1 && g.Formation!=WingOrder.Operate)order=WingOrder.Operate;
                if(g.StoryPoint==2 && d<41 && g.Formation!=WingOrder.Protect)order=WingOrder.Protect;
                use=g.StoryPoint==1 && g.PoweredByWing && d<10 || (g.StoryPoint==3 || g.StoryPoint==5) && d<10;
            }
            if(g.Split)
            {
                wait=Distance(g.Goal,p.Pos)<6;
                use=g.InReach && !g.Matching && (g.StoryPoint==4 || g.PortalBlue || g.StoryPoint==1 && g.Deviations==0);
            }
            if(g.Orbit)
            {
                use=g.OrbitNear && (g.StoryPoint<4 || g.Ticks%240==0);
                if(g.StoryPoint>=4 && g.OrbitNear)wait=true;
                if(g.Diversion){wait=Distance(p.Pos,g.SignalAt)<9;use=wait && g.MaydayTicks==0;}
            }
            if(g.Finale)
            {
                wait|=Distance(g.Goal,p.Pos)<8;
                use=wait && !g.HasHostiles && g.Ticks%95==0;
            }
            if(g.MirrorRun)use=g.Aligned && Distance(g.ActiveRelay,g.P.Pos)<11;
            return new Frame{Tab=g.MirrorRun && !g.Aligned && g.CanSlip,Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command{
                Move=q.Apply(move),Roll=g.Leeching?1:0,Order=order,Brake=wait || enemy!=null,
                Fire=enemy!=null && dLocal.Z>.996f,Repair=use,SlotB=g.Ticks==500}};
        }
    }
}
