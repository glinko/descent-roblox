using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        internal bool AtlasFinished=>stage>34;
        internal void PreviewAtlas()
        {
            stage=34;
            var p=session.Profile;
            p.Qualify(Activity.Deathmatch,210);
            for(int i=1;i<=3;i++)
            {
                p.Begin(0);if(i==3)p.Cross(i);p.Collect(i);if(i==3)p.Cross(i);
                p.Deliver(i);p.Berth(i,100);
            }
            session.Choose(Activity.Campaign);
        }
        void VisitRuins(Session s,int w,int h)
        {
            var g=s.Game;var p=g.P;
            if(leg==3)
            {
                if(g.Map.World!=Region.Nexus)throw new InvalidOperationException("Missed NEXUS transfer");
                if(!s.Cockpit)s.Update(new Frame{Camera=true},w,h);
                if(++hovering>8)s.Update(new Frame{Back=true},w,h);
                return;
            }
            var bay=g.Map.Secrets[2];
            Vector3 to=leg==0?bay.Mouth:leg==1?bay.Cache:Level.DryDock;
            var aim=g.Map.Guide(p.Pos,to);
            for(int step=0;step<8;step++)
            {
                float gap=Distance(p.Pos,to);
                if(leg==1 && gap<29 && gap>19)Capture("atlas-relic");
                if(leg==2 && gap<40 && gap>26)Capture("atlas-portal");
                if(gap<8)
                {
                    if(leg!=0)s.Update(new Frame{Dt=Sortie.StepSeconds,Controls=new Command{Repair=true}},w,h);
                    if(leg==1 && !bay.Open)throw new InvalidOperationException("Memory lost");
                    leg++;return;
                }
                var q=Quaternion.Inverse(p.Rotation);
                var delta=aim-p.Pos;var d=q.Apply(Unit(delta));
                var turn=new Vector2(Atan2(d.X,d.Z),-Asin(Math.Clamp(d.Y,-1,1)))*.061f;
                s.Update(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command{Move=q.Apply(Limit(delta/18,1))}},w,h);
            }
        }
        bool loaded,found;
        int berthFrames, leg, hovering;
        void FlyAtlas(int w,int h)
        {
            var s=session;int n=framesInStage;
            void Send(Frame f)=>s.Update(f,w,h);
            void Click(float x,float y)=>Send(new Frame{Click=true,Cursor=new Vector2(x,y)*s.Scale});
            if(n==1)Send(new Frame{Atlas=true});
            if(n==3)Capture("atlas-map");
            if(n==5)Send(new Frame{Click=true,Held=true,Cursor=new Vector2(283,280)*s.Scale,Delta=new Vector2(78,-40),Wheel=1});
            if(n==6)Capture("atlas-orbit");
            if(n==7)Send(new Frame{Reset=true});
            if(n==8)
            {
                var point=s.Pixel(s.PlanetAt(0),out _);Click(point.X,point.Y);
                if(s.SiteId!=0 || s.Proposed!=Activity.Explore)throw new InvalidOperationException("Star hit test");
            }
            if(n==9)Send(new Frame{Action=true});
            if(n==11)Send(new Frame{Rig=true});
            if(n==12)Send(new Frame{Action=true});
            if(n==13)Send(new Frame{Right=true,Next=true});
            if(n==14)Send(new Frame{Next=true});
            if(n==15)Send(new Frame{Action=true});
            if(n==17)Capture("atlas-rig");
            if(n==19)Send(new Frame{Back=true});
            if(n==21)Capture("atlas-bay");
            if(n==23)
            {
                if(!s.Free || s.Landscape!=Region.Sector)throw new InvalidOperationException("Set course");
                Send(new Frame{Action=true});
                if(s.Cockpit)Send(new Frame{Camera=true});
                if(!s.Game.Partner || s.Game.Device(0)!=Tool.Echo || s.Game.Device(1)!=Tool.Ward)
                    throw new InvalidOperationException("Launch fit");
            }
            if(n<=23)return;
            if(n>1320)throw new InvalidOperationException("No homecoming "+s.Game?.P.Pos+" "+s.Game?.Friend);
            var g=s.Game;
            if(g==null)
            {
                if(s.Mode==ScreenMode.Bay){Send(new Frame{Atlas=true});return;}
                if(berthFrames++>0){berthFrames=-1;Capture("atlas-return");return;}
                Send(new Frame{Back=true});Next();return;
            }
            if(!s.InFlight){Send(new Frame{Tab=true});return;}
            if(g.Profile.Atlas.Delivered>0)
            {
                Capture("atlas-berth");
                if(++berthFrames>8)VisitRuins(s,w,h);
                return;
            }
            var v=g.Map.Secrets[0];var p=g.P;
            for(int j=0;j<5;j++)
            {
                var q=Quaternion.Inverse(p.Rotation);
                Vector3 dest=loaded?g.HomeDock:v.Cache;
                float gap=Distance(dest,p.Pos);
                var d=q.Apply(Unit(dest-p.Pos));
                var turn=new Vector2(Atan2(d.X,d.Z),-Asin(Math.Clamp(d.Y,-1,1)))*.061f;
                bool use=gap<8 && !loaded && (!found || Distance(g.Friend,v.Cache)<16 && g.ToastTime<-.2f);
                Send(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command{
                    Move=q.Apply(g.Ticks<75?Vector3.Zero:Limit((dest-p.Pos)/17,1)),
                    SlotA=g.Ticks==2,SlotB=g.Ticks==62,Repair=use}});
                if(use){found=v.Open;loaded=g.Ferry;}
            }
            if(g.Ticks>=64)Capture("atlas-flight");
            if(g.Ticks>=189)Capture("atlas-vault");
            if(found && !loaded && g.ToastTime<=0)Capture("atlas-dock");
            if(loaded && Distance(g.Friend,g.HomeDock)>39 && Vector3.Dot(p.Forward,-X)>.95f)Capture("atlas-cargo");
        }
    }
}
