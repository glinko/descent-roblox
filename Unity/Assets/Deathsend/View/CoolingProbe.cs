using System;
using N=System.Numerics;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        int feedFrames,gridMap;
        void CoolingTrial(int width,int height)
        {
            var s=session;
            void Press(Frame f)=>s.Update(f,width,height);
            int n=framesInStage;
            bool second=stage==29;
            if(n==1)
            {
                feedFrames=gridMap=0;
                if(second)Press(new Frame{Cooling=true});
                else Press(new Frame{Click=true,Cursor=new N.Vector2(128,s.Height-116)*s.Scale});
                if(s.Choice!=Activity.Cooling || !s.Bay)throw new InvalidOperationException("Cooling selection");
                Capture(second?"cool-line":"cool-bay");
                return;
            }
            if(n==4)Press(new Frame{Chart=true});
            if(n==6)
            {
                if(!s.Briefing || s.Game.Ticks!=0 || s.Game.Map.MainOnline!=second ||
                    s.Chart.Meters<=0 || (s.Chart.Meters<s.Chart.OtherMeters)!=second)
                    throw new InvalidOperationException("Power map");
                Capture(second?"cool-route":"cool-brief");
            }
            if(n==8)Press(new Frame{Back=true});
            if(n==10)
            {
                if(!s.Bay || s.Game!=null)throw new InvalidOperationException("Brief exit");
                Press(new Frame{Action=true});
                if(s.Cockpit)Press(new Frame{Camera=true});
            }
            if(n<11)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || !g.PowerReady || g.Kills!=3 ||
                    s.Profile.Power!=(second?GridPower.Dock:GridPower.Main) ||
                    !s.Profile.RecorderSaved || !s.Profile.EscortPaid || s.Profile.Completed!=4)
                    throw new InvalidOperationException($"Cooling {stage} settled {g.State} {s.Profile.Power} at {g.P.Pos}");
                if(++reportFrames==2)Capture(second?"cool-dock":"cool-online");
                if(reportFrames==6)
                {
                    Log?.Invoke($"DEATHSEND COOL line={g.Feed} kills={g.Kills} scalds={g.Scalds} ticks={g.Ticks} armor={g.P.Armor}");
                    Press(new Frame{Action=true});
                    Next();
                }
                return;
            }
            if(g.PowerReady)
            {
                if(++feedFrames==1)Press(new Frame{Chart=true});
                if(feedFrames==3 && second)Press(new Frame{Tab=true});
                if(feedFrames==5)
                {
                    if(s.Mode!=ScreenMode.Map || s.Profile.Power!=(second?GridPower.Main:GridPower.Off))
                        throw new InvalidOperationException("Power confirmed too early");
                    Capture(second?"cool-plan-dock":"cool-plan");
                }
                if(feedFrames==7)Press(new Frame{Chart=true});
                if(feedFrames==9)Capture(second?"cool-pick-dock":"cool-choice");
                if(feedFrames==12)Press(new Frame{Dt=.02f,Camera=second,Controls=new Command{Repair=true}});
                if(feedFrames>14)throw new InvalidOperationException("Power transfer stalled");
                return;
            }
            if(g.LeakFound && ++gridMap<=6)
            {
                if(gridMap==1)Press(new Frame{Chart=true});
                if(gridMap==3)Capture(second?"cool-grid-fast":"cool-grid");
                if(gridMap==6)Press(new Frame{Chart=true});
                return;
            }
            for(int j=0;j<9 && s.InFlight;j++)
            {
                var p=g.P;
                var target=g.Hint-p.Pos;
                float near=53;
                Target drone=null;
                foreach(var t in g.Targets)
                {
                    float range=V.Distance(t.Pos,p.Pos);
                    if(t.Alive && range<near && g.Map.Visible(p.Pos,t.Pos)){drone=t;near=range;}
                }
                var q=N.Quaternion.Inverse(p.Rotation);
                var ray=V.Apply(q,V.Unit(drone==null?target:drone.Pos-p.Pos));
                var turn=new N.Vector2(MathF.Atan2(ray.X,ray.Z),-MathF.Asin(Math.Clamp(ray.Y,-1,1)))*.056f;
                Press(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,
                    Controls=new Command{Move=V.Apply(q,V.Limit(target/13,1)),Brake=drone!=null,Fire=drone!=null && ray.Z>.993f}});
                if(g.LeakFound && gridMap==0 || g.PowerReady)break;
            }
            var at=g.P.Pos;
            if(n==13)Capture(second?"cool-takeoff":"cool-drydock");
            else if(!g.LeakFound)
            {
                if(V.Distance(at,Level.Leak)<55)Capture(second?"cool-direct":"cool-leak");
                else if(V.Distance(at,Level.Radiator)<50)Capture("cool-radiator");
            }
            else if(g.Beam>0 && g.Kills<3)Capture(second?"cool-burst":"cool-drone");
            else if(g.Charge>.45f)Capture("cool-prime");
            else if(at.Y< -66 && at.Z>207 && at.X< -40 && at.X> -214)
            {
                for(int i=0;i<Sortie.JetCount;i++)
                    if(Sortie.Jet(i).X-at.X>10 && Sortie.Jet(i).X-at.X<39 && g.Steam(i)>.6f)
                    {Capture("cool-steam");break;}
            }
            if(n>1400)throw new InvalidOperationException($"Cooling stuck {g.State} {at} {g.Kills}");
        }
    }
}
